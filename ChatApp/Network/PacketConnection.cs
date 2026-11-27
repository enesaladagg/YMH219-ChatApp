using System.Net.Sockets;
using System.Text;
using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Network;

/// <summary>
/// TcpClient üzerinde satır çerçeveli paket okuma/yazma. İstemci ve sunucu aynı sınıfı kullanır.
/// TCP bir bayt akışıdır: mesaj sınırlarını biz '\n' ile belirliyoruz.
/// </summary>
public sealed class PacketConnection : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private int _disposed;

    public PacketConnection(TcpClient client)
    {
        _client = client;
        client.NoDelay = true;
        EnableKeepAlive(client.Client);

        NetworkStream stream = client.GetStream();
        _reader = new StreamReader(new LineLimitStream(stream, ProtocolRules.MaxLineBytes), Utf8NoBom);
        _writer = new StreamWriter(stream, Utf8NoBom) { NewLine = "\n" };
        RemoteEndPoint = client.Client.RemoteEndPoint?.ToString() ?? "bilinmiyor";
    }

    public string RemoteEndPoint { get; }

    /// <summary>Sıradaki geçerli paketi döner; karşı taraf bağlantıyı kapattıysa null.</summary>
    public async Task<ChatPacket?> ReadAsync(CancellationToken token)
    {
        while (true)
        {
            string? line = await _reader.ReadLineAsync(token).ConfigureAwait(false);
            if (line is null)
                return null;

            // Bozuk satır bağlantıyı düşürmez; bir sonraki çerçeveden devam edilir.
            if (ChatPacket.TryParse(line, out ChatPacket? packet))
                return packet;
        }
    }

    /// <summary>Eşzamanlı yazmalar kilitle sıraya sokulur; aksi hâlde iki paket iç içe geçebilirdi.</summary>
    public async Task WriteAsync(ChatPacket packet, CancellationToken token)
    {
        await _writeLock.WaitAsync(token).ConfigureAwait(false);
        try
        {
            await _writer.WriteLineAsync(packet.Serialize().AsMemory(), token).ConfigureAwait(false);
            await _writer.FlushAsync(token).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>Gönderme yönünü kapatır (FIN); karşı taraf son paketleri okuyabilir.</summary>
    public void ShutdownSend()
    {
        try
        {
            _client.Client.Shutdown(SocketShutdown.Send);
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException or NullReferenceException)
        {
            // Bağlantı zaten kopmuş / kapatılmış.
        }
    }

    // Kablo çekilmesi gibi sessiz kopmaları işletim sistemi düzeyinde yakalar.
    private static void EnableKeepAlive(Socket socket)
    {
        socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
        socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 20);
        socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 5);
        socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 3);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        // Yalnızca soket kapatılır: StreamWriter.Dispose kopmuş hatta flush deneyip istisna fırlatabilir.
        _client.Dispose();
    }
}
