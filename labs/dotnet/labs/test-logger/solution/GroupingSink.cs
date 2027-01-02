/// <summary>
/// Parallel tests write their lines at the same time. This sink keeps the lines of one test together.
/// - Write(test, line) keeps the line. It may be called from several threads.
/// - Complete(test) passes the lines of this test on to target, in the order in which they were written, without lines of other tests
///   in between, and then forgets them. A test without lines passes nothing on.
/// - After Complete, the same name starts again with an empty group, because tests are repeated.
/// - Dispose passes on what is left, test by test in the order of their first line, with "(incomplete) " in front of every line.
///   Write after Dispose is an ObjectDisposedException. A second Dispose does nothing.
/// </summary>
public sealed class GroupingSink(ILogSink target) : IDisposable
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public void Dispose() => target.Write("TODO");
    private readonly Lock gate = new();
    private readonly List<(string Test, List<string> Lines)> groups = [];
    private bool disposed;

    public void Write(string test, string line)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var index = groups.FindIndex(g => g.Test == test);
            if (index < 0) groups.Add((test, [line]));
            else groups[index].Lines.Add(line);
        }
    }

    public void Complete(string test)
    {
        // The lock is held while the target writes, or the lines of two tests could mix there.
        lock (gate)
        {
            var index = groups.FindIndex(g => g.Test == test);
            if (index < 0) return;
            foreach (var line in groups[index].Lines) target.Write(line);
            groups.RemoveAt(index);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            foreach (var (_, lines) in groups)
                foreach (var line in lines) target.Write("(incomplete) " + line);
            groups.Clear();
        }
    }
    // lab:end
}
