/// <summary>One line of a timing report. A struct: assigning it copies all three values.</summary>
public struct TestTiming
{
    public string Name;
    public int Milliseconds;
    public int Retries;
}

public static class Timings
{
    /// <summary>Adds one retry to the timing at this index of the list.</summary>
    public static void AddRetry(List<TestTiming> timings, int index)
    {
        // lab:begin Step 1: raise Retries of the element in the list by one.
        var timing = timings[index];
        timing.Retries++;
        timings[index] = timing;
        // lab:end
    }

    /// <summary>Raises slowest to candidate when candidate is higher.</summary>
    // lab:begin Step 2: the caller's variable must change. Adjust the parameter list too.
    // lab:give public static void Raise(int slowest, int candidate)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static void Raise(ref int slowest, int candidate)
    {
        if (candidate > slowest) slowest = candidate;
    }
    // lab:end

    /// <summary>Reads "login works;120". Returns false for anything else and never throws.</summary>
    public static bool TryParse(string? line, out TestTiming timing)
    {
        // lab:begin Step 3: fill timing and return true, or return false with an empty timing.
        timing = default;
        var parts = line?.Split(';');
        if (parts is not [{ Length: > 0 } name, var number]) return false;
        if (!int.TryParse(number, out var milliseconds) || milliseconds < 0) return false;
        timing = new TestTiming { Name = name, Milliseconds = milliseconds };
        return true;
        // lab:end
    }

    /// <summary>The slowest element itself, not a copy: the caller can write through the result.</summary>
    public static ref TestTiming Slowest(TestTiming[] timings)
    {
        // lab:begin Step 4: return a reference to the element with the most milliseconds.
        var best = 0;
        for (var i = 1; i < timings.Length; i++)
            if (timings[i].Milliseconds > timings[best].Milliseconds) best = i;
        return ref timings[best];
        // lab:end
    }

    /// <summary>Adds every int and long. An old report mixes them with text and empty cells, which count as nothing.</summary>
    public static long Sum(IEnumerable<object?> cells)
    {
        // lab:begin Step 5: each number is boxed in an object.
        long total = 0;
        foreach (var cell in cells)
            total += cell switch
            {
                int small => small,
                long large => large,
                _ => 0,
            };
        return total;
        // lab:end
    }
}
