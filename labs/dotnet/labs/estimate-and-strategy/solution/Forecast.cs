public record Outlook(double Low, double High, string Verdict);

/// <summary>
/// Renew(pilot, actual, total, budget): actual has the hours of the tests that are done, and total is the number of all tests.
/// - Both ends are the hours spent, and the hours for the tests that are left: Typical for Low, and Within 0.8 for High.
/// - The values come from actual when it has five or more, and otherwise from pilot and actual together.
/// - Verdict: "too long" when even Low is above the budget, "at risk" when only High is above it, and otherwise "on track".
/// </summary>
public static class Forecast
{
    public static Outlook Renew(double[] pilot, double[] actual, int total, double budget)
    {
        // lab:begin Challenge: fulfil the contract above.
        double[] values = actual.Length >= 5 ? actual : [.. pilot, .. actual];
        var left = total - actual.Length;
        var low = actual.Sum() + left * Estimate.Typical(values);
        var high = actual.Sum() + left * Estimate.Within(values, 0.8);
        return new(low, high, low > budget ? "too long" : high > budget ? "at risk" : "on track");
        // lab:end
    }
}
