namespace LearnForge.Api.Services.Content;

// Size and time of a pack file. A different stamp means that the file has to be read again.
public readonly record struct PackFileStamp(
    long Length,
    DateTime Written)
{
    public static Dictionary<string, PackFileStamp> ReadAll(IEnumerable<string> files)
    {
        var stamps = new Dictionary<string, PackFileStamp>(StringComparer.Ordinal);
        foreach (var file in files)
            try
            {
                var info = new FileInfo(file);
                stamps[file] = new(info.Length, info.LastWriteTimeUtc);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Unstable or unreadable now; seen again next scan. */ }
        return stamps;
    }
}
