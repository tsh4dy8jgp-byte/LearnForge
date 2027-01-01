namespace Labs.Engine;

/// <summary>A temporary folder that disappears with the check that used it.</summary>
public sealed class ScratchFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("lab-").FullName;

    public string Sub(string name) => Directory.CreateDirectory(System.IO.Path.Combine(Path, name)).FullName;

    public void Dispose()
    {
        for (var attempt = 0; attempt < 5; attempt++)
            try { Directory.Delete(Path, recursive: true); return; }
            // Windows releases the files of a stopped process a moment later.
            catch (IOException) { Thread.Sleep(50); }
            catch (UnauthorizedAccessException) { Thread.Sleep(50); }
    }
}
