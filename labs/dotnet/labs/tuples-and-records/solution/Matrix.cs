public static class Matrix
{
    /// <summary>Counts the outcomes. The parts of the result are called Passed and Failed.</summary>
    // lab:begin Step 1: return a tuple with named parts.
    // lab:give public static object Count(IEnumerable<bool> outcomes)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static (int Passed, int Failed) Count(IEnumerable<bool> outcomes)
    {
        var (passed, failed) = (0, 0);
        foreach (var outcome in outcomes)
            if (outcome) passed++; else failed++;
        return (passed, failed);
    }
    // lab:end

    /// <summary>The slowest time for each pair of browser and system.</summary>
    public static Dictionary<(string Browser, string Os), int> Slowest(IEnumerable<(string Browser, string Os, int Ms)> runs)
    {
        // lab:begin Step 2: a tuple can be the key of a dictionary.
        var slowest = new Dictionary<(string, string), int>();
        foreach (var (browser, os, ms) in runs)
            slowest[(browser, os)] = Math.Max(ms, slowest.GetValueOrDefault((browser, os)));
        return slowest;
        // lab:end
    }
}
