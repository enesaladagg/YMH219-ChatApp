using System.Diagnostics;
using System.Runtime.InteropServices;
using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Theming;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.Forms;

// Medya indirme/açma ve mesaj menüsü (yanıtla, tepki, ilet, düzenle, sil).
public partial class ClientForm
{
    private const long AutoDownloadLimit = 10 * 1024 * 1024;

    private readonly VoicePlayer _player = new();

    private static bool ShouldAutoDownload(ChatMessage m) =>
        m is { File: not null, LocalPath: null } && m.File.Size <= AutoDownloadLimit &&
        m.Kind is MessageKind.Image or MessageKind.Sticker or MessageKind.Voice or MessageKind.Video;

    private void AttachLocalCopy(ChatMessage message)
    {
        if (message.IsOwn && message.File is { } file && _sentFiles.TryGetValue(file.Id, out string? path))
            message.LocalPath = path;
    }

    private async Task DownloadAsync(ChatMessage message)
    {
        if (message.File is not { } file || message.Progress is not null || _client is not { IsConnected: true } client)
            return;

        string destination = AttachmentCache.PathFor(file);
        if (File.Exists(destination) && new FileInfo(destination).Length == file.Size)
        {
            message.LocalPath = destination;
        }
        else
        {
            message.Progress = 0;
            Redraw(message);
            try
            {
                var progress = new Progress<int>(percent =>
                {
                    if (message.Progress is not null)
                    {
                        message.Progress = percent;
                        Redraw(message);
                    }
                });
                await client.DownloadAsync(file, destination, progress);
                AttachmentCache.MarkAsReceived(destination);
                message.LocalPath = destination;
            }
            catch (Exception ex) when (ex is ChatConnectionException or IOException or UnauthorizedAccessException)
            {
                // İki pencere aynı dosyayı aynı anda indirdiyse diğeri tamamlamış olabilir.
                if (File.Exists(destination))
                    message.LocalPath = destination;
                else
                    ReportError(ex.Message);
            }
            finally
            {
                message.Progress = null;
            }
        }

        Redraw(message);
    }

    private void Redraw(ChatMessage message)
    {
        if (IsDisposed)
            return;
        message.Touch();
        if (_current.Messages.Contains(message))
            chatView.Reload();
    }

    private async Task OpenMediaAsync(ChatMessage message)
    {
        if (message.LocalPath is null || !File.Exists(message.LocalPath))
        {
            message.LocalPath = null;
            await DownloadAsync(message);
            if (message.Kind != MessageKind.Voice)
                return; // İndirme bitti; açmak için ikinci tıklama.
        }

        if (message.LocalPath is not { } path || message.File is not { } file || IsDisposed)
            return;

        switch (message.Kind)
        {
            case MessageKind.Voice:
                try
                {
                    _player.Toggle(message.Id, path);
                    chatView.Invalidate();
                }
                catch (InvalidOperationException ex)
                {
                    ReportError(ex.Message);
                }

                break;

            case MessageKind.Image or MessageKind.Sticker:
                Dialogs.ShowImage(this, path, file.Name, () => SaveAs(message));
                break;

            default:
                if (AttachmentCache.CanOpen(file.Name) && AttachmentCache.CanOpen(path))
                    OpenWithShell(path);
                else if (MessageBox.Show(this,
                             "Bu dosya türü güvenlik için uygulamadan açılmaz.\nBir klasöre kaydetmek ister misiniz?",
                             file.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    SaveAs(message);
                break;
        }
    }

    private void OpenWithShell(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            ReportError("Dosyayı açacak bir uygulama bulunamadı.");
        }
    }

    private void SaveAs(ChatMessage message)
    {
        if (message.LocalPath is not { } source || message.File is not { } file)
            return;

        using var dialog = new SaveFileDialog { FileName = AttachmentCache.SafeName(file.Name), Filter = "Tüm dosyalar|*.*" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            File.Copy(source, dialog.FileName, overwrite: true);
            if (!message.IsOwn)
                AttachmentCache.MarkAsReceived(dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ReportError("Dosya kaydedilemedi: " + ex.Message);
        }
    }

    private void ShowMessageMenu(ChatMessage message, Point screen)
    {
        ContextMenuStrip menu = ThemedMenu.Create(this);
        bool live = CanWrite && !message.Deleted;

        if (live)
        {
            ToolStripMenuItem reactions = menu.Add(Icons.Heart, "Tepki ver");
            reactions.DropDown.Renderer = menu.Renderer;
            string mine = message.Reactions.GetValueOrDefault(_store.Me, "");
            foreach (string emoji in EmojiCatalog.Reactions)
            {
                // Aynı tepkiye ikinci kez basmak geri alır.
                reactions.DropDownItems.Add(emoji, null, (_, _) => SendQuietly(new ChatPacket
                {
                    Type = PacketType.Reaction, Id = message.Id, Content = mine == emoji ? "" : emoji
                }));
            }

            menu.Add(Icons.Reply, "Yanıtla", (_, _) =>
            {
                SetReply(message);
                messageBox.Focus();
            });
            menu.Add(Icons.Forward, "İlet…", async (_, _) => await ForwardAsync(message));
        }

        if (!message.Deleted)
            menu.Add(Icons.Copy, "Kopyala", (_, _) => Copy(message.Kind == MessageKind.Text ? message.Text : message.Preview));
        if (!message.Deleted && message.File is not null && message.LocalPath is not null)
            menu.Add(Icons.Save, "Farklı kaydet…", (_, _) => SaveAs(message));

        if (live && message.IsOwn)
        {
            if (message.Kind == MessageKind.Text)
                menu.Add(Icons.Edit, "Düzenle…", (_, _) =>
                {
                    string? text = Dialogs.Prompt(this, "Mesajı düzenle", message.Text, ProtocolRules.MaxMessageLength);
                    if (!string.IsNullOrEmpty(text) && text != message.Text)
                        SendQuietly(new ChatPacket { Type = PacketType.Edit, Id = message.Id, Content = text });
                });
            menu.Add(Icons.Delete, "Herkesten sil", (_, _) =>
            {
                if (MessageBox.Show(this, "Mesaj herkesten silinsin mi?", "Sil", MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) == DialogResult.Yes)
                    SendQuietly(new ChatPacket { Type = PacketType.Delete, Id = message.Id });
            });
        }

        if (menu.Items.Count > 0)
            menu.Show(screen);
    }

    private static void Copy(string text)
    {
        if (text.Length == 0)
            return;
        try
        {
            Clipboard.SetText(text);
        }
        catch (ExternalException)
        {
            // Pano başka bir uygulama tarafından kilitli.
        }
    }

    private async Task ForwardAsync(ChatMessage message)
    {
        List<Conversation> targets = _store.Ordered().Where(c => c.Active).ToList();
        // Aynı adlı grup ve kişi karışmasın diye listede tür de gösterilir.
        List<string> labels = targets
            .Select(c => c.Type == ConversationType.Group ? $"👥 {c.Title} ({c.Target[..4]})" : c.Title)
            .ToList();
        if (Dialogs.Pick(this, "Mesajı ilet", labels) is not { } choice)
            return;

        foreach (string label in choice.Selected)
        {
            Conversation target = targets[labels.IndexOf(label)];
            var packet = new ChatPacket
            {
                Type = target.MessageType, Target = target.Target, Kind = message.Kind,
                Content = message.Text, File = message.File
            };
            if (!await SendPacketAsync(packet))
                break;
        }
    }
}
