using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

/// <summary>Görüntülü mesaj kaydı. Kamera yalnızca bu pencere açıkken kullanılır.</summary>
internal sealed class CameraForm : Form
{
    private const int MaxSeconds = 60;

    private readonly CameraRecorder _camera = new();
    private readonly PictureBox _preview = new() { Bounds = new Rectangle(16, 16, 480, 360), SizeMode = PictureBoxSizeMode.Zoom };
    private readonly Label _status = new() { Bounds = new Rectangle(16, 386, 200, 34), TextAlign = ContentAlignment.MiddleLeft };
    private readonly ModernButton _record = new() { Text = "Kayda başla", Icon = Icons.Video, Bounds = new Rectangle(356, 386, 140, 34), Enabled = false };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    private DateTime _started;
    private bool _recording;
    private bool _busy;
    private bool _released;
    private int _framePending;

    public CameraForm()
    {
        Text = "Görüntülü mesaj";
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(512, 436);
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        _preview.BackColor = Color.Black;
        Controls.AddRange([_preview, _status, _record]);
        Theme.Apply(this);
        Dialogs.ScaleToDpi(this, null);
        _record.Click += async (_, _) => await ToggleAsync();
        _timer.Tick += async (_, _) => await TickAsync();
    }

    public string? ResultPath { get; private set; }
    public int Seconds { get; private set; }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _status.Text = "Kamera açılıyor…";
        _camera.FrameArrived += ShowFrame;
        try
        {
            await _camera.StartPreviewAsync();
            if (IsDisposed || _released)
                return;
            _status.Text = "Hazır";
            _record.Enabled = true;
        }
        catch (Exception ex) // WinRT aygıt hataları çeşitli türlerde gelir.
        {
            if (!IsDisposed)
                _status.Text = "Kamera açılamadı";
            MessageBox.Show(this, "Kamera veya mikrofon kullanılamıyor.\nWindows gizlilik ayarlarını kontrol edin.\n\n" +
                                  ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Arayüz bir kareyi çizmeden yenisi kuyruğa konmaz.
    private void ShowFrame(Bitmap frame)
    {
        if (Interlocked.Exchange(ref _framePending, 1) == 1 || !IsHandleCreated || IsDisposed)
        {
            frame.Dispose();
            return;
        }

        this.OnUi(() =>
        {
            Image? old = _preview.Image;
            _preview.Image = frame;
            old?.Dispose();
            Interlocked.Exchange(ref _framePending, 0);
        });
    }

    private async Task ToggleAsync()
    {
        if (_busy)
            return;
        _busy = true;
        try
        {
            if (!_recording)
            {
                ResultPath = await _camera.StartRecordingAsync();
                _recording = true;
                _started = DateTime.Now;
                _record.Text = "Gönder";
                _record.Icon = Icons.Send;
                _record.Variant = ButtonVariant.Danger;
                _timer.Start();
            }
            else
            {
                _timer.Stop();
                await _camera.StopRecordingAsync();
                _recording = false;
                Seconds = Math.Max(1, (int)(DateTime.Now - _started).TotalSeconds);
                _status.Text = "Video hazırlanıyor…";
                await ReleaseCameraAsync(); // Dosya, gönderilmeden önce serbest kalsın.
                DialogResult = DialogResult.OK;
            }
        }
        catch (Exception ex)
        {
            ResultPath = null;
            MessageBox.Show(this, "Video kaydedilemedi:\n" + ex.Message, Text);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task TickAsync()
    {
        int seconds = (int)(DateTime.Now - _started).TotalSeconds;
        _status.Text = $"● Kayıt {seconds / 60}:{seconds % 60:00} / 1:00";
        if (seconds >= MaxSeconds)
            await ToggleAsync();
    }

    protected override async void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        await ReleaseCameraAsync();
        _preview.Image?.Dispose();
    }

    private async Task ReleaseCameraAsync()
    {
        if (_released)
            return;
        _released = true;
        _timer.Dispose();
        _camera.FrameArrived -= ShowFrame;
        await _camera.DisposeAsync(); // Kamera ışığı söner.
    }
}
