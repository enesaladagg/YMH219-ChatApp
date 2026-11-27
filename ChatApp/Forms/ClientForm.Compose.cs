using System.Drawing.Imaging;
using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

// Yazma alanı: metin, emoji/sticker, dosya, fotoğraf yapıştırma, sesli ve görüntülü mesaj.
public partial class ClientForm
{
    private readonly PickerPanel _picker = new();
    private ToolStripDropDown? _pickerDropDown;
    private VoiceRecorder? _recorder;
    private ChatMessage? _replyTo;
    private DateTime _lastTypingSent;
    private bool _sending;
    private string? _uploadStatus;

    // Yüklenen dosyanın yankısı geldiğinde yeniden indirmemek için: dosya kimliği → yerel yol.
    private readonly Dictionary<string, string> _sentFiles = [];

    private void InitializePicker()
    {
        var host = new ToolStripControlHost(_picker) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false };
        _pickerDropDown = new ToolStripDropDown { Padding = Padding.Empty };
        _pickerDropDown.Items.Add(host);
        _pickerDropDown.Opening += (_, _) =>
        {
            _picker.Size = new Size(LogicalToDeviceUnits(336), LogicalToDeviceUnits(310));
            host.Size = _picker.Size;
        };

        _picker.EmojiPicked += emoji =>
        {
            messageBox.SelectedText = emoji;
            _picker.Focus();
        };
        _picker.StickerPicked += async id =>
        {
            _pickerDropDown.Close();
            await SendPacketAsync(Outgoing(MessageKind.Sticker, id));
        };
        _picker.CustomStickerRequested += async () =>
        {
            _pickerDropDown.Close();
            if (PickFile("Görseller|*.png;*.jpg;*.jpeg;*.gif;*.bmp") is { } path)
                await SendFileAsync(path, MessageKind.Sticker);
        };
    }

    private void EmojiButton_Click(object? sender, EventArgs e) =>
        _pickerDropDown!.Show(emojiButton, new Point(0, -LogicalToDeviceUnits(316)));

    private ChatPacket Outgoing(MessageKind kind, string content, Attachment? file = null) => new()
    {
        Type = _current.MessageType, Target = _current.Target, Kind = kind, Content = content,
        File = file, ReplyTo = _replyTo?.Id
    };

    private bool CanWrite => Connected && _current.Active;

    private async Task<bool> SendPacketAsync(ChatPacket packet)
    {
        if (_client is not { IsConnected: true } client)
            return false;
        try
        {
            await client.SendAsync(packet);
            if (!IsDisposed)
            {
                SetReply(null);
                chatView.ScrollToEnd();
            }

            return true;
        }
        catch (ChatConnectionException ex)
        {
            ReportError(ex.Message);
            return false;
        }
    }

    private void ReportError(string text)
    {
        if (IsDisposed)
            return;
        _store.AddNotice(_current, text, error: true);
        chatView.Reload();
    }

    private async void SendButton_Click(object? sender, EventArgs e)
    {
        if (messageBox.Text.Trim().Length == 0)
            StartRecording(); // WhatsApp gibi: kutu boşken aynı düğme mikrofondur.
        else
            await SendTextAsync();
    }

    private async Task SendTextAsync()
    {
        if (_sending || !CanWrite)
            return;

        string input = messageBox.Text;
        ChatCommand command = ChatCommand.Parse(input);
        if (command.Error is not null)
        {
            ReportError(command.Error);
            return;
        }

        if (command.Text.Length == 0)
            return;

        if (command.Target is { } user)
        {
            if (_store.User(user) is null || user.Equals(_store.Me, StringComparison.OrdinalIgnoreCase))
            {
                ReportError($"\"{user}\" adlı bir kişi bulunamadı.");
                return;
            }

            Open(_store.Direct(user)); // "/w ad mesaj": o kişiyle sohbete geç.
        }

        _sending = true;
        try
        {
            if (await SendPacketAsync(Outgoing(MessageKind.Text, command.Text)) && !IsDisposed &&
                (messageBox.Text == input || messageBox.Text.Length == 0))
                messageBox.Clear(); // Gönderilemezse yazılan metin kaybolmaz.
        }
        finally
        {
            _sending = false;
        }
    }

    private async void MessageBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            await SendTextAsync();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            SetReply(null);
        }
        else if (e is { Control: true, KeyCode: Keys.V } && TryReadClipboardFiles(out List<string> files))
        {
            e.SuppressKeyPress = true;
            await SendFilesWithConfirmationAsync(files);
        }
    }

    private void MessageBox_TextChanged(object? sender, EventArgs e)
    {
        UpdateComposer();
        if (CanWrite && messageBox.TextLength > 0 && (DateTime.Now - _lastTypingSent).TotalSeconds >= 2)
        {
            _lastTypingSent = DateTime.Now;
            string target = _current.Type == ConversationType.Group ? _current.Key : _current.Target;
            SendQuietly(new ChatPacket { Type = PacketType.Typing, Target = target });
        }
    }

    private void UpdateComposer()
    {
        bool write = CanWrite;
        messageBox.Enabled = emojiButton.Enabled = attachButton.Enabled = cameraButton.Enabled = sendButton.Enabled = write;
        sendButton.Icon = messageBox.Text.Trim().Length == 0 ? Icons.Microphone : Icons.Send;
        toolTip.SetToolTip(sendButton, messageBox.Text.Trim().Length == 0 ? "Sesli mesaj kaydet" : "Mesaj Gönder");

        // Yazı kutusu dört satıra kadar büyür.
        int lines = Math.Clamp(messageBox.GetLineFromCharIndex(messageBox.TextLength) + 1, 1, 4);
        composerPanel.Height = LogicalToDeviceUnits(62) + (lines - 1) * messageBox.Font.Height;
    }

    // ---- Yanıtlama ----

    private void SetReply(ChatMessage? message)
    {
        _replyTo = message;
        replyPanel.Visible = message is not null;
        replyLabel.Text = message is null ? string.Empty
            : $"↩ {message.Sender}: {message.Preview.ReplaceLineEndings(" ")}";
    }

    private void CancelReplyButton_Click(object? sender, EventArgs e) => SetReply(null);

    private void ClearDraftContext()
    {
        SetReply(null);
        _pickerDropDown?.Close();
    }

    // ---- Dosyalar ----

    private string? PickFile(string filter)
    {
        using var dialog = new OpenFileDialog { Filter = filter };
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    private void AttachButton_Click(object? sender, EventArgs e)
    {
        ContextMenuStrip menu = ThemedMenu.Create(this);
        void Item(string icon, string text, string filter) => menu.Add(icon, text, async (_, _) =>
        {
            if (PickFile(filter) is { } path)
                await SendFileAsync(path, AttachmentCache.KindOf(path));
        });

        Item(Icons.Picture, "Fotoğraf…", "Görseller|*.png;*.jpg;*.jpeg;*.gif;*.bmp");
        Item(Icons.Video, "Video…", "Videolar|*.mp4;*.mov;*.webm;*.avi;*.mkv");
        Item(Icons.Document, "Belge / herhangi bir dosya…", "Tüm dosyalar|*.*");
        menu.Add(Icons.Music, "Ses dosyası (sesli mesaj olarak)…", async (_, _) =>
        {
            if (PickFile("Ses|*.wav;*.mp3") is { } path)
                await SendFileAsync(path, MessageKind.Voice);
        });
        menu.Show(attachButton, new Point(0, -4), ToolStripDropDownDirection.AboveRight);
    }

    /// <summary>Dosyayı yükler ve yükleme başladığı andaki sohbete gönderir.</summary>
    private async Task SendFileAsync(string path, MessageKind kind, int seconds = 0, string? displayName = null)
    {
        if (!CanWrite || _client is not { } client)
            return;

        // Hedef şimdi sabitlenir: yükleme sürerken sohbet değişirse dosya yanlış kişiye gitmesin.
        ChatPacket template = Outgoing(kind, string.Empty);
        Conversation destination = _current;
        SetReply(null);
        try
        {
            if (kind == MessageKind.Voice && seconds == 0)
                seconds = AudioSeconds(path);

            var progress = new Progress<int>(percent =>
            {
                _uploadStatus = percent < 100 ? $"gönderiliyor %{percent}" : null;
                UpdateHeader();
            });
            Attachment uploaded = await client.UploadAsync(path, displayName ?? Path.GetFileName(path), progress);
            _sentFiles[uploaded.Id] = path;
            await client.SendAsync(template with { File = uploaded with { Seconds = seconds } });
        }
        catch (Exception ex) when (ex is ChatConnectionException or IOException or UnauthorizedAccessException)
        {
            if (!IsDisposed)
            {
                _store.AddNotice(destination, ex.Message, error: true);
                chatView.Reload();
                // Gönderilemeyen dosya sessizce kaybolmuş gibi görünmesin.
                MessageBox.Show(this, ex.Message, "Dosya gönderilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            _uploadStatus = null;
            if (!IsDisposed)
                UpdateHeader();
        }
    }

    private static int AudioSeconds(string path)
    {
        try
        {
            using var reader = new NAudio.Wave.AudioFileReader(path);
            return (int)Math.Round(reader.TotalTime.TotalSeconds);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static bool TryReadClipboardFiles(out List<string> files)
    {
        files = [];
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                files = Clipboard.GetFileDropList().Cast<string>().Where(File.Exists).ToList();
            }
            else if (Clipboard.ContainsImage() && !Clipboard.ContainsText() && Clipboard.GetImage() is { } image)
            {
                using (image)
                {
                    string path = AttachmentCache.NewTempPath("pano.png");
                    image.Save(path, ImageFormat.Png);
                    files.Add(path);
                }
            }
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or IOException)
        {
            // Pano başka bir uygulama tarafından kilitli.
        }

        return files.Count > 0;
    }

    // Yapıştırma ve sürükle-bırak kazara olabildiği için önce onay istenir.
    private async Task SendFilesWithConfirmationAsync(List<string> files)
    {
        if (!CanWrite || files.Count == 0)
            return;

        Conversation destination = _current;
        string names = string.Join("\n", files.Take(5).Select(f => Path.GetFileName(f)));
        if (MessageBox.Show(this, $"{files.Count} dosya \"{destination.Title}\" sohbetine gönderilsin mi?\n\n{names}",
                "Dosya gönder", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        foreach (string file in files.Take(10))
        {
            if (destination != _current || IsDisposed)
                break;
            await SendFileAsync(file, AttachmentCache.KindOf(file));
        }
    }

    private void ChatView_DragEnter(object? sender, DragEventArgs e) =>
        e.Effect = CanWrite && e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy
            : DragDropEffects.None;

    private void ChatView_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
            BeginInvoke(async () => await SendFilesWithConfirmationAsync(paths.Where(File.Exists).ToList()));
    }

    // ---- Sesli mesaj ----

    private void StartRecording()
    {
        if (!CanWrite || _recorder is not null)
            return;

        _player.Stop();
        try
        {
            _recorder = new VoiceRecorder();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            ReportError(ex.Message);
            return;
        }

        recordPanel.Visible = true;
        composerPanel.Visible = false;
        UpdateRecordingTime();
    }

    private void UpdateRecordingTime()
    {
        if (_recorder is null)
            return;
        int seconds = _recorder.ElapsedSeconds;
        recordLabel.Text = $"● Ses kaydediliyor  {ChatMessage.Duration(seconds)}";
        recordLabel.ForeColor = Theme.Danger;
        if (seconds >= VoiceRecorder.MaxSeconds)
            recordLabel.Text = "Azami süreye ulaşıldı. Gönderin veya iptal edin.";
    }

    private async Task<(string Path, int Seconds)?> FinishRecordingAsync()
    {
        if (_recorder is not { } recorder)
            return null;
        _recorder = null;
        recordPanel.Visible = false;
        composerPanel.Visible = true;
        int seconds = await recorder.StopAsync();
        return (recorder.FilePath, seconds);
    }

    // Sohbet değişirse veya bağlantı koparsa kayıt gönderilmeden silinir.
    private async Task CancelRecordingAsync()
    {
        if (await FinishRecordingAsync() is { } recording)
            TryDelete(recording.Path);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private async void CancelRecordButton_Click(object? sender, EventArgs e) => await CancelRecordingAsync();

    private async void SendRecordButton_Click(object? sender, EventArgs e)
    {
        if (await FinishRecordingAsync() is not { } recording)
            return;

        if (recording.Seconds < 1)
        {
            TryDelete(recording.Path);
            ReportError("Kayıt çok kısa.");
            return;
        }

        await SendFileAsync(recording.Path, MessageKind.Voice, recording.Seconds, "sesli-mesaj.wav");
    }

    // ---- Görüntülü mesaj ----

    private async void CameraButton_Click(object? sender, EventArgs e)
    {
        if (!CanWrite)
            return;

        Conversation destination = _current;
        using var camera = new CameraForm();
        if (camera.ShowDialog(this) == DialogResult.OK && camera.ResultPath is { } path && destination == _current)
            await SendFileAsync(path, MessageKind.Video, camera.Seconds, "goruntulu-mesaj.mp4");
    }
}
