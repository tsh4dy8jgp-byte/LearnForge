// lab:begin Step 8, from memory. Write Memory.Failures(entries) for an IEnumerable<LogEntry>. Return a string array of distinct test names at Error level in first-seen order. Preserve case. Read the input once.
public static class Memory
{
    public static string[] Failures(IEnumerable<LogEntry> entries)
    {
        var seen = new HashSet<string>();
        return entries.Where(e => e.Level == LogLevel.Error && seen.Add(e.Test)).Select(e => e.Test).ToArray();
    }
}
// lab:end
