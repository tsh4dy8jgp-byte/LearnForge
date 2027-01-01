namespace Labs.Checks;

/// <summary>A step is not done yet. It says what was expected, what happened and where to look.</summary>
public sealed class CheckFailedException(string expected, string actual, string look)
    : Exception($"Expected: {expected}\nActual: {actual}\nLook at: {look}")
{
    public string Expected { get; } = expected;
    public string Actual { get; } = actual;
    public string Look { get; } = look;
}
