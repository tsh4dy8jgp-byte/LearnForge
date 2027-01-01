// lab:begin Step 9, from memory: a record Run(Test, Ms), and a class Memory with a method Extremes(runs) that returns the Fastest and the Slowest run.
public sealed record Run(string Test, int Ms);

public static class Memory
{
    public static (Run Fastest, Run Slowest) Extremes(IEnumerable<Run> runs)
    {
        Run[] all = [.. runs];
        if (all.Length == 0) throw new ArgumentException("There are no runs.", nameof(runs));
        return (all.MinBy(r => r.Ms)!, all.MaxBy(r => r.Ms)!);
    }
}
// lab:end
