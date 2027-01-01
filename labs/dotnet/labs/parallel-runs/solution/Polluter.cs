/// <summary>
/// Finds the test that makes another one fail, because it leaves something behind.
/// - run(tests) runs these tests in this order, and returns true when the victim, the last one, passes.
/// - Exactly one of the tests in before may be guilty. They are in the order of the full run.
/// - The result is its name. "fails alone" when the victim fails without help. "not found" when it passes even after all others.
/// - For 200 tests you have 12 runs.
/// </summary>
public static class Polluter
{
    public static string Find(string victim, string[] before, Func<string[], bool> run)
    {
        // lab:begin Challenge: fulfil the contract above.
        if (!run([victim])) return "fails alone";
        var suspects = before;
        if (run([.. suspects, victim])) return "not found";
        while (suspects.Length > 1)
        {
            var half = suspects[..(suspects.Length / 2)];
            suspects = run([.. half, victim]) ? suspects[half.Length..] : half;
        }
        return suspects[0];
        // lab:end
    }
}
