using System.Net.Sockets;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.Network;

/// <summary>Kullanıcıya gösterilebilecek Türkçe iletili bağlantı hatası.</summary>
public sealed class ChatConnectionException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// İstemci tarafının ağ katmanı. Arayüzü tanımaz; olaylar arka plan iş parçacığında tetiklenir,
/// UI'a aktarmak (BeginInvoke) formun sorumluluğudur.
/// </summary>
public sealed class ChatClientService : IDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TransferTimeout = TimeSpan.FromMinutes(10);

    private PacketConnection? _connection;
    private CancellationTokenSource? _cts;
    private string _host = string.Empty;
    private int _port;
    private string _token = string.Empty;

    public event Action<ChatPacket>? PacketReceived;

    /// <summary>Bağlantı istek dışı kapandığında (kopma, atılma, sunucu kapanışı) bir kez tetiklenir.</summary>
    public event Action<string>? Disconnected;

    public bool IsConnected => _connection is not null;
    public string Username { get; private set; } = string.Empty;

    /// <param name="key">Cihaz anahtarı; verilmezse bu bilgisayarda o ad için saklanan anahtar.</param>
    /// <exception cref="ChatConnectionException">Bağlanılamadı veya sunucu katılımı reddetti.</exception>
    public async Task ConnectAsync(string host, int port, string username, CancellationToken token = default,
        string? key = null)
    {
        if (IsConnected)
            throw new InvalidOperationException("Zaten bağlısınız.");

        if (ProtocolRules.ValidateUsername(username) is { } error)
            throw new ChatConnectionException(error);

        key ??= IdentityStore.KeyFor(username);
        var client = new TcpClient();
        PacketConnection? connection = null;
        ChatPacket reply;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(ConnectTimeout);

        try
        {
            await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
            connection = new PacketConnection(client);
            await connection.WriteAsync(ChatPacket.Join(username, key), timeout.Token).ConfigureAwait(false);

            ChatPacket? response = await connection.ReadAsync(timeout.Token).ConfigureAwait(false);
            if (response is not { Type: PacketType.Join })
                throw new ChatConnectionException(response is { Type: PacketType.Leave }
                    ? response.Content
                    : "Sunucu beklenmeyen bir yanıt verdi.");
            reply = response;
        }
        catch (Exception ex)
        {
            connection?.Dispose();
            client.Dispose();

            if (ex is ChatConnectionException || (ex is OperationCanceledException && token.IsCancellationRequested))
                throw;

            string message = ex switch
            {
                OperationCanceledException => "Sunucu zaman aşımı içinde yanıt vermedi.",
                SocketException => $"{host}:{port} adresine bağlanılamadı. Sunucu açık mı?",
                IOException => "Bağlantı kurulurken hat koptu.",
                ArgumentException => "Sunucu adresi veya port geçersiz.",
                _ => $"Beklenmeyen bağlantı hatası: {ex.Message}"
            };
            throw new ChatConnectionException(message, ex);
        }

        Username = reply.Sender;
        _host = host;
        _port = port;
        _token = reply.Token ?? string.Empty;
        _connection = connection;
        _cts = new CancellationTokenSource();
        CancellationToken loopToken = _cts.Token;
        _ = Task.Run(() => ReceiveLoopAsync(connection, loopToken));
    }

    private async Task ReceiveLoopAsync(PacketConnection connection, CancellationToken token)
    {
        string reason = "Sunucu ile bağlantı koptu.";
        try
        {
            while (await connection.ReadAsync(token).ConfigureAwait(false) is { } packet)
            {
                if (packet.Type == PacketType.Leave)
                {
                    reason = packet.Content;
                    break;
                }

                PacketReceived?.Invoke(packet);
            }
        }
        catch (Exception ex) when (FileTransfer.IsExpected(ex))
        {
            // Aşağıda tek noktadan ele alınır.
        }

        // Kapanışı kullanıcı istediyse alan çoktan boşaltılmıştır; olay tetiklenmez.
        if (Interlocked.CompareExchange(ref _connection, null, connection) == connection)
        {
            connection.Dispose();
            Disconnected?.Invoke(reason);
        }
    }

    public Task SendMessageAsync(string content) => SendAsync(ChatPacket.Broadcast(Username, content));

    public Task SendPrivateAsync(string target, string content) => SendAsync(ChatPacket.Private(Username, target, content));

    public async Task SendAsync(ChatPacket packet)
    {
        PacketConnection connection = _connection ?? throw new ChatConnectionException("Sunucuya bağlı değilsiniz.");
        try
        {
            using var timeout = new CancellationTokenSource(ConnectTimeout);
            await connection.WriteAsync(packet, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (FileTransfer.IsExpected(ex))
        {
            throw new ChatConnectionException("Gönderilemedi: bağlantı kopmuş.", ex);
        }
    }

    // ---- Dosya aktarımı (ayrı TCP bağlantısı) ----

    private async Task<T> TransferAsync<T>(Func<PacketConnection, CancellationToken, Task<T>> work)
    {
        if (!IsConnected)
            throw new ChatConnectionException("Sunucuya bağlı değilsiniz.");

        using var client = new TcpClient();
        using var timeout = new CancellationTokenSource(TransferTimeout);
        try
        {
            await client.ConnectAsync(_host, _port, timeout.Token).ConfigureAwait(false);
            using var connection = new PacketConnection(client);
            return await work(connection, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (FileTransfer.IsExpected(ex))
        {
            throw new ChatConnectionException("Dosya aktarılamadı: " + ex.Message, ex);
        }
    }

    private static async Task<ChatPacket> ExpectAsync(PacketConnection connection, PacketType type, CancellationToken token)
    {
        ChatPacket? packet = await connection.ReadAsync(token).ConfigureAwait(false);
        if (packet?.Type == type)
            return packet;
        throw new ChatConnectionException(packet is { Type: PacketType.Leave }
            ? packet.Content
            : "Dosya aktarımı yarıda kesildi.");
    }

    /// <summary>Dosyayı sunucuya yükler ve mesajda kullanılacak tanımını döner.</summary>
    public Task<Attachment> UploadAsync(string path, string displayName, IProgress<int>? progress = null)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length == 0)
            throw new ChatConnectionException("Dosya bulunamadı veya boş.");
        if (file.Length > ProtocolRules.MaxFileBytes)
            throw new ChatConnectionException($"Dosya en fazla {ProtocolRules.MaxFileBytes / 1024 / 1024} MB olabilir.");

        return TransferAsync(async (connection, token) =>
        {
            var request = new ChatPacket
            {
                Type = PacketType.Upload, Token = _token, File = new Attachment("", displayName, file.Length)
            };
            await connection.WriteAsync(request, token).ConfigureAwait(false);
            await ExpectAsync(connection, PacketType.Upload, token).ConfigureAwait(false);
            await FileTransfer.SendAsync(connection, path, progress, token).ConfigureAwait(false);
            ChatPacket done = await ExpectAsync(connection, PacketType.Done, token).ConfigureAwait(false);
            return done.File ?? throw new ChatConnectionException("Sunucu dosya bilgisi göndermedi.");
        });
    }

    public Task<string> DownloadAsync(Attachment attachment, string destination, IProgress<int>? progress = null) =>
        TransferAsync(async (connection, token) =>
        {
            var request = new ChatPacket { Type = PacketType.Download, Token = _token, File = attachment };
            await connection.WriteAsync(request, token).ConfigureAwait(false);
            ChatPacket header = await ExpectAsync(connection, PacketType.Download, token).ConfigureAwait(false);
            long size = header.File?.Size ?? 0;
            if (size <= 0 || size > ProtocolRules.MaxFileBytes)
                throw new ChatConnectionException("Geçersiz dosya boyutu.");

            // Yarım dosya hiçbir zaman hedef adıyla görünmez.
            string part = $"{destination}.{Guid.NewGuid():N}.part";
            await FileTransfer.ReceiveAsync(connection, part, size, progress, token).ConfigureAwait(false);
            File.Move(part, destination, overwrite: true);
            return destination;
        });

    public async Task DisconnectAsync()
    {
        PacketConnection? connection = Interlocked.Exchange(ref _connection, null);
        if (connection is null)
            return;

        CancellationTokenSource? cts = Interlocked.Exchange(ref _cts, null);
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await connection.WriteAsync(ChatPacket.Leave(Username), timeout.Token).ConfigureAwait(false);
            connection.ShutdownSend();
        }
        catch (Exception ex) when (FileTransfer.IsExpected(ex))
        {
            // Zaten kopmuş; yine de kaynakları bırak.
        }
        finally
        {
            cts?.Cancel();
            cts?.Dispose();
            connection.Dispose();
        }
    }

    public void Dispose()
    {
        Interlocked.Exchange(ref _connection, null)?.Dispose();
        CancellationTokenSource? cts = Interlocked.Exchange(ref _cts, null);
        cts?.Cancel();
        cts?.Dispose();
    }
}
