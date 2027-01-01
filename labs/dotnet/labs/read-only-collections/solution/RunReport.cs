/// <summary>Collects results during a run. Everybody may read them, but only Add changes them.</summary>
public sealed class RunReport
{
    private readonly List<string> results = [];

    public void Add(string result) => results.Add(result);

    /// <summary>A live view: it shows later results, and nobody can cast it back to a list that can be changed.</summary>
    // lab:begin Step 1: returning the list as IReadOnlyList is only a promise. A cast breaks it.
    // lab:give public IReadOnlyList<string> Results => results;
    public IReadOnlyList<string> Results => results.AsReadOnly();
    // lab:end

    /// <summary>The results at this moment. Later results do not appear.</summary>
    public IReadOnlyList<string> Snapshot()
    {
        // lab:begin Step 2: a view follows the list, a copy does not.
        return results.ToArray().AsReadOnly();
        // lab:end
    }
}
