/// <summary>
/// Plays a bad network in tests. It wraps another stream.
/// - Every read returns at most "chunk" bytes, whatever the caller asks for. A chunk below 1 is an ArgumentOutOfRangeException.
/// - After "failAfter" bytes in total, the next read throws an IOException with the message "connection lost". The bytes before it all arrive.
///   Without failAfter the stream ends normally.
/// - Asking for zero bytes returns 0 and never fails.
/// - Read and ReadAsync behave the same, with an array and with a Span or Memory.
/// - It can only be read: CanSeek and CanWrite are false, and Length, Position, Seek, SetLength and Write are a NotSupportedException.
/// - Dispose closes the inner stream.
/// </summary>
public sealed class UnreliableStream(Stream inner, int chunk, long? failAfter = null) : Stream
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public override bool CanRead => throw new NotImplementedException();
    // lab:give public override bool CanSeek => throw new NotImplementedException();
    // lab:give public override bool CanWrite => throw new NotImplementedException();
    // lab:give public override long Length => throw new NotImplementedException();
    // lab:give public override long Position { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    // lab:give public override void Flush() => throw new NotImplementedException();
    // lab:give public override int Read(byte[] buffer, int offset, int count) => throw new NotImplementedException();
    // lab:give public override long Seek(long offset, SeekOrigin origin) => throw new NotImplementedException();
    // lab:give public override void SetLength(long value) => throw new NotImplementedException();
    // lab:give public override void Write(byte[] buffer, int offset, int count) => throw new NotImplementedException();
    private readonly int chunk = chunk >= 1 ? chunk : throw new ArgumentOutOfRangeException(nameof(chunk));
    private long left = failAfter ?? long.MaxValue;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private int Allowed(int wanted) => wanted == 0 ? 0 : left <= 0 ? throw new IOException("connection lost") : (int)Math.Min(Math.Min(wanted, chunk), left);

    public override int Read(Span<byte> buffer)
    {
        var read = inner.Read(buffer[..Allowed(buffer.Length)]);
        left -= read;
        return read;
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
    {
        var read = await inner.ReadAsync(buffer[..Allowed(buffer.Length)], cancel);
        left -= read;
        return read;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancel) => ReadAsync(buffer.AsMemory(offset, count), cancel).AsTask();

    protected override void Dispose(bool disposing)
    {
        if (disposing) inner.Dispose();
        base.Dispose(disposing);
    }
    // lab:end
}
