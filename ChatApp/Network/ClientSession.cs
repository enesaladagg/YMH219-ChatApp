using System.Net.Sockets;
using System.Threading.Channels;
using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Network;

/// <summary>Arayüze verilen değişmez istemci özeti (arayüz canlı oturum nesnesine dokunmaz).</summary>
public sealed record ClientInfo(string Username, string RemoteEndPoint, DateTime ConnectedAt, int MessageCount);

/// <summary>
/// Sunucudaki tek bir istemciyi temsil eder (ClientHandler). Giden paketler bir kuyruğa yazılır ve ayrı
/// bir görevde gönderilir; böylece yavaş bir istemci diğerlerine yapılan yayını bekletmez.
/// </summary>
public sealed class ClientSession : IDisposable
{
    private const int QueueCapacity = 1024;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly PacketConnection _connection;
    private readonly CancellationTokenSource _cts;
    private readonly Channel<ChatPacket> _outbox =
        Channel.CreateBounded<ChatPacket>(new BoundedChannelOptions(QueueCapacity) { SingleReader = true });
    private readonly Task _sendLoop;
    private int _messageCount;

    public ClientSession(TcpClient client, CancellationToken serverToken)
    {
        _connection = new PacketConnection(client);
        _cts = CancellationTokenSource.CreateLinkedTokenSource(serverToken);
        Token = _cts.Token;
        _sendLoop = Task.Run(SendLoopAsync);
    }

    public string Username { get; internal set; } = string.Empty;

    /// <summary>Dosya aktarım bağlantılarını bu oturuma bağlayan gizli anahtar.</summary>
    public string TransferToken { get; } = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
    public string RemoteEndPoint => _connection.RemoteEndPoint;
    public DateTime ConnectedAt { get; } = DateTime.Now;
    public int MessageCount => Volatile.Read(ref _messageCount);

    /// <summary>Oturum kapatıldığında iptal edilen belirteç.</summary>
    public CancellationToken Token { get; }

    internal void CountMessage() => Interlocked.Increment(ref _messageCount);

    internal PacketConnection Connection => _connection;

    internal Task<ChatPacket?> ReadAsync(CancellationToken token) => _connection.ReadAsync(token);

    /// <summary>Beklemeden kuyruğa ekler. Kuyruk dolduysa istemci yanıt vermiyor demektir; oturum kesilir.</summary>
    public void Enqueue(ChatPacket packet)
    {
        if (!_outbox.Writer.TryWrite(packet) && _outbox.Reader.Count >= QueueCapacity)
            Cancel();
    }

    private async Task SendLoopAsync()
    {
        try
        {
            await foreach (ChatPacket packet in _outbox.Reader.ReadAllAsync(Token).ConfigureAwait(false))
                await _connection.WriteAsync(packet, Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException)
        {
            Cancel(); // Okuma döngüsü de sonlansın.
        }
    }

    /// <summary>Gerekçeyi gönderip bağlantıyı nazikçe kapatır; karşı taraf susarsa süre dolunca keser.</summary>
    public async Task CloseAsync(string reason)
    {
        Enqueue(ChatPacket.Leave(ProtocolRules.ServerName, reason));
        _outbox.Writer.TryComplete();

        await Task.WhenAny(_sendLoop, Task.Delay(CloseTimeout)).ConfigureAwait(false);
        _connection.ShutdownSend();

        try
        {
            _cts.CancelAfter(CloseTimeout);
        }
        catch (ObjectDisposedException)
        {
            // Okuma döngüsü bitip oturumu çoktan temizlemiş.
        }
    }

    private void Cancel()
    {
        try
        {
            _cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        _outbox.Writer.TryComplete();
        Cancel();
        _connection.Dispose();
        _cts.Dispose();
    }
}
