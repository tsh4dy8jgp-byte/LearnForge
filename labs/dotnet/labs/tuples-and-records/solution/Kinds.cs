// lab:begin Step 7: write RunClass, RunRecord and RunValue, each with a constructor (string name, double seconds) and the properties Name and Seconds.
public sealed class RunClass(string name, double seconds)
{
    public string Name { get; } = name;
    public double Seconds { get; } = seconds;
}

public sealed record RunRecord(string Name, double Seconds);

public readonly record struct RunValue(string Name, double Seconds);
// lab:end
