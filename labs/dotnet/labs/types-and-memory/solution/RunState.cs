/// <summary>The state of a test run. It is a struct, but one of its fields is a reference.</summary>
public struct RunState
{
    public int Passed;
    public List<string> Failed;

    /// <summary>A snapshot that later changes to this state cannot reach.</summary>
    public readonly RunState Snapshot()
    {
        // lab:begin Step 7: make both fields independent of the original.
        return new RunState { Passed = Passed, Failed = [.. Failed] };
        // lab:end
    }
}
