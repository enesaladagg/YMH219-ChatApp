using System.Runtime.InteropServices;
using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

/// <summary>
/// Sohbet istemcisi. Bağlantı ve gezinme bu dosyada; gönderme ClientForm.Compose.cs,
/// medya ve mesaj işlemleri ClientForm.Media.cs içindedir.
/// </summary>
public partial class ClientForm : Form
{
    private readonly bool _autoConnect;
    private ChatClientService? _client;
    private CancellationTokenSource? _connectCts;
    private ChatStore _store;
    private Conversation _current;

    // Konuşma anahtarı → (yazan, geçerlilik sonu)
    private readonly Dictionary<string, (string Name, DateTime Until)> _typing = new(StringComparer.OrdinalIgnoreCase);

    public ClientForm() : this(Environment.UserName, ProtocolRules.DefaultPort, autoConnect: false)
    {
    }

    public ClientForm(string username, int port, bool autoConnect)
    {
        InitializeComponent();
        Theme.Apply(this);

        _autoConnect = autoConnect;
        _store = new ChatStore(username);
        _current = _store.General;
        nameBox.Text = ProtocolRules.ValidateUsername(username) is null ? username : string.Empty;
        portBox.Text = port.ToString();
        messageBox.MaxLength = ProtocolRules.MaxMessageLength;

        conversationList.Store = _store;
        conversationList.Picked += Open;
        chatView.Player = _player;
        chatView.MenuRequested += ShowMessageMenu;
        chatView.MediaClicked += message => _ = OpenMediaAsync(message);
        InitializePicker();

        meAvatar.Paint += MeAvatar_Paint;
        headerAvatar.Paint += HeaderAvatar_Paint;
        loginPanel.Resize += (_, _) => CenterLoginCard();
        headerPanel.Layout += (_, _) => FitHeader();
        headerButtons.SizeChanged += (_, _) => FitHeader();
        Theme.Changed += OnThemeChanged;
        UpdateComposer();
    }

