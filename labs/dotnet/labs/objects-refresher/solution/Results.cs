using System.Text.Json;

public sealed record Result(string Name, string Outcome, int Ms);

public static class Results
{
    /// <summary>Names that occur more than once, each one time, in the order in which the repetition shows up.</summary>
    public static List<string> Duplicates(IEnumerable<string> names)
    {
        // lab:begin Step 5: which collection knows at once whether it has seen a name?
        var seen = new HashSet<string>();
        var repeated = new List<string>();
        foreach (var name in names)
            if (!seen.Add(name) && !repeated.Contains(name)) repeated.Add(name);
        return repeated;
        // lab:end
    }

    /// <summary>The slowest results with the outcome "failed". Equal times are sorted by name.</summary>
    public static List<string> SlowestFailed(IEnumerable<Result> results, int count)
    {
        // lab:begin Step 6: filter, sort, take, and keep the name.
        return results.Where(r => r.Outcome == "failed")
            .OrderByDescending(r => r.Ms).ThenBy(r => r.Name, StringComparer.Ordinal)
            .Take(count).Select(r => r.Name).ToList();
        // lab:end
    }

    /// <summary>The names of the failed results at the time of the call. Later changes to the list do not matter.</summary>
    public static IEnumerable<string> FailedNow(List<Result> results)
    {
        // lab:begin Step 7: a LINQ query runs when it is read, not when it is written.
        return results.Where(r => r.Outcome == "failed").Select(r => r.Name).ToArray();
        // lab:end
    }

    /// <summary>Reads [{ "name": "login", "outcome": "failed", "ms": 120 }]. null in the file is an empty list.</summary>
    public static List<Result> Read(string json)
    {
        // lab:begin Step 8: the property names in the file start with small letters.
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<List<Result>>(json, options) ?? [];
        // lab:end
    }
}
