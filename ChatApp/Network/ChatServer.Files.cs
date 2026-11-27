using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Network;

// Dosya aktarım bağlantıları: yalnızca geçerli bir sohbet oturumunun anahtarıyla kabul edilir.
public sealed partial class ChatServer
{
    private static readonly TimeSpan TransferTimeout = TimeSpan.FromMinutes(10);

    private string? OwnerOfToken(string? token) =>
        token is null ? null : _clients.Values.FirstOrDefault(s => s.TransferToken == token)?.Username;

    private async Task HandleUploadAsync(ClientSession session, ChatPacket request)
    {
        FileStore files = _files;
        if (OwnerOfToken(request.Token) is not { } owner || request.File is not { } info ||
            !files.TryReserve(info.Size))
        {
            await RejectTransferAsync(session, "Dosya reddedildi (boyut sınırı veya geçersiz oturum).").ConfigureAwait(false);
            return;
        }

        bool stored = false;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
            timeout.CancelAfter(TransferTimeout);

            (string id, string path) = files.NewSlot();
            session.Enqueue(new ChatPacket { Type = PacketType.Upload });
            await FileTransfer.ReceiveAsync(session.Connection, path, info.Size, null, timeout.Token).ConfigureAwait(false);

            var saved = new Attachment(id, Services.AttachmentCache.SafeName(info.Name), info.Size);
            files.Commit(saved, path, owner);
            stored = true;
            session.Enqueue(new ChatPacket { Type = PacketType.Done, File = saved });
            await DrainAsync(session, timeout.Token).ConfigureAwait(false);
        }
        finally
        {
            if (!stored)
                files.Release(info.Size);
        }
    }

    private async Task HandleDownloadAsync(ClientSession session, ChatPacket request)
    {
        FileStore.StoredFile? file = _files.Find(request.File?.Id);
        if (OwnerOfToken(request.Token) is not { } user || file is null || !file.CanRead(user))
        {
            await RejectTransferAsync(session, "Bu dosyayı indirme izniniz yok veya dosya silinmiş.").ConfigureAwait(false);
            return;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
        timeout.CancelAfter(TransferTimeout);

        // Parçalar kuyruğa değil doğrudan sokete yazılır: yavaş alıcıda TCP kendiliğinden yavaşlatır.
        await session.Connection.WriteAsync(new ChatPacket { Type = PacketType.Download, File = file.Info }, timeout.Token)
            .ConfigureAwait(false);
        await FileTransfer.SendAsync(session.Connection, file.Path, null, timeout.Token).ConfigureAwait(false);
        await DrainAsync(session, timeout.Token).ConfigureAwait(false);
    }

    private static async Task RejectTransferAsync(ClientSession session, string reason)
    {
        await session.CloseAsync(reason).ConfigureAwait(false);
        await DrainAsync(session, session.Token).ConfigureAwait(false);
    }

    // Karşı taraf bağlantıyı kapatana kadar bekler; erken kapatmak son paketleri yok edebilir.
    private static async Task DrainAsync(ClientSession session, CancellationToken token)
    {
        while (await session.ReadAsync(token).ConfigureAwait(false) is not null) { }
    }
}
