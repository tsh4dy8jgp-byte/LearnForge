public record MutantReport(string[] Survivors, string[] Idle);

/// <summary>
/// Measures how sharp tests are. A test gets the product as a function, and throws an exception when it is not satisfied.
/// - First, each test runs against the correct product. One that is red there is an InvalidOperationException with the name of the test.
/// - Then each test runs against each broken version.
/// - Survivors: the broken versions that no test finds, in the order of broken.
/// - Idle: the tests that find none of the broken versions, in the order of tests.
/// </summary>
public static class Mutants
{
    public static MutantReport Run<T>(T product, IReadOnlyDictionary<string, T> broken, IReadOnlyDictionary<string, Action<T>> tests)
    {
        // lab:begin Challenge: fulfil the contract above.
        foreach (var test in tests)
            if (Fails(test.Value, product)) throw new InvalidOperationException($"The test \"{test.Key}\" is red for the correct product.");
        var sound = tests.ToDictionary();
        var survivors = broken.Where(b => !tests.Values.Any(t => Fails(t, b.Value))).Select(b => b.Key).ToArray();
        var idle = sound.Where(t => !broken.Values.Any(b => Fails(t.Value, b))).Select(t => t.Key).ToArray();
        return new(survivors, idle);

        static bool Fails(Action<T> test, T version)
        {
            try { test(version); return false; }
            catch (Exception) { return true; }
        }
        // lab:end
    }
}
