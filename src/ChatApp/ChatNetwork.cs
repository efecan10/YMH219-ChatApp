using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Homework;

public sealed record ChatMessage(string Type, string User, string Text, DateTimeOffset Time);

public sealed class ChatConnection : IDisposable
{
    private readonly TcpClient socket;
    private readonly StreamReader reader;
    private readonly StreamWriter writer;
    private readonly SemaphoreSlim sendLock = new(1, 1);
    public string Endpoint => socket.Client.RemoteEndPoint?.ToString() ?? "yerel";
    public ChatConnection(TcpClient socket)
    {
        this.socket = socket;
        reader = new StreamReader(socket.GetStream(), new UTF8Encoding(false));
        writer = new StreamWriter(socket.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
    }
    public async Task<ChatMessage?> Read(CancellationToken token)
    {
        var line = new StringBuilder();
        var buffer = new char[1];
        while (true)
        {
            int count = await reader.ReadAsync(buffer.AsMemory(), token);
            if (count == 0) return null;
            if (buffer[0] == '\n') break;
            if (line.Length >= 16384) throw new InvalidDataException("Mesaj boyutu sınırı aşıldı.");
            line.Append(buffer[0]);
        }
        return JsonSerializer.Deserialize<ChatMessage>(line.ToString()) ?? throw new InvalidDataException("Geçersiz mesaj.");
    }
    public async Task Send(ChatMessage message, CancellationToken token = default)
    {
        await sendLock.WaitAsync(token);
        try { await writer.WriteLineAsync(JsonSerializer.Serialize(message).AsMemory(), token); }
        finally { sendLock.Release(); }
    }
    public void Dispose() { socket.Dispose(); }
}

public sealed class ChatServer : IAsyncDisposable
{
    private bool disposed;
    private readonly ConcurrentDictionary<Guid, (string Name, string Endpoint, ChatConnection Connection)> peers = new();
    private readonly ConcurrentDictionary<Guid, Task> sessions = new();
    private readonly CancellationTokenSource cancellation = new();
    private TcpListener? listener;
    private Task? acceptTask;
    public int Port => (listener?.LocalEndpoint as IPEndPoint)?.Port ?? 0;
    public event Action<ChatMessage>? MessageReceived;
    public event Action<string[]>? ClientsChanged;
    public event Action<string>? Notice;
    public void Start(int port)
    {
        listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        acceptTask = AcceptLoop();
    }
    private async Task AcceptLoop()
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                var client = await listener!.AcceptTcpClientAsync(cancellation.Token);
                Guid id = Guid.NewGuid();
                var task = HandleClient(id, client);
                sessions[id] = task;
                _ = task.ContinueWith(_ => { sessions.TryRemove(id, out var ignored); }, TaskScheduler.Default);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException) { if (!cancellation.IsCancellationRequested) Notice?.Invoke(ex.Message); }
    }
    private void UpdateClients() => ClientsChanged?.Invoke(peers.Values.Select(x => $"{x.Name}  ·  {x.Endpoint}").Order().ToArray());
    private async Task HandleClient(Guid id, TcpClient socket)
    {
        using var connection = new ChatConnection(socket);
        try
        {
            using var handshakeTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
            handshakeTimeout.CancelAfter(TimeSpan.FromSeconds(10));
            var hello = await connection.Read(handshakeTimeout.Token);
            if (hello == null || hello.Type != "hello" || string.IsNullOrWhiteSpace(hello.User) || hello.User.Length > 30) throw new InvalidDataException("Geçersiz kullanıcı adı.");
            string name = hello.User.Trim();
            if (name.Any(char.IsControl)) throw new InvalidDataException("Kullanıcı adında kontrol karakteri olamaz.");
            peers[id] = (name, connection.Endpoint, connection);
            UpdateClients();
            await Broadcast(new ChatMessage("system", "Sistem", name + " sohbete katıldı.", DateTimeOffset.Now));
            while (!cancellation.IsCancellationRequested)
            {
                var incoming = await connection.Read(cancellation.Token);
                if (incoming == null) break;
                if (incoming.Type != "message" || string.IsNullOrWhiteSpace(incoming.Text)) continue;
                if (incoming.Text.Length > 2000) throw new InvalidDataException("Mesaj en fazla 2000 karakter olabilir.");
                await Broadcast(new ChatMessage("message", name, incoming.Text.Trim(), DateTimeOffset.Now));
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or JsonException or InvalidDataException)
        { if (!cancellation.IsCancellationRequested) Notice?.Invoke("İstemci bağlantısı: " + ex.Message); }
        finally
        {
            if (peers.TryRemove(id, out var peer))
            {
                UpdateClients();
                if (!cancellation.IsCancellationRequested) await Broadcast(new ChatMessage("system", "Sistem", peer.Name + " ayrıldı.", DateTimeOffset.Now));
            }
        }
    }
    public async Task Broadcast(ChatMessage message)
    {
        MessageReceived?.Invoke(message);
        foreach (var peer in peers.Values)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                await peer.Connection.Send(message, timeout.Token);
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException) { peer.Connection.Dispose(); }
        }
    }
    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true;
        await cancellation.CancelAsync();
        listener?.Stop();
        foreach (var peer in peers.Values) peer.Connection.Dispose();
        if (acceptTask != null) await acceptTask;
        await Task.WhenAll(sessions.Values);
        cancellation.Dispose();
    }
}

public sealed class ChatClient : IAsyncDisposable
{
    private bool disposed;
    private readonly CancellationTokenSource cancellation = new();
    private ChatConnection? connection;
    private Task? receiveTask;
    public bool Connected { get; private set; }
    public event Action<ChatMessage>? MessageReceived;
    public event Action<string>? Disconnected;
    public async Task Connect(string host, int port, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 30 || name.Any(char.IsControl)) throw new ArgumentException("Kullanıcı adı 1–30 geçerli karakter olmalı.");
        var socket = new TcpClient();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await socket.ConnectAsync(host, port, timeout.Token);
            connection = new ChatConnection(socket);
            await connection.Send(new ChatMessage("hello", name.Trim(), "", DateTimeOffset.Now), timeout.Token);
            Connected = true;
            receiveTask = ReceiveLoop();
        }
        catch { socket.Dispose(); throw; }
    }
    private async Task ReceiveLoop()
    {
        string reason = "Bağlantı kapandı.";
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                var message = await connection!.Read(cancellation.Token);
                if (message == null) break;
                MessageReceived?.Invoke(message);
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or JsonException or InvalidDataException) { reason = ex.Message; }
        finally { Connected = false; connection?.Dispose(); Disconnected?.Invoke(reason); }
    }
    public Task Send(string text)
    {
        if (!Connected || connection == null) throw new InvalidOperationException("Önce sunucuya bağlan.");
        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000) throw new ArgumentException("Mesaj 1–2000 karakter olmalı.");
        return connection.Send(new ChatMessage("message", "", text, DateTimeOffset.Now), cancellation.Token);
    }
    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true;
        await cancellation.CancelAsync(); connection?.Dispose();
        if (receiveTask != null) await receiveTask;
        cancellation.Dispose();
    }
}
