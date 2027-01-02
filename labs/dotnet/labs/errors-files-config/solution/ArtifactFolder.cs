/// <summary>
/// Collects screenshots and logs of one test, and keeps them only when they are needed.
/// - new ArtifactFolder(parent, test) creates a folder below parent. Its name is the test's name, where every character other than
///   a letter, a digit, "-" or "_" is replaced by "_". If that folder exists, the name gets "-2", then "-3", and so on.
/// - Path is the full path of the folder.
/// - Save(name, text) writes a file and returns its full path. A name with a folder in it, such as "../x", is an ArgumentException.
/// - Dispose deletes the folder, unless Keep was called. A second Dispose does nothing.
/// - Save after Dispose is an ObjectDisposedException.
/// </summary>
public sealed class ArtifactFolder : IDisposable
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public void Dispose() => throw new NotImplementedException();
    private bool keep;
    private bool disposed;

    public ArtifactFolder(string parent, string test)
    {
        var name = string.Concat(test.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
        Path = System.IO.Path.GetFullPath(System.IO.Path.Combine(parent, name));
        for (var number = 2; Directory.Exists(Path); number++)
            Path = System.IO.Path.GetFullPath(System.IO.Path.Combine(parent, $"{name}-{number}"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Keep() => keep = true;

    public string Save(string name, string text)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.AsSpan().IndexOfAny('/', '\\') >= 0)
            throw new ArgumentException($"\"{name}\" is not a plain file name.", nameof(name));
        var path = System.IO.Path.Combine(Path, name);
        File.WriteAllText(path, text);
        return path;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (!keep) Directory.Delete(Path, recursive: true);
    }
    // lab:end
}
