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
            catch (UnauthorizedAccessException) { Thread.Sleep(50); AllowDeleting(); }
    }

    /// <summary>Git writes its objects as read-only files, and Windows does not delete those.</summary>
    private void AllowDeleting()
    {
        try { foreach (var file in Directory.EnumerateFiles(Path, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
