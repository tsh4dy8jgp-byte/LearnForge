using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Labs.Checks;

/// <summary>Gives a few bytes per read, makes data as it goes, and remembers whether it was closed.</summary>
public sealed class Drip(byte[] data, int chunk = 3, int repeat = 1) : Stream
{
    private long at;
    public bool Closed;
    public long Served => at;
    /// <summary>Called after every 8 MB and at the end.</summary>
    public Action? Look;
    public override int Read(byte[] buffer, int offset, int count)
    {
        var n = (int)Math.Min(Math.Min(count, chunk), (long)data.Length * repeat - at);
        if (n == 0 || at / 8_000_000 != (at + n) / 8_000_000) Look?.Invoke();
        for (var i = 0; i < n; i++) buffer[offset + i] = data[(at + i) % data.Length];
        at += n;
        return n;
    }
    protected override void Dispose(bool disposing) => Closed = true;
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException("This stream does not know its length.");
    public override long Position { get => throw new NotSupportedException("This stream does not know its position."); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException();
    public override void SetLength(long v) => throw new NotSupportedException();
    public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
}

public static class Step1
{
    public static void Run()
    {
        var small = new Drip("10:00 INFO ok\n10:01 ERROR pay\n10:02 ERROR cart"u8.ToArray());
        Check.Equal(2, Logs.CountErrors(small), "the errors in a small log", "CountErrors");
        Check.Equal(false, small.Closed, "whether the stream was closed", "CountErrors: a StreamReader closes its stream unless you say leaveOpen: true");
        var line = Encoding.UTF8.GetBytes("2027-02-01 10:00 ERROR something went wrong here\n" + new string('x', 950) + "\n");
        // Only what is still in use counts. Garbage that waits for its collection is not the learner's fault.
        var (before, peak) = (GC.GetTotalMemory(true), 0L);
        var large = new Drip(line, 65536, 40_000) { Look = () => peak = Math.Max(peak, GC.GetTotalMemory(true) - before) };
        Check.Equal(40_000, Logs.CountErrors(large), "the errors in a log of 40 MB", "CountErrors");
        Check.That(peak < 20_000_000, "memory for a few lines", $"up to {peak / 1_000_000} MB in use", "CountErrors: do not read the whole log first");
    }
}

public static class Step2
{
    public static void Run()
    {
        Check.Sequence(["c", "d"], Logs.LastLines(new StringReader("a\nb\nc\nd"), 2), "the last two of four lines", "LastLines");
        Check.Sequence(["a"], Logs.LastLines(new StringReader("a"), 5), "the last five of one line", "LastLines: a short log");
        Check.Sequence([], Logs.LastLines(new StringReader("a\nb"), 0), "the last zero lines", "LastLines");
    }
}

public static class Step3
{
    public static void Run()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        Check.Equal(true, Logs.IsPng(new MemoryStream(png)), "a picture in memory", "IsPng");
        Check.Equal(true, Logs.IsPng(new Drip(png)), "the same picture from a network that delivers 3 bytes at a time", "IsPng: Read returns what is there, not what you ask for");
        Check.Equal(false, Logs.IsPng(new Drip("<html>an error page"u8.ToArray())), "an HTML page", "IsPng");
        Check.Equal(false, Logs.IsPng(new Drip(png[..5])), "a download that broke off after 5 bytes", "IsPng: a short stream is not an exception");
        var large = new Drip(png, 8, 1000);
        Logs.IsPng(large);
        Check.Equal(8L, large.Served, "the number of bytes that were read from a large file", "IsPng: the first 8 bytes only");
    }
}

public static class Step4
{
    public static void Run()
    {
        var data = Encoding.UTF8.GetBytes("trace data ");
        var expected = Enumerable.Repeat(data, 400_000).SelectMany(d => d).ToArray();
        var wanted = Convert.ToHexStringLower(SHA256.HashData(expected));
        expected = null;
        GC.Collect();
        var largest = GC.GetAllocatedBytesForCurrentThread();
        var hash = Logs.SaveWithHash(new Drip(data, 4096, 400_000), "download.bin");
        largest = GC.GetAllocatedBytesForCurrentThread() - largest;
        Check.Equal(wanted, hash, "the hash of a download of 4.4 MB", "SaveWithHash: ask for the hash after the last byte");
        Check.Equal(4_400_000L, new FileInfo("download.bin").Length, "the length of the file", "SaveWithHash: close the file before you return");
        Check.That(largest < 2_000_000, "memory for a small buffer", $"{largest / 1_000_000.0:0.0} MB were allocated", "SaveWithHash: do not collect the download in memory");
    }
}

public static class Step5
{
    public static void Run()
    {
        var stream = new MemoryStream();
        Logs.WriteLines(stream, ["käse", "5 €"]);
        Check.That(stream.CanWrite, "a stream that is still open", "it is closed", "WriteLines: leaveOpen");
        Check.That(stream.Length > 0, "everything has arrived in the stream", "nothing has", "WriteLines: flush or dispose the writer");
        var bytes = stream.ToArray();
        Check.That(bytes[0] != 0xEF, "no byte order mark at the start", "EF BB BF", "WriteLines: new UTF8Encoding(false)");
        Check.Equal("käse\n5 €\n", Encoding.UTF8.GetString(bytes), "the text in the stream", "WriteLines: every line ends with \\n, on Windows too");
    }
}

