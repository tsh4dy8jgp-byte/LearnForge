namespace LearnForge.Api.Services.Content;

// Hands the files of startup seeding to the watcher. The stamps are taken before the files are read, so anything saved
// after that moment counts as new, no matter when the watcher starts. Null means that nothing was seeded.
public sealed class SeededPackFiles
{
    public IReadOnlyDictionary<string, PackFileStamp>? Stamps { get; private set; }

    public void Record(IEnumerable<string> files) => Stamps = PackFileStamp.ReadAll(files);
}
