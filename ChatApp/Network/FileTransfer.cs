using System.Net.Sockets;
using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Network;

/// <summary>
/// Dosya parçalarının gönderilip alınması. Büyük aktarımlar sohbeti bekletmesin diye sohbet bağlantısından
/// AYRI bir TCP bağlantısı kullanılır; her parça yine tek satırlık bir JSON paketidir.
/// </summary>
internal static class FileTransfer
{
    public static async Task SendAsync(PacketConnection connection, string path, IProgress<int>? progress,
        CancellationToken token)
    {
        // ReadWrite paylaşımı: kamera / başka bir program dosyayı henüz yazmak için açık tutuyor olabilir.
        // FileShare.Read bu durumda "dosya başka bir işlem tarafından kullanılıyor" hatası verir.
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        var buffer = new byte[ProtocolRules.ChunkBytes];
        long sent = 0, total = file.Length;
        int read;
        while ((read = await file.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            var chunk = new ChatPacket { Type = PacketType.Chunk, Content = Convert.ToBase64String(buffer, 0, read) };
            await connection.WriteAsync(chunk, token).ConfigureAwait(false);
            sent += read;
            progress?.Report((int)(sent * 100 / total));
        }
    }

    /// <summary>Tam olarak <paramref name="size"/> bayt alır; fazlası veya eksiği hatadır.</summary>
    public static async Task ReceiveAsync(PacketConnection connection, string path, long size,
        IProgress<int>? progress, CancellationToken token)
    {
        try
        {
            await using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            long received = 0;
            while (received < size)
            {
                ChatPacket? packet = await connection.ReadAsync(token).ConfigureAwait(false);
                if (packet is not { Type: PacketType.Chunk })
                    throw new IOException("Dosya aktarımı yarıda kesildi.");

                byte[] data = Convert.FromBase64String(packet.Content);
                received += data.Length;
                if (data.Length == 0 || received > size)
                    throw new IOException("Dosya boyutu bildirilenden farklı.");

                await file.WriteAsync(data, token).ConfigureAwait(false);
                progress?.Report((int)(received * 100 / size));
            }
        }
        catch
        {
            TryDelete(path);
            throw;
        }
    }

    public static void TryDelete(string path)
    {
        try
        {
            System.IO.File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static bool IsExpected(Exception ex) => ex is IOException or SocketException or ObjectDisposedException
        or OperationCanceledException or UnauthorizedAccessException or FormatException;
}
