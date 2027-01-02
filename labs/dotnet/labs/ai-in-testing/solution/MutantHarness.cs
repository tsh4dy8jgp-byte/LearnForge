public sealed record MutantScore(
    string[] Killed,
    string[] Survivors,
    string[] IdleTests);

/// <summary>
/// Runs a suite of tests against a spec function and 5 planted product mutants.
/// - First run every test against spec; throw InvalidOperationException naming the test if it fails.
/// - Killed: mutants failed by at least one test (in mutants order).
/// - Survivors: mutants failed by no test (in mutants order).
/// - IdleTests: tests that kill zero mutants (in tests order).
/// </summary>
public static class MutantHarness
{
    public static MutantScore Run(
        Func<ShippingRequest, int> spec,
        IReadOnlyDictionary<string, Func<ShippingRequest, int>> mutants,
        IReadOnlyDictionary<string, Action<Func<ShippingRequest, int>>> tests)
    {
        // lab:begin Step 4: verify all tests pass against spec, then compute Killed, Survivors, and IdleTests.
        // lab:give return new([], [], []);
        foreach (var test in tests)
        {
            if (Fails(test.Value, spec))
                throw new InvalidOperationException($"Test '{test.Key}' failed against the correct spec.");
        }

        var killed = new List<string>();
        var survivors = new List<string>();
        foreach (var mutant in mutants)
        {
            if (tests.Values.Any(t => Fails(t, mutant.Value)))
                killed.Add(mutant.Key);
            else
                survivors.Add(mutant.Key);
        }

        var idle = tests
            .Where(t => !mutants.Values.Any(m => Fails(t.Value, m)))
            .Select(t => t.Key)
            .ToArray();

        return new(killed.ToArray(), survivors.ToArray(), idle);

        static bool Fails(Action<Func<ShippingRequest, int>> test, Func<ShippingRequest, int> target)
        {
            try { test(target); return false; }
            catch (Exception) { return true; }
        }
        // lab:end
    }
}
