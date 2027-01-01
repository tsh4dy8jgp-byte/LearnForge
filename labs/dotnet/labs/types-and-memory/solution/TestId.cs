/// <summary>Identifies a test. The reporter looks up thousands of them in a HashSet.</summary>
// lab:begin Step 6: compare suite and number without boxing. Equal values need equal hash codes.
// lab:give public readonly struct TestId(string suite, int number)
// lab:give {
// lab:give     public string Suite { get; } = suite;
// lab:give     public int Number { get; } = number;
// lab:give }
public readonly struct TestId(string suite, int number) : IEquatable<TestId>
{
    public string Suite { get; } = suite;
    public int Number { get; } = number;

    public bool Equals(TestId other) => Number == other.Number && Suite == other.Suite;
    public override bool Equals(object? other) => other is TestId id && Equals(id);
    public override int GetHashCode() => HashCode.Combine(Suite, Number);
}
// lab:end