    private bool Connected => _client?.IsConnected == true;

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CenterLoginCard();
        if (_autoConnect)
            await ConnectAsync();
    }

    private void CenterLoginCard() => loginCard.Location = new Point(
        Math.Max(0, (loginPanel.Width - loginCard.Width) / 2), Math.Max(0, (loginPanel.Height - loginCard.Height) / 2));

    private void OnThemeChanged()
    {
        UpdateHeader();
        chatView.Invalidate();
        conversationList.Invalidate();
    }

    // ---- Bağlantı ----

    private async void ConnectButton_Click(object? sender, EventArgs e) => await ConnectAsync();

    private async void ReconnectButton_Click(object? sender, EventArgs e) => await ConnectAsync();

    private async Task ConnectAsync()
    {
        if (_connectCts is not null)
        {
            _connectCts.Cancel();
            return;
        }

        if (Connected)
            return;

        string host = hostBox.Text.Trim();
        string name = nameBox.Text.Trim();
        if (host.Length == 0 || !int.TryParse(portBox.Text, out int port) || port is < 1 or > 65535)
        {
            ShowConnectionProblem("Geçerli bir sunucu adresi ve port (1-65535) girin.");
            return;
        }

        var client = new ChatClientService();
        var queued = new List<ChatPacket>(); // Bağlantı onaylanmadan UI'a ulaşan paketler.
        client.PacketReceived += packet => this.OnUi(() =>
        {
            if (_client == client)
                HandlePacket(packet);
            else if (_connectCts is not null)
                queued.Add(packet);
        });
        client.Disconnected += reason => this.OnUi(() => HandleDisconnected(client, reason));

        _connectCts = new CancellationTokenSource();
        connectButton.Text = "Vazgeç";
        loginStatus.Text = "Bağlanılıyor…";
        reconnectButton.Enabled = false;

        try
        {
            // await sırasında arayüz donmaz; devamı yine UI iş parçacığında çalışır.
            await client.ConnectAsync(host, port, name, _connectCts.Token);
            if (IsDisposed)
            {
                client.Dispose();
                return;
            }

            EnterChat(client);
            foreach (ChatPacket packet in queued)
                HandlePacket(packet);
        }
        catch (ChatConnectionException ex)
        {
            if (!IsDisposed)
                ShowConnectionProblem(ex.Message);
        }
        catch (OperationCanceledException)
        {
            if (!IsDisposed)
                ShowConnectionProblem("Bağlantı iptal edildi.");
        }
        finally
        {
            _connectCts?.Dispose();
            _connectCts = null;
            if (!IsDisposed)
            {
                connectButton.Text = "Bağlan";
                reconnectButton.Enabled = true;
            }
        }
    }

    private void EnterChat(ChatClientService client)
    {
        _client = client;
        if (!client.Username.Equals(_store.Me, StringComparison.OrdinalIgnoreCase))
        {
            // Farklı kullanıcı: önceki kişinin geçmişi gösterilmez.
            _store = new ChatStore(client.Username);
            conversationList.Store = _store;
            _current = _store.General;
        }

        _store.ResetPresence();
        _typing.Clear();
        loginPanel.Visible = false;
        mainPanel.Visible = true;
        bannerPanel.Visible = false;
        disconnectButton.Text = "Bağlantıyı Kes";
        meName.Text = client.Username;
        meAvatar.Invalidate();
        Open(_current);
        messageBox.Focus();
    }

    private void ShowConnectionProblem(string text)
    {
        if (mainPanel.Visible)
            bannerLabel.Text = text;
        else
            loginStatus.Text = text;
    }

    private async void DisconnectButton_Click(object? sender, EventArgs e)
    {
        if (_client is not { } client)
        {
            // Zaten kopuk: giriş ekranına dön.
            mainPanel.Visible = false;
            loginPanel.Visible = true;
            loginStatus.Text = string.Empty;
            CenterLoginCard();
            return;
        }

        _client = null;
        await CancelRecordingAsync();
        EnterOfflineState("Bağlantıyı kestiniz.");
        await client.DisconnectAsync();
    }

    private void HandleDisconnected(ChatClientService source, string reason)
    {
        if (source != _client)
            return;

        _client = null;
        _ = CancelRecordingAsync();
        _store.AddNotice(_current, reason, error: true);
        EnterOfflineState(reason);
    }

    private void EnterOfflineState(string reason)
    {
        _store.MarkOffline();
        _typing.Clear();
        ClearDraftContext();
        bannerLabel.Text = reason;
        bannerPanel.Visible = true;
        disconnectButton.Text = "Giriş ekranına dön";
        RefreshAll();
    }

    // ---- Gelen paketler ----

    private void HandlePacket(ChatPacket packet)
    {
        if (packet.Type == PacketType.Typing)
        {
            string key = packet.Target.Length == 0 ? Conversation.GeneralKey
                : packet.Target.StartsWith('#') ? packet.Target
                : Conversation.DirectKey(packet.Sender);
            _typing[key] = (packet.Sender, DateTime.Now.AddSeconds(3));
            UpdateHeader();
            return;
        }

        StoreChange change = _store.Apply(packet, _current);

        if (change.NewMessage is { } message && change.Conversation is { } conversation)
            OnMessageArrived(conversation, message);

        RefreshLists();
        if (change.Conversation == _current)
            chatView.Reload();
        UpdateHeader();
        UpdateComposer();
    }

    private void OnMessageArrived(Conversation conversation, ChatMessage message)
    {
        _typing.Remove(conversation.Key);
        AttachLocalCopy(message);

        bool watching = conversation == _current && ActiveForm == this;
        if (!message.IsOwn)
        {
            if (!watching)
            {
                conversation.Unread++;
                FlashTaskbar();
            }

            if (message.ReadReceiptPending)
            {
                SendQuietly(Receipt(message, watching ? "read" : "delivered"));
                message.ReadReceiptPending = !watching;
            }
        }

        if (ShouldAutoDownload(message))
            _ = DownloadAsync(message);
    }

    private static ChatPacket Receipt(ChatMessage message, string state) =>
        new() { Type = PacketType.Receipt, Id = message.Id, Content = state };

    private void MarkRead()
    {
        if (!Connected)
            return;

        _current.Unread = 0;
        foreach (ChatMessage message in _current.Messages.Where(m => m.ReadReceiptPending))
        {
            message.ReadReceiptPending = false;
            SendQuietly(Receipt(message, "read"));
        }

        RefreshLists();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (_store is not null && mainPanel.Visible)
            MarkRead();
    }

    // Tik ve "yazıyor" gibi bildirimler başarısız olursa kullanıcı rahatsız edilmez;
    // kopma zaten Disconnected olayıyla bildirilir.
    private async void SendQuietly(ChatPacket packet)
    {
        if (_client is not { IsConnected: true } client)
            return;
        try
        {
            await client.SendAsync(packet);
        }
        catch (ChatConnectionException)
        {
        }
    }

    // ---- Gezinme ve görünüm ----

    private void Open(Conversation conversation)
    {
        if (conversation != _current)
        {
            ClearDraftContext();
            _ = CancelRecordingAsync();
        }

        _current = conversation;
        searchChatPanel.Visible = false;
        searchChatBox.Clear();
        chatView.Show(_store, conversation);
        MarkRead();
        RefreshLists();
        UpdateHeader();
        UpdateComposer();
        messageBox.Focus();
    }

    private void RefreshAll()
    {
        RefreshLists();
        chatView.Reload();
        UpdateHeader();
        UpdateComposer();
    }

    private void RefreshLists()
    {
        string filter = searchBox.Text.Trim();
        IReadOnlyList<Conversation> items = _store.Ordered();
        if (filter.Length > 0)
            items = items.Where(c => c.Title.Contains(filter, StringComparison.CurrentCultureIgnoreCase)).ToList();
        conversationList.SetItems(items, _current);

        int unread = _store.Ordered().Sum(c => c.Unread);
        Text = $"{(unread > 0 ? $"({unread}) " : "")}YMH219 Chat — {_store.Me}";
        meAbout.Text = _store.User(_store.Me)?.About ?? string.Empty;
    }

    private void UpdateHeader()
    {
        headerTitle.Text = _current.Title;
        headerAvatar.Invalidate();

        if (_typing.TryGetValue(_current.Key, out var typing) && typing.Until > DateTime.Now)
        {
            headerSubtitle.ForeColor = Theme.Success;
            headerSubtitle.Text = _current.Type == ConversationType.Direct ? "yazıyor…" : $"{typing.Name} yazıyor…";
        }
        else
        {
            headerSubtitle.ForeColor = Theme.Muted;
            UserInfo? user = _current.Type == ConversationType.Direct ? _store.User(_current.Target) : null;
            headerSubtitle.Text = _uploadStatus ?? (!Connected ? "bağlantı yok" : _current.Type switch
            {
                ConversationType.Group => _current.Active ? string.Join(", ", _current.Members) : "artık üye değilsiniz",
                ConversationType.Direct when user is { Online: true } => $"çevrimiçi · {user.About}",
                ConversationType.Direct when user is not null => $"son görülme {user.LastSeen:HH:mm}",
                ConversationType.Direct => "çevrimdışı",
                _ => $"{_store.Users.Count(u => u.Online)} kişi çevrimiçi"
            });
        }

        bool group = _current.Type == ConversationType.Group && _current.Active && Connected;
        addMemberButton.Visible = group && _current.Admin.Equals(_store.Me, StringComparison.OrdinalIgnoreCase);
        leaveGroupButton.Visible = group;
    }

    private void TypingTimer_Tick(object? sender, EventArgs e)
    {
        foreach (string key in _typing.Where(t => t.Value.Until <= DateTime.Now).Select(t => t.Key).ToList())
        {
            _typing.Remove(key);
            UpdateHeader();
        }

        UpdateRecordingTime();
        if (_player.PlayingId is not null)
        {
            if (!_player.IsPlaying)
                _player.Stop();
            chatView.Invalidate();
        }
    }

    private void MeAvatar_Paint(object? sender, PaintEventArgs e)
    {
        using var font = new Font("Segoe UI Semibold", 12F);
        Theme.DrawAvatar(e.Graphics, new Rectangle(0, 0, meAvatar.Width - 1, meAvatar.Height - 1), _store.Me, font);
    }

    private void HeaderAvatar_Paint(object? sender, PaintEventArgs e)
    {
        using var font = new Font("Segoe UI Semibold", 11F);
        string? symbol = _current.Type switch
        {
            ConversationType.General => "#",
            ConversationType.Group => "👥",
            _ => null
        };
        Theme.DrawAvatar(e.Graphics, new Rectangle(0, 0, headerAvatar.Width - 1, headerAvatar.Height - 1),
            _current.Title, font, symbol);
    }

    private void SearchBox_TextChanged(object? sender, EventArgs e) => RefreshLists();

    private void SearchChatButton_Click(object? sender, EventArgs e)
    {
        searchChatPanel.Visible = !searchChatPanel.Visible;
        searchChatBox.Clear();
        (searchChatPanel.Visible ? searchChatBox : messageBox).Focus();
    }

    private void SearchChatBox_TextChanged(object? sender, EventArgs e) => chatView.Filter(searchChatBox.Text);

    private void ThemeButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new AppearanceForm();
        dialog.ShowDialog(this);
    }

    // Başlık yazıları sağdaki butonların altına taşmasın.
    private void FitHeader()
    {
        int width = Math.Max(0, headerButtons.Left - headerTitle.Left - LogicalToDeviceUnits(6));
        headerTitle.Width = headerSubtitle.Width = width;
    }

    private void ExportButton_Click(object? sender, EventArgs e)
    {
        ContextMenuStrip menu = ThemedMenu.Create(this);
        menu.Add(Icons.Chat, "Bu sohbeti dışa aktar…",
            (_, _) => ExportDialog.Show(this, _store.Export(_current), "sohbet"));
        menu.Add(Icons.Document, "Tüm sohbetleri dışa aktar…",
            (_, _) => ExportDialog.Show(this, _store.Export(), "sohbet_tumu"));
        menu.Show(exportButton, new Point(exportButton.Width, exportButton.Height + 4), ToolStripDropDownDirection.BelowLeft);
    }

    // ---- Gruplar ve profil ----

    private List<string> Contacts() => _store.Users
        .Select(u => u.Name)
        .Where(n => !n.Equals(_store.Me, StringComparison.OrdinalIgnoreCase))
        .ToList();

    private void NewGroupButton_Click(object? sender, EventArgs e)
    {
        List<string> contacts = Contacts();
        if (!Connected || contacts.Count == 0)
        {
            MessageBox.Show(this, "Grup kurmak için bağlı olmalı ve en az bir kişi daha katılmış olmalı.", "Yeni grup");
            return;
        }

        if (Dialogs.Pick(this, "Yeni grup", contacts, "Grup adı") is { } choice)
            SendQuietly(new ChatPacket { Type = PacketType.GroupCreate, Content = choice.Name, Members = choice.Selected });
    }

    private void AddMemberButton_Click(object? sender, EventArgs e)
    {
        Conversation group = _current;
        List<string> others = Contacts().Where(n => !group.Members.Contains(n, StringComparer.OrdinalIgnoreCase)).ToList();
        if (others.Count == 0)
        {
            MessageBox.Show(this, "Eklenecek başka kişi yok.", "Üye ekle");
            return;
        }

        if (Dialogs.Pick(this, $"{group.Title}: üye ekle", others) is { } choice)
            SendQuietly(new ChatPacket { Type = PacketType.GroupAdd, Target = group.Target, Members = choice.Selected });
    }

    private void LeaveGroupButton_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show(this, $"\"{_current.Title}\" grubundan ayrılmak istiyor musunuz?", "Gruptan ayrıl",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            SendQuietly(new ChatPacket { Type = PacketType.GroupLeave, Target = _current.Target });
    }

    private void ProfileArea_Click(object? sender, EventArgs e)
    {
        if (Connected && Dialogs.Prompt(this, "Hakkımda", meAbout.Text, ProtocolRules.MaxAboutLength) is { } about)
            SendQuietly(new ChatPacket { Type = PacketType.Profile, Content = about });
    }

    // ---- Görev çubuğu uyarısı ----

    [StructLayout(LayoutKind.Sequential)]
    private struct FlashInfo
    {
        public uint Size;
        public IntPtr Window;
        public uint Flags, Count, Timeout;
    }

    [DllImport("user32.dll")]
    private static extern bool FlashWindowEx(ref FlashInfo info);

    private void FlashTaskbar()
    {
        if (ActiveForm == this || !IsHandleCreated)
            return;
        var info = new FlashInfo
        {
            Size = (uint)Marshal.SizeOf<FlashInfo>(), Window = Handle,
            Flags = 2 /* görev çubuğu */, Count = 3
        };
        FlashWindowEx(ref info);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Theme.Changed -= OnThemeChanged;
        _connectCts?.Cancel();
        ChatClientService? client = _client;
        _client = null;
        client?.Dispose(); // Soket kapanınca sunucu ayrılışı herkese duyurur.
        _recorder?.Dispose();
        _recorder = null;
        _player.Dispose();
        base.OnFormClosed(e);
    }
}
