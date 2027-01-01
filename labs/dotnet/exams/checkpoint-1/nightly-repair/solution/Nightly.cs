using System.Reflection;

// This program compiles, and it is wrong in five places. Repair it. Do not change names or signatures.

[AttributeUsage(AttributeTargets.Method)]
public sealed class TeamAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

public struct Counter
{
    public int Value { get; private set; }
    public void Add() => Value++;
}

public sealed class Runner
{
    public event Action<string>? Finished;
    public void Finish(string test) => Finished?.Invoke(test);
}

public static class Nightly
{
    /// <summary>Reads test names, one per line. The stream is closed afterwards, also when an empty line makes the file invalid.</summary>
    public static List<string> ReadNames(Func<Stream> open)
    {
        // lab:begin Task 3, step 1: after a bad file, the next job cannot open it.
        // lab:give var reader = new StreamReader(open());
        // lab:give var names = new List<string>();
        // lab:give while (reader.ReadLine() is { } line)
        // lab:give {
        // lab:give     if (line == "") throw new FormatException("Empty line.");
        // lab:give     names.Add(line);
        // lab:give }
        // lab:give reader.Close();
        // lab:give return names;
        using var reader = new StreamReader(open());
        var names = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            if (line == "") throw new FormatException("Empty line.");
            names.Add(line);
        }
        return names;
        // lab:end
    }

    /// <summary>How often each name occurs.</summary>
    public static Dictionary<string, int> Count(IEnumerable<string> names)
    {
        // lab:begin Task 3, step 2: every number is 0.
        // lab:give var counters = new Dictionary<string, Counter>();
        // lab:give foreach (var name in names)
        // lab:give {
        // lab:give     counters.TryAdd(name, new Counter());
        // lab:give     counters[name].Add();
        // lab:give }
        // lab:give return counters.ToDictionary(c => c.Key, c => c.Value.Value);
        var counters = new Dictionary<string, Counter>();
        foreach (var name in names)
        {
            counters.TryGetValue(name, out var counter);
            counter.Add();
            counters[name] = counter;
        }
        return counters.ToDictionary(c => c.Key, c => c.Value.Value);
        // lab:end
    }

    /// <summary>Sends every report. All are tried. When some fail, the caller gets one AggregateException with all failures.</summary>
    public static async Task SendAll(IEnumerable<string> reports, Func<string, Task> send)
    {
        // lab:begin Task 3, step 3: only one of three failures is reported.
        // lab:give await Task.WhenAll(reports.Select(send));
        var failures = new List<Exception>();
        foreach (var report in reports)
            try { await send(report); }
            catch (Exception error) { failures.Add(error); }
        if (failures.Count > 0) throw new AggregateException(failures);
        // lab:end
    }

    /// <summary>Calls log for every test that finishes while the work runs, and for none after it.</summary>
    public static void Listen(Runner runner, Action<string> log, Action work)
    {
        // lab:begin Task 3, step 4: after three nights, every line appears three times.
        // lab:give runner.Finished += test => log(test);
        // lab:give work();
        // lab:give runner.Finished -= test => log(test);
        runner.Finished += log;
        try { work(); }
        finally { runner.Finished -= log; }
        // lab:end
    }

    /// <summary>The names of the public methods of a team, in alphabetical order. Methods without a team belong to nobody.</summary>
    public static string[] TestsOf(string team, Type type)
    {
        // lab:begin Task 3, step 5: a NullReferenceException as soon as one method has no team.
        // lab:give return type.GetMethods().Where(m => m.GetCustomAttribute<TeamAttribute>()!.Name == team).Select(m => m.Name).Order().ToArray();
        return type.GetMethods().Where(m => m.GetCustomAttribute<TeamAttribute>()?.Name == team).Select(m => m.Name).Order(StringComparer.Ordinal).ToArray();
        // lab:end
    }
}
