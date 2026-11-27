using NAudio.Wave;

namespace YMH219.ChatApp.Services;

/// <summary>Sesli mesaj kaydı: 16 kHz, 16 bit, mono WAV (dakikada ~1,9 MB).</summary>
public sealed class VoiceRecorder : IDisposable
{
    public const int MaxSeconds = 180;

    private readonly WaveInEvent _input;
    private readonly WaveFileWriter _writer;
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly DateTime _started = DateTime.Now;

    /// <exception cref="InvalidOperationException">Mikrofon yok veya kullanılamıyor.</exception>
    public VoiceRecorder()
    {
        if (WaveInEvent.DeviceCount == 0)
            throw new InvalidOperationException("Mikrofon bulunamadı.");

        FilePath = AttachmentCache.NewTempPath("sesli-mesaj.wav");
        _input = new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1) };
        _writer = new WaveFileWriter(FilePath, _input.WaveFormat);
        _input.DataAvailable += (_, e) =>
        {
            if (_writer.TotalTime.TotalSeconds < MaxSeconds)
                _writer.Write(e.Buffer, 0, e.BytesRecorded);
        };
        _input.RecordingStopped += (_, _) => _stopped.TrySetResult();
        try
        {
            _input.StartRecording();
        }
        catch (NAudio.MmException ex)
        {
            Dispose();
            throw new InvalidOperationException("Mikrofon açılamadı. Windows gizlilik ayarlarını kontrol edin.", ex);
        }
    }

    public string FilePath { get; }
    public int ElapsedSeconds => (int)(DateTime.Now - _started).TotalSeconds;

    /// <summary>Kaydı bitirir ve süreyi saniye olarak döner.</summary>
    public async Task<int> StopAsync()
    {
        _input.StopRecording();
        await Task.WhenAny(_stopped.Task, Task.Delay(1000));
        int seconds = (int)Math.Round(_writer.TotalTime.TotalSeconds);
        Dispose();
        return seconds;
    }

    public void Dispose()
    {
        _input.Dispose();
        _writer.Dispose();
    }
}

/// <summary>Aynı anda tek sesli mesaj çalar.</summary>
public sealed class VoicePlayer : IDisposable
{
    private WaveOutEvent? _output;
    private AudioFileReader? _reader;

    public string? PlayingId { get; private set; }

    public double Progress => _reader is null || _reader.Length == 0 ? 0 : (double)_reader.Position / _reader.Length;

    public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing;

    /// <exception cref="InvalidOperationException">Dosya veya ses aygıtı açılamadı.</exception>
    public void Toggle(string id, string path)
    {
        if (PlayingId == id && IsPlaying)
        {
            Stop();
            return;
        }

        Stop();
        try
        {
            _reader = new AudioFileReader(path);
            _output = new WaveOutEvent();
            _output.Init(_reader);
            _output.Play();
            PlayingId = id;
        }
        catch (Exception ex) // Bozuk dosya veya aygıt hataları farklı istisna türleri fırlatır.
        {
            Stop();
            throw new InvalidOperationException("Ses oynatılamadı.", ex);
        }
    }

    public void Stop()
    {
        _output?.Dispose();
        _reader?.Dispose();
        _output = null;
        _reader = null;
        PlayingId = null;
    }

    /// <summary>Dalga formu çubukları (0..1). Okunamazsa düz çizgi.</summary>
    public static float[] Peaks(string path, int bars)
    {
        var peaks = new float[bars];
        try
        {
            using var reader = new AudioFileReader(path);
            long samples = reader.Length / sizeof(float);
            long perBar = Math.Max(1, samples / bars);
            var buffer = new float[4096];
            long index = 0;
            int read;
            while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                for (int i = 0; i < read; i++, index++)
                {
                    int bar = (int)Math.Min(bars - 1, index / perBar);
                    peaks[bar] = Math.Max(peaks[bar], Math.Abs(buffer[i]));
                }
            }

            float max = peaks.Max();
            if (max > 0)
                for (int i = 0; i < bars; i++)
                    peaks[i] /= max;
        }
        catch (Exception)
        {
            // Geçersiz ses dosyası: çubuklar boş kalır.
        }

        return peaks;
    }

    public void Dispose() => Stop();
}
