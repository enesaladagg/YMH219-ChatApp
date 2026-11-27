using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.Network;

/// <summary>
/// Çok istemcili sohbet sunucusu: bağlantılar ve üyelik bu dosyada; mesaj yönlendirme
/// ChatServer.Messaging.cs, dosya aktarımı ChatServer.Files.cs içindedir.
/// Arayüzden bağımsızdır; olaylar arka plan iş parçacıklarında tetiklenir.
/// </summary>
public sealed partial class ChatServer : IAsyncDisposable
{
    private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Daha önce katılmış bir kullanıcının sunucu açık kaldığı sürece tutulan kaydı.</summary>
    private sealed class Account(string name, string key)
    {
        public string Name { get; } = name;
        public string Key { get; } = key;
        public DateTime LastSeen = DateTime.Now;
        public string About = "Merhaba! YMH219 Chat kullanıyorum.";
        public readonly Queue<ChatPacket> Offline = new();
    }

    private readonly ConcurrentDictionary<string, ClientSession> _clients = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Task, byte> _handlers = new();
    private readonly Dictionary<string, Account> _accounts = new(StringComparer.OrdinalIgnoreCase);

    // Üyelik, grup, mesaj kaydı ve yayın aynı kilitten geçer: herkes olayları aynı sırada görür.
    // Kilit içinde yalnızca kuyruğa yazılır, ağ veya disk G/Ç yapılmaz.
    private readonly object _gate = new();

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task _acceptLoop = Task.CompletedTask;
    private FileStore _files = new();
    private int _totalMessages;

    public event Action<ChatLogEntry>? Logged;
    public event Action? ClientsChanged;

    public bool IsRunning => _listener is not null;
    public int Port { get; private set; }
    public int TotalMessages => Volatile.Read(ref _totalMessages);

    public IReadOnlyList<ClientInfo> GetClients() => _clients.Values
        .Select(s => new ClientInfo(s.Username, s.RemoteEndPoint, s.ConnectedAt, s.MessageCount))
        .OrderBy(c => c.ConnectedAt)
        .ToList();

