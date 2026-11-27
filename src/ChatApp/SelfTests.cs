namespace Homework;

public static class SelfTests
{
    public const string Summary = "Real loopback TCP: two clients, Unicode messages, server sender identity, disconnect, message length and port conflict.";
    public static async Task Run()
    {
        await using var server = new ChatServer(); server.Start(0);
        await using var one = new ChatClient(); await using var two = new ChatClient();
        var delivered = new TaskCompletionSource<ChatMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        two.MessageReceived += message => { if (message.Type == "message") delivered.TrySetResult(message); };
        await one.Connect("127.0.0.1", server.Port, "Efecan");
        var joined = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        two.MessageReceived += message => { if (message.Type == "system") joined.TrySetResult(); };
        await two.Connect("127.0.0.1", server.Port, "Test"); await joined.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await one.Send("Merhaba dünya! ğüşiöç");
        var result = await delivered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Ui.Require(result.Text == "Merhaba dünya! ğüşiöç" && result.User == "Efecan", "TCP message integrity");
        await using var conflict = new ChatServer();
        bool rejected = false;
        try { conflict.Start(server.Port); } catch (System.Net.Sockets.SocketException) { rejected = true; }
        Ui.Require(rejected, "Port conflict");
        bool invalid = false;
        try { await one.Send(new string('x', 2001)); } catch (ArgumentException) { invalid = true; }
        Ui.Require(invalid, "Message length");
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        two.Disconnected += _ => closed.TrySetResult();
        await one.DisposeAsync();
        await server.DisposeAsync();
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Ui.Require(!two.Connected, "Disconnect state");
    }
}
