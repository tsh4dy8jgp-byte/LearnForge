/// <summary>A folder for the files of one test. It exists until Dispose, which may be called twice.</summary>
public sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test-" + Guid.NewGuid().ToString("N"));

    // lab:begin Step 4: create the folder in the constructor, and delete it with its files in Dispose.
    // lab:give public TempFolder()
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    // lab:give
    // lab:give public void Dispose()
    // lab:give {
    // lab:give }
    public TempFolder() => Directory.CreateDirectory(Path);

    public void Dispose()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
    // lab:end
}

public static class Resources
{
    /// <summary>Opens both, or neither: when the second cannot be opened, the first is closed again.</summary>
    public static (IDisposable First, IDisposable Second) OpenBoth(Func<IDisposable> first, Func<IDisposable> second)
    {
        // lab:begin Step 5: who disposes the first one when the second throws?
        var opened = first();
        try { return (opened, second()); }
        catch
        {
            opened.Dispose();
            throw;
        }
        // lab:end
    }

    /// <summary>Reads a log that the application under test still has open and writes to.</summary>
    public static string ReadLive(string path)
    {
        // lab:begin Step 6: File.ReadAllText asks that nobody else writes.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
        // lab:end
    }
}