public static class Step6
{
    public static void Run()
    {
        var text = string.Concat(Enumerable.Repeat("line of a log\n", 500));
        var bytes = Logs.Compress(text);
        Check.That(bytes.Length is > 20 and < 3000, "a small gzip file", $"{bytes.Length} bytes", "Compress: read the result after the GZipStream is closed");
        using var zip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        Check.Equal(text, new StreamReader(zip).ReadToEnd(), "the text after unpacking", "Compress");
    }
}

public static class Step7
{
    public static void Run()
    {
        using var stream = Logs.Upload("id;name", "1;tea");
        Check.Equal("id;name\n1;tea\n", new StreamReader(stream).ReadToEnd(), "what the receiver reads", "Upload: Position");
    }
}

public static class Step11
{
    public static async Task Run()
    {
        var data = Enumerable.Range(0, 20).Select(i => (byte)i).ToArray();
        var buffer = new byte[100];
        Check.Equal(3, new UnreliableStream(new MemoryStream(data), 3).Read(buffer, 0, 100), "the bytes of one Read into an array", "Read: at most chunk bytes");
        Check.Equal(3, new UnreliableStream(new MemoryStream(data), 3).Read(buffer.AsSpan()), "the bytes of one Read into a Span", "Read(Span)");
        Check.Equal(3, await new UnreliableStream(new MemoryStream(data), 3).ReadAsync(buffer.AsMemory()), "the bytes of one ReadAsync into a Memory", "ReadAsync");
        Check.Equal(3, await new UnreliableStream(new MemoryStream(data), 3).ReadAsync(buffer, 5, 100 - 5, default), "the bytes of one ReadAsync into an array", "ReadAsync");
        Check.Equal((byte)2, buffer[7], "the third byte, read to offset 5", "ReadAsync: the offset");
        var copy = new MemoryStream();
        new UnreliableStream(new MemoryStream(data), 7).CopyTo(copy);
        Check.Sequence(data, copy.ToArray(), "a full copy without failAfter", "Read: the stream ends normally");

        foreach (var asynchronous in new[] { false, true })
        {
            var broken = new UnreliableStream(new MemoryStream(data), 4, 10);
            var arrived = new MemoryStream();
            var error = await Check.ThrowsAsync<IOException>(async () => { if (asynchronous) await broken.CopyToAsync(arrived); else broken.CopyTo(arrived); }, $"{(asynchronous ? "CopyToAsync" : "CopyTo")} from a stream that fails after 10 bytes", "failAfter");
            Check.Equal("connection lost", error.Message, "the message", "failAfter");
            Check.Sequence(data[..10], arrived.ToArray(), "the bytes that arrived before the failure", "failAfter: 4, 4, and then only 2");
            try { Check.Equal(0, broken.Read(buffer, 0, 0), "asking for zero bytes after the failure", "Read: zero bytes never fail"); }
            catch (IOException) { Check.Fail("0 when zero bytes are asked for after the failure", "an IOException", "Read: zero bytes never fail"); }
        }
        var inner = new Drip(data);
        var stream = new UnreliableStream(inner, 5);
        Check.Equal((true, false, false), (stream.CanRead, stream.CanSeek, stream.CanWrite), "CanRead, CanSeek and CanWrite", "UnreliableStream");
        foreach (var (name, action) in new (string, Action)[] { ("Length", () => _ = stream.Length), ("Position", () => _ = stream.Position), ("Seek", () => stream.Seek(0, SeekOrigin.Begin)), ("Write", () => stream.Write([1], 0, 1)) })
            Check.Throws<NotSupportedException>(action, name, "UnreliableStream: it can only be read");
        Check.Throws<ArgumentOutOfRangeException>(() => new UnreliableStream(inner, 0), "a chunk of 0", "UnreliableStream: the constructor");
        stream.Dispose();
        Check.Equal(true, inner.Closed, "whether Dispose closes the inner stream", "Dispose");
    }
}

public static class Step8
{
    public static void Run()
    {
        using var report = EmptyReads.Report(["login ok", "pay failed"]);
        Check.Equal("login ok|pay failed|", new StreamReader(report).ReadToEnd().ReplaceLineEndings("|"), "what a reader gets", "Report: where is the text before the writer hands it over?");
    }
}

public static class Step9
{
    public static async Task Run()
    {
        using var copy = await EmptyReads.Keep(new MemoryStream("abc"u8.ToArray()));
        Check.Equal((0L, 3L), (copy.Position, copy.Length), "position and length of the copy", "Keep: where does a reader start?");
    }
}

public static class Step10
{
    public static void Run()
    {
        using var stream = EmptyReads.Export("größe");
        Check.Equal(true, stream.CanRead, "whether the caller can still read", "Export: what does the writer close at the end of the method?");
        Check.Equal("größe", new StreamReader(stream).ReadToEnd(), "the text", "Export: hand the text over before you go back to the start");
        Check.Equal(7L, stream.Length, "the number of bytes", "Export: no byte order mark");
        Check.That(Check.Source("EmptyReads.cs").Contains("using (") || Check.Source("EmptyReads.cs").Contains("using var"), "a using for the writer", "none", "Export: the writer should be closed");
    }
}

public static class Step12
{
    public static void Run()
    {
        foreach (var text in new[] { "érror", "", "line\n2" })
        {
            using MemoryStream body = Memory.Attachment(text);
            Check.That(body.CanRead, "a readable attachment", "closed stream", "Attachment: who owns the result?");
            Check.Equal(0L, body.Position, "first byte ready", "Attachment: check the cursor before returning");
            using var copy = new MemoryStream();
            body.CopyTo(copy);
            Check.Sequence(Encoding.UTF8.GetBytes(text), copy.ToArray(), "exact UTF-8 payload", "Attachment: check encoding and preamble");
        }
    }
}
