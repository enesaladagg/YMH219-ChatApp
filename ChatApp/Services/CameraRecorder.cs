using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;
using Windows.Storage;

namespace YMH219.ChatApp.Services;

/// <summary>Windows MediaCapture ile kamera önizlemesi ve MP4 görüntülü mesaj kaydı.</summary>
public sealed class CameraRecorder : IAsyncDisposable
{
    private readonly MediaCapture _capture = new();
    private MediaFrameReader? _reader;
    private LowLagMediaRecording? _recording;

    /// <summary>Her yeni önizleme karesi (arka plan iş parçacığında); alan kişi Bitmap'i Dispose eder.</summary>
    public event Action<Bitmap>? FrameArrived;

    /// <exception cref="Exception">Kamera yok, meşgul veya gizlilik ayarıyla engelli.</exception>
    public async Task StartPreviewAsync()
    {
        await _capture.InitializeAsync(new MediaCaptureInitializationSettings
        {
            StreamingCaptureMode = StreamingCaptureMode.AudioAndVideo,
            MemoryPreference = MediaCaptureMemoryPreference.Cpu
        });

        MediaFrameSource source = _capture.FrameSources.Values
            .FirstOrDefault(s => s.Info.SourceKind == MediaFrameSourceKind.Color)
            ?? throw new InvalidOperationException("Renkli kamera bulunamadı.");
        _reader = await _capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
        _reader.FrameArrived += OnFrame;
        await _reader.StartAsync();
    }

    private void OnFrame(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
    {
        using MediaFrameReference? frame = sender.TryAcquireLatestFrame();
        SoftwareBitmap? source = frame?.VideoMediaFrame?.SoftwareBitmap;
        if (source is null || FrameArrived is null)
            return;

        using SoftwareBitmap converted = SoftwareBitmap.Convert(source, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
        var pixels = new byte[converted.PixelWidth * converted.PixelHeight * 4];
        converted.CopyToBuffer(pixels.AsBuffer());

        var bitmap = new Bitmap(converted.PixelWidth, converted.PixelHeight, PixelFormat.Format32bppRgb);
        BitmapData data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.WriteOnly,
            bitmap.PixelFormat);
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bitmap.UnlockBits(data);
        FrameArrived.Invoke(bitmap);
    }

    public async Task<string> StartRecordingAsync()
    {
        string path = AttachmentCache.NewTempPath("goruntulu-mesaj.mp4");
        StorageFolder folder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(path));
        StorageFile file = await folder.CreateFileAsync(Path.GetFileName(path), CreationCollisionOption.ReplaceExisting);
        _recording = await _capture.PrepareLowLagRecordToStorageFileAsync(
            MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Vga), file);
        await _recording.StartAsync();
        return path;
    }

    public async Task StopRecordingAsync()
    {
        if (_recording is null)
            return;
        await _recording.FinishAsync();
        _recording = null;
    }

    /// <summary>Windows'un ürettiği video küçük resmi; yoksa null.</summary>
    public static async Task<Bitmap?> ThumbnailAsync(string path)
    {
        try
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(path);
            using var thumbnail = await file.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.VideosView, 320);
            if (thumbnail is null || thumbnail.Type != Windows.Storage.FileProperties.ThumbnailType.Image)
                return null;
            using Stream stream = thumbnail.AsStreamForRead();
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch (Exception)
        {
            return null; // Küçük resim isteğe bağlıdır.
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await StopRecordingAsync();
            if (_reader is not null)
            {
                _reader.FrameArrived -= OnFrame;
                await _reader.StopAsync();
                _reader.Dispose();
                _reader = null;
            }
        }
        catch (Exception)
        {
            // Kapanışta aygıt hataları yok sayılır.
        }

        _capture.Dispose();
    }
}
