public static class Estimate
{
    public static double Typical(double[] pilot)
    {
        // lab:begin Step 1: the middle.
        var sorted = pilot.Order().ToArray();
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
        // lab:end
    }

    /// <summary>The hours for count tests like the pilot tests, and the fixed work once.</summary>
    public static (double Low, double High) Range(double[] pilot, int count, double fixedHours)
    {
        // lab:begin Step 2: two ends, from the same ten numbers.
        return (fixedHours + count * Typical(pilot), fixedHours + count * Within(pilot, 0.8));
        // lab:end
    }

    /// <summary>The time that the given share of the values stayed within. Nearest rank.</summary>
    public static double Within(double[] values, double share)
    {
        // lab:begin Step 2: position ceil(share x n), counted from 1.
        return values.Order().ElementAt((int)Math.Ceiling(share * values.Length) - 1);
        // lab:end
    }

    public static int? RunsUntilItPays(double buildHours, double minutesByHand, double minutesOfCare)
    {
        // lab:begin Step 3: what does one run save?
        var saved = minutesByHand - minutesOfCare;
        if (saved <= 0) return null;
        return (int)Math.Ceiling(buildHours * 60 / saved);
        // lab:end
    }
}
