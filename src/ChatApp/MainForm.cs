namespace Homework;

public sealed class MainForm : StudioForm
{
    private ChatServer? server;
    private ChatClient? client;
    private readonly TextBox host = Ui.Input("127.0.0.1", 145);
    private readonly NumericUpDown port = new() { Minimum = 1024, Maximum = 65535, Value = 5219, Width = 85, Margin = new Padding(4, 9, 4, 4) };
    private readonly TextBox username = Ui.Input("Efecan", 120);
    private readonly TextBox message = Ui.Input("", 680);
    private readonly RichTextBox history = Ui.Editor(true);
    private readonly ListBox clients = new() { Dock = DockStyle.Fill, BackColor = Ui.Surface, ForeColor = Color.White, BorderStyle = BorderStyle.None, HorizontalScrollbar = true };
    private readonly Button connect;
    private readonly Button send;
    private bool closing;
    public MainForm() : base("Local Chat", "TCP üzerinden gerçek zamanlı sohbet · Sunucu ve istemci tek çalışma alanında.", "03")
    {
        message.PlaceholderText = "Mesajını yaz ve Enter'a bas"; message.MaxLength = 2000;
        username.MaxLength = 30;
        connect = Ui.Button("Bağlan", async (_, _) => await Connect(), true);
        send = Ui.Button("Gönder", async (_, _) => await SendMessage(), true); send.Enabled = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 73)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27));
        layout.Controls.Add(history, 0, 0);
        var side = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 0, 0, 0) };
        side.Controls.Add(clients); side.Controls.Add(new Label { Text = "SUNUCUDAKİ İSTEMCİLER", Dock = DockStyle.Top, Height = 38, ForeColor = Ui.Accent });
        layout.Controls.Add(side, 1, 0);
        var bottom = Ui.Bar(message, send); bottom.Dock = DockStyle.Bottom;
        Body.Controls.Add(layout); Body.Controls.Add(bottom);
        Body.Controls.Add(Ui.Bar(Ui.Button("Sunucu başlat", async (_, _) => await StartServer()), Ui.Button("Sunucu durdur", async (_, _) => await StopServer()), Ui.Label("Port", 40), port, Ui.Button("Geçmişi kaydet", (_, _) => SaveHistory())));
        Body.Controls.Add(Ui.Bar(Ui.Label("Adres", 45), host, Ui.Label("Kullanıcı", 65), username, connect, Ui.Button("Bağlantıyı kes", async (_, _) => await Disconnect())));
        message.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendMessage(); } };
        FormClosing += async (_, e) =>
        {
            if (closing) return;
            e.Cancel = true; Enabled = false;
            await Disconnect(); await StopServer(); closing = true; Close();
        };
        Report("Yerel deneme: sunucuyu başlat, ardından 127.0.0.1 adresine bağlan.");
    }
    private void Append(ChatMessage entry) => OnUi(() =>
    {
        history.SelectionColor = entry.Type == "system" ? Ui.Muted : Ui.Accent;
        history.AppendText($"[{entry.Time:HH:mm:ss}] {entry.User}\n");
        history.SelectionColor = Color.White;
        history.AppendText(entry.Text + "\n\n"); history.ScrollToCaret();
    });
    private Task StartServer()
    {
        Guard(() =>
        {
            if (server != null) { Report("Sunucu zaten açık."); return; }
            var candidate = new ChatServer();
            candidate.ClientsChanged += items => OnUi(() => { clients.Items.Clear(); clients.Items.AddRange(items); });
            candidate.MessageReceived += entry => { if (client?.Connected != true) Append(entry); };
            candidate.Notice += text => OnUi(() => Report(text));
            try { candidate.Start((int)port.Value); server = candidate; Report($"Sunucu açık · Port {server.Port}"); }
            catch { candidate.DisposeAsync().AsTask().GetAwaiter().GetResult(); throw; }
        });
        return Task.CompletedTask;
    }
    private async Task StopServer()
    {
        if (server == null) return;
        var old = server; server = null; await old.DisposeAsync(); clients.Items.Clear(); Report("Sunucu durduruldu.");
    }
    private async Task Connect()
    {
        connect.Enabled = false;
        try
        {
            await Disconnect();
            var candidate = new ChatClient();
            candidate.MessageReceived += Append;
            candidate.Disconnected += reason => OnUi(() => { send.Enabled = false; connect.Enabled = true; Report("Bağlantı kesildi · " + reason); });
            client = candidate;
            await candidate.Connect(host.Text.Trim(), (int)port.Value, username.Text);
            send.Enabled = candidate.Connected; Report("Bağlandı · " + username.Text); message.Focus();
        }
        catch (Exception ex) { await Disconnect(); Report("Bağlantı kurulamadı: " + ex.Message); }
        finally { connect.Enabled = client?.Connected != true; }
    }
    private async Task Disconnect()
    {
        var old = client; client = null;
        if (old != null) await old.DisposeAsync();
        send.Enabled = false; connect.Enabled = true;
    }
    private async Task SendMessage()
    {
        try
        {
            if (client == null) throw new InvalidOperationException("Önce bağlan.");
            await client.Send(message.Text); message.Clear(); message.Focus();
        }
        catch (Exception ex) { Report("Mesaj gönderilemedi: " + ex.Message); }
    }
    private void SaveHistory()
    {
        using var dialog = new SaveFileDialog { Filter = "Metin dosyası|*.txt", FileName = "sohbet.txt" };
        if (dialog.ShowDialog(this) == DialogResult.OK) Guard(() => { File.WriteAllText(dialog.FileName, history.Text); Report("Sohbet geçmişi kaydedildi."); });
    }
    public override async Task PrepareCapture(int step)
    {
        if (step == 1) return;
        await StartServer(); await Connect();
        await using var second = new ChatClient();
        await second.Connect("127.0.0.1", (int)port.Value, "Yerel test istemcisi");
        await Task.Delay(150);
        await client!.Send("Merhaba! Bu mesaj gerçek TCP bağlantısıyla iletildi.");
        await second.Send("Merhaba Efecan, mesajını aldım. Bağlantı çalışıyor.");
        await Task.Delay(150);
        Report("Yerel TCP gösterimi · İki istemci arasında mesaj aktarımı tamamlandı.");
    }
}
