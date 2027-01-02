using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

public static class Logs
{
    /// <summary>Counts the lines that contain ERROR. The log can be larger than the memory, and the caller goes on using the stream.</summary>
    public static int CountErrors(Stream log)
    {
        // lab:begin Step 1: read line by line, and leave the stream open.
        using var reader = new StreamReader(log, leaveOpen: true);
        var count = 0;
        while (reader.ReadLine() is { } line)
            if (line.Contains("ERROR")) count++;
        return count;
        // lab:end
    }

    /// <summary>The last lines of a log, for the message of a failed test. Keeps no more than this number of lines in memory.</summary>
    public static string[] LastLines(TextReader log, int count)
    {
        // lab:begin Step 2: a queue forgets what you do not need any more.
        var last = new Queue<string>();
        while (log.ReadLine() is { } line)
        {
            last.Enqueue(line);
            if (last.Count > count) last.Dequeue();
        }
        return last.ToArray();
        // lab:end
    }

    /// <summary>Whether a download is a PNG picture. Reads the first 8 bytes only. A shorter stream is not a picture.</summary>
    public static bool IsPng(Stream download)
    {
        // lab:begin Step 3: one Read may return fewer bytes than you ask for.
        Span<byte> start = stackalloc byte[8];
        return download.ReadAtLeast(start, 8, throwOnEndOfStream: false) == 8 && BinaryPrimitives.ReadUInt64BigEndian(start) == 0x89504E470D0A1A0A;
        // lab:end
    }

    /// <summary>Saves a download and returns its SHA-256 as lower-case hex. Never holds the whole file in memory.</summary>
    public static string SaveWithHash(Stream download, string path)
    {
        // lab:begin Step 4: let the bytes pass through the hash on their way to the file.
        using var hash = SHA256.Create();
        using (var file = File.Create(path))
        using (var through = new CryptoStream(file, hash, CryptoStreamMode.Write))
            download.CopyTo(through);
        return Convert.ToHexStringLower(hash.Hash!);
        // lab:end
    }

    /// <summary>Writes lines as UTF-8 without a byte order mark, each ended by "\n". The stream stays open, and everything has arrived in it.</summary>
    public static void WriteLines(Stream target, IEnumerable<string> lines)
    {
        // lab:begin Step 5: a StreamWriter keeps text back until it is flushed or disposed.
        using var writer = new StreamWriter(target, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true) { NewLine = "\n" };
        foreach (var line in lines) writer.WriteLine(line);
        // lab:end
    }

    /// <summary>A text as gzip, as a server would send it.</summary>
    public static byte[] Compress(string text)
    {
        // lab:begin Step 6: the end of a gzip file is written when the GZipStream is closed.
        using var result = new MemoryStream();
        using (var zip = new GZipStream(result, CompressionLevel.Fastest))
            zip.Write(Encoding.UTF8.GetBytes(text));
        return result.ToArray();
        // lab:end
    }

    /// <summary>A stream with these lines, ready to be uploaded: whoever reads it gets everything.</summary>
    public static Stream Upload(params string[] lines)
    {
        // lab:begin Step 7: after writing, a stream stands at its end.
        var stream = new MemoryStream();
        WriteLines(stream, lines);
        stream.Position = 0;
        return stream;
        // lab:end
    }
}
