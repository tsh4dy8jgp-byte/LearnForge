/// <summary>A small check of a system under test. Subclasses decide what it does.</summary>
public abstract class Probe(string name)
{
    public string Name { get; } = name;

    public abstract bool Run();

    /// <summary>"database: ok" or "database: failed".</summary>
    // lab:begin Step 2: give Probe a text of its own.
    // lab:give
    public override string ToString() => $"{Name}: {(Run() ? "ok" : "failed")}";
    // lab:end
}

/// <summary>Passes when the code is in the 200s.</summary>
// lab:begin Step 1: derive from Probe and pass the name on.
// lab:give public sealed class StatusProbe(string name, int status)
// lab:give {
// lab:give }
public sealed class StatusProbe(string name, int status) : Probe(name)
{
    public override bool Run() => status is >= 200 and <= 299;
}
// lab:end

public interface IReporter
{
    void Report(string line);
}

/// <summary>Keeps the lines in memory. Nobody outside can add to Lines except through Report.</summary>
// lab:begin Step 3: implement IReporter, and expose Lines for reading only.
// lab:give public sealed class MemoryReporter
// lab:give {
// lab:give }
public sealed class MemoryReporter : IReporter
{
    private readonly List<string> lines = [];
    public IReadOnlyList<string> Lines => lines;
    public void Report(string line) => lines.Add(line);
}
// lab:end

public static class Durations
{
    /// <summary>"450 ms" below one second, "2.5 s" from there on.</summary>
    public static string Format(TimeSpan time)
    {
        // lab:begin Step 4: one decimal for seconds.
        return time.TotalSeconds < 1 ? $"{time.TotalMilliseconds:0} ms" : $"{time.TotalSeconds:0.0} s";
        // lab:end
    }

    // lab:begin Step 4: add an overload that takes milliseconds as an int and reuses the method above.
    // lab:give
    public static string Format(int milliseconds) => Format(TimeSpan.FromMilliseconds(milliseconds));
    // lab:end
}
