using System.Text;

/// <summary>Three methods with the same symptom, an empty read, and three different causes.</summary>
public static class EmptyReads
{
    /// <summary>A stream with one line for each entry. It can be read from the start.</summary>
    public static Stream Report(IEnumerable<string> lines)
    {
        var stream = new MemoryStream();
        var writer = new StreamWriter(stream);
        foreach (var line in lines) writer.WriteLine(line);
        // lab:begin Step 8: the stream is empty. Who still has the text?
        // lab:give stream.Position = 0;
        writer.Flush();
        stream.Position = 0;
        // lab:end
        return stream;
    }

    /// <summary>Keeps a download in memory. The result can be read from the start.</summary>
    public static async Task<Stream> Keep(Stream download)
    {
        var copy = new MemoryStream();
        await download.CopyToAsync(copy);
        // lab:begin Step 9: copy.Length is right, and still nothing can be read.
        // lab:give return copy;
        copy.Position = 0;
        return copy;
        // lab:end
    }

    /// <summary>A stream with the text in UTF-8, without a byte order mark. It can be read from the start.</summary>
    public static Stream Export(string text)
    {
        // lab:begin Step 10: the caller gets an ObjectDisposedException. When does using close the writer, and what does the writer close?
        // lab:give var stream = new MemoryStream();
        // lab:give using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        // lab:give writer.Write(text);
        // lab:give writer.Flush();
        // lab:give stream.Position = 0;
        // lab:give return stream;
        var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)) writer.Write(text);
        stream.Position = 0;
        return stream;
        // lab:end
    }
}