    /// <exception cref="SocketException">Port kullanımda veya erişilemez.</exception>
    public void Start(int port, IPAddress? bindAddress = null)
    {
        if (IsRunning)
            throw new InvalidOperationException("Sunucu zaten çalışıyor.");

        var listener = new TcpListener(bindAddress ?? IPAddress.Any, port);
        listener.Start();

        lock (_gate)
        {
            _accounts.Clear();
            _groups.Clear();
            _messages.Clear();
            _messageOrder.Clear();
        }

        _files = new FileStore();
        _listener = listener;
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        _cts = new CancellationTokenSource();
        _totalMessages = 0;
        CancellationToken token = _cts.Token;
        _acceptLoop = Task.Run(() => AcceptLoopAsync(listener, token));
        Log(LogKind.Info, $"Sunucu {Port} portunda dinlemeye başladı.");
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                TcpClient client = await listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                Task handler = Task.Run(() => HandleClientAsync(client, token), CancellationToken.None);
                _handlers.TryAdd(handler, 0);
                _ = handler.ContinueWith(t => _handlers.TryRemove(t, out _), TaskScheduler.Default);
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or InvalidOperationException)
            {
                break; // Dinleyici durduruldu.
            }
            catch (SocketException ex)
            {
                if (!IsRunning)
                    break;
                Log(LogKind.Error, $"Bağlantı kabul edilemedi: {ex.Message}");
            }
        }
    }

    // Her bağlantının ilk paketi amacını söyler: sohbet (Join) ya da dosya aktarımı (Upload / Download).
    private async Task HandleClientAsync(TcpClient client, CancellationToken serverToken)
    {
        ClientSession? session = null;
        try
        {
            session = new ClientSession(client, serverToken);

            ChatPacket? first;
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(session.Token))
            {
                timeout.CancelAfter(JoinTimeout);
                first = await session.ReadAsync(timeout.Token).ConfigureAwait(false);
            }

            switch (first?.Type)
            {
                case PacketType.Join:
                    if (await TryJoinAsync(session, first).ConfigureAwait(false))
                        await ReadLoopAsync(session).ConfigureAwait(false);
                    break;
                case PacketType.Upload:
                    await HandleUploadAsync(session, first).ConfigureAwait(false);
                    break;
                case PacketType.Download:
                    await HandleDownloadAsync(session, first).ConfigureAwait(false);
                    break;
            }
        }
        catch (Exception ex) when (FileTransfer.IsExpected(ex))
        {
            // Ani kopma beklenen bir durumdur; temizlik finally'de yapılır.
        }
        catch (Exception ex)
        {
            Log(LogKind.Error, $"İstemci işlenirken beklenmeyen hata: {ex.Message}");
        }
        finally
        {
            if (session is null)
            {
                client.Dispose();
            }
            else
            {
                Remove(session, $"{session.Username} ayrıldı");
                session.Dispose();
            }
        }
    }

    private async Task ReadLoopAsync(ClientSession session)
    {
        while (await session.ReadAsync(session.Token).ConfigureAwait(false) is { } packet)
        {
            if (packet.Type == PacketType.Leave)
                break;
            Route(session, packet);
        }
    }

    private async Task<bool> TryJoinAsync(ClientSession session, ChatPacket join)
    {
        string name = join.Sender.Trim();
        string key = join.Token ?? string.Empty;
        string? error = ProtocolRules.ValidateUsername(name);

        if (error is null)
        {
            lock (_gate)
            {
                // Adı ilk kullanan cihazın anahtarı kaydedilir; başkası o adla gruplara/mesajlara erişemez.
                if (_accounts.TryGetValue(name, out Account? account) && account.Key != key)
                {
                    error = $"\"{name}\" adı başka bir cihaza kayıtlı.";
                }
                else if (_clients.ContainsKey(name))
                {
                    error = $"\"{name}\" adı şu anda kullanımda.";
                }
                else
                {
                    account ??= _accounts[name] = new Account(name, key);
                    session.Username = account.Name;
                    _clients[account.Name] = session;
                    Welcome(session, account);
                }
            }
        }

        if (error is not null)
        {
            Log(LogKind.Error, $"Katılım reddedildi ({session.RemoteEndPoint}): {error}");
            await session.CloseAsync(error).ConfigureAwait(false);
            // Karşı tarafın kapatmasını bekle; hemen kesmek ret gerekçesini yok edebilir.
            while (await session.ReadAsync(session.Token).ConfigureAwait(false) is not null) { }
            return false;
        }

        Log(LogKind.System, $"{session.Username} katıldı ({session.RemoteEndPoint})");
        ClientsChanged?.Invoke();
        return true;
    }

    // _gate altında çağrılır: onay, gruplar, kişi listesi ve çevrimdışıyken biriken mesajlar bu sırayla gider.
    private void Welcome(ClientSession session, Account account)
    {
        session.Enqueue(new ChatPacket { Type = PacketType.Join, Sender = account.Name, Token = session.TransferToken });
        foreach (Group group in _groups.Values.Where(g => g.Members.Contains(account.Name)))
            session.Enqueue(group.ToPacket());
        SendToAll(ChatPacket.System($"{account.Name} katıldı"));
        SendUserList();
        while (account.Offline.TryDequeue(out ChatPacket? pending))
            session.Enqueue(pending);
    }

    /// <summary>Yönetici duyurusu.</summary>
    public void Announce(string text)
    {
        text = text.Trim();
        if (!IsRunning || text.Length == 0)
            return;

        lock (_gate)
            SendToAll(ChatPacket.System($"📢 Duyuru: {text}"));
        Log(LogKind.System, $"Duyuru: {text}");
    }

    /// <summary>Seçili istemcinin bağlantısını keser.</summary>
    public async Task<bool> KickAsync(string username)
    {
        if (!_clients.TryGetValue(username, out ClientSession? session) ||
            !Remove(session, $"{session.Username} sunucudan çıkarıldı"))
            return false;

        await session.CloseAsync("Sunucu yöneticisi bağlantınızı kesti.").ConfigureAwait(false);
        return true;
    }

    // Yalnızca sözlükteki kayıt gerçekten bu oturumsa siler; "ayrıldı" bilgisi tam bir kez gider.
    private bool Remove(ClientSession session, string announcement)
    {
        lock (_gate)
        {
            if (session.Username.Length == 0 ||
                !_clients.TryRemove(new KeyValuePair<string, ClientSession>(session.Username, session)))
                return false;

            if (_accounts.TryGetValue(session.Username, out Account? account))
                account.LastSeen = DateTime.Now;
            SendToAll(ChatPacket.System(announcement));
            SendUserList();
        }

        Log(LogKind.System, announcement);
        ClientsChanged?.Invoke();
        return true;
    }

    private bool IsMember(ClientSession session) =>
        _clients.TryGetValue(session.Username, out ClientSession? current) && current == session;

    private void SendToAll(ChatPacket packet)
    {
        foreach (ClientSession session in _clients.Values)
            session.Enqueue(packet);
    }

    private void SendUserList() => SendToAll(new ChatPacket
    {
        Type = PacketType.UserList,
        Users = _accounts.Values
            .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => new UserInfo(a.Name, _clients.ContainsKey(a.Name), a.LastSeen, a.About))
            .ToList()
    });

    public async Task StopAsync()
    {
        if (_listener is not { } listener || _cts is not { } cts)
            return;

        _listener = null;
        _cts = null;
        listener.Stop();

        List<ClientSession> sessions;
        lock (_gate)
        {
            sessions = _clients.Values.ToList();
            _clients.Clear();
        }

        await Task.WhenAll(sessions.Select(s => s.CloseAsync("Sunucu kapatıldı."))).ConfigureAwait(false);
        cts.Cancel();
        await _acceptLoop.ConfigureAwait(false);
        await Task.WhenAll(_handlers.Keys).ConfigureAwait(false);
        cts.Dispose();
        _files.Dispose();

        Log(LogKind.Info, "Sunucu durduruldu.");
        ClientsChanged?.Invoke();
    }

    private void Log(LogKind kind, string text) =>
        Logged?.Invoke(new ChatLogEntry(DateTime.Now, kind, ProtocolRules.ServerName, string.Empty, text));

    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);
}
