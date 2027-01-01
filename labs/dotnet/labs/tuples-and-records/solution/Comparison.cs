/// <summary>One expectation about a response.</summary>
public sealed record Expectation(int Status, string ContentType, decimal Total, string? Currency);

/// <summary>A difference between two objects. It deconstructs into field, expected and actual.</summary>
public readonly record struct Difference(string Field, object? Expected, object? Actual);

public static class Comparison
{
    /// <summary>
    /// Explains why two expectations are not equal, so a failed test shows every difference at once.
    /// - The result has one Difference for each field that differs, in the order of the declaration. Equal objects give an empty list.
    /// - ContentType ignores case and everything from the first ";" on: "application/json; charset=utf-8" equals "Application/JSON".
    /// - Total may differ by at most the tolerance. A negative tolerance is an ArgumentOutOfRangeException.
    /// - Fields listed in ignore are not compared. A name that is not a field is an ArgumentException, so a typo cannot hide a difference.
    /// - A Difference holds the original values, not the normalized ones.
    /// </summary>
    public static IReadOnlyList<Difference> Differences(Expectation expected, Expectation actual, decimal tolerance = 0, params string[] ignore)
    {
        // lab:begin Challenge: fulfil the contract above.
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);
        static string Media(string type) => type.Split(';')[0].Trim();
        (string Field, object? Expected, object? Actual, bool Same)[] fields =
        [
            (nameof(Expectation.Status), expected.Status, actual.Status, expected.Status == actual.Status),
            (nameof(Expectation.ContentType), expected.ContentType, actual.ContentType, Media(expected.ContentType).Equals(Media(actual.ContentType), StringComparison.OrdinalIgnoreCase)),
            (nameof(Expectation.Total), expected.Total, actual.Total, Math.Abs(expected.Total - actual.Total) <= tolerance),
            (nameof(Expectation.Currency), expected.Currency, actual.Currency, expected.Currency == actual.Currency),
        ];
        if (ignore.FirstOrDefault(name => !fields.Any(f => f.Field == name)) is { } unknown)
            throw new ArgumentException($"Expectation has no field \"{unknown}\".", nameof(ignore));
        return fields.Where(f => !f.Same && !ignore.Contains(f.Field)).Select(f => new Difference(f.Field, f.Expected, f.Actual)).ToArray();
        // lab:end
    }
}
