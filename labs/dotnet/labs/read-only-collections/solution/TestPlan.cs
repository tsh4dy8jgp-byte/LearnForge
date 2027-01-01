using System.Collections;
using System.Collections.Immutable;

/// <summary>
/// A list of test names that several workers share while somebody prepares the next version.
/// - It implements IReadOnlyList&lt;string&gt;. TestPlan.Empty has no tests.
/// - Add(test) and Remove(test) return a new plan. The old plan never changes.
/// - A plan holds each name once. Adding a name that is there, or removing one that is not, returns the same object.
/// - Changes(next) returns the added and the removed names, each in the order of the plan they come from.
/// - Create(tests) makes a plan from a sequence, skips repeated names, and copies the names, so later changes to the source do not matter.
/// </summary>
public sealed class TestPlan : IReadOnlyList<string>
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public int Count => throw new NotImplementedException();
    // lab:give public string this[int index] => throw new NotImplementedException();
    // lab:give public IEnumerator<string> GetEnumerator() => throw new NotImplementedException();
    // lab:give IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    private readonly ImmutableList<string> tests;

    private TestPlan(ImmutableList<string> tests) => this.tests = tests;

    public static TestPlan Empty { get; } = new([]);

    public int Count => tests.Count;
    public string this[int index] => tests[index];

    public static TestPlan Create(IEnumerable<string> tests) => new(tests.Distinct().ToImmutableList());

    public TestPlan Add(string test) => tests.Contains(test) ? this : new(tests.Add(test));

    public TestPlan Remove(string test) => tests.Contains(test) ? new(tests.Remove(test)) : this;

    public (IReadOnlyList<string> Added, IReadOnlyList<string> Removed) Changes(TestPlan next) =>
        (next.tests.Except(tests).ToArray(), tests.Except(next.tests).ToArray());

    public IEnumerator<string> GetEnumerator() => tests.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    // lab:end
}
