namespace YMH219.ChatApp.Network;

/// <summary>
/// Okunan akışta '\n' görmeden biriken bayt sayısını sınırlar. ReadLineAsync tek başına sınırsızdır;
/// satır sonu hiç göndermeyen bir taraf aksi hâlde belleği tüketebilirdi.
/// </summary>
internal sealed class LineLimitStream(Stream inner, int maxLineBytes) : Stream
{
    private int _pending;

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int read = await inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        Inspect(buffer.Span[..read]);
        return read;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count)
    {
        int read = inner.Read(buffer, offset, count);
        Inspect(buffer.AsSpan(offset, read));
        return read;
    }

    private void Inspect(ReadOnlySpan<byte> data)
    {
        int lastNewLine = data.LastIndexOf((byte)'\n');
        _pending = lastNewLine >= 0 ? data.Length - lastNewLine - 1 : _pending + data.Length;
        if (_pending > maxLineBytes)
            throw new IOException("Paket izin verilen boyutu aştı.");
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
