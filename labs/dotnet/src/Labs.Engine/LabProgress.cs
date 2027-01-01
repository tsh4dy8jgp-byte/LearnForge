namespace Labs.Engine;

public sealed record LabProgress(
    int[] Passed,
    bool Done,
    Dictionary<int, int> Hints,
    Dictionary<int, string>? Reasons = null)
{
    public static LabProgress None => new([], false, []);
}
