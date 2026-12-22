namespace LearnForge.Core;

// Deterministic and greedy: it stays on a line while it can and changes to the line with the longest run of ready stops.
// It does not promise the fewest changes.
public static class RoutePlanner
{
    // The destination and every direct or indirect prerequisite that is not met yet. A met stop hides what is behind it.
    public static HashSet<string> Needed(Pack pack, string destination, Func<string, bool> met)
    {
        var byId = pack.Objectives.ToDictionary(o => o.Id);
        var needed = new HashSet<string>();
        void Visit(string id)
        {
            if (met(id) || !needed.Add(id)) return;
            foreach (var prerequisite in byId[id].Prerequisites) Visit(prerequisite);
        }
        Visit(destination);
        return needed;
    }

    public static CourseRoute Plan(Pack pack, string destination, IReadOnlySet<string> met)
    {
        var network = pack.Network ?? throw new InvalidOperationException("This pack has no network.");
        var byId = pack.Objectives.ToDictionary(o => o.Id);
        var remaining = Needed(pack, destination, met.Contains);
        var lines = network.Lines.Where(l => !l.Planned).ToArray();
        var taken = new HashSet<string>();
        bool Ready(string id, HashSet<string> also) =>
            byId[id].Prerequisites.All(p => !remaining.Contains(p) || also.Contains(p));
        // Stops this line can offer one after another from here, without changing.
        string[] Run(NetworkLine line)
        {
            var reached = new HashSet<string>(taken);
            var run = new List<string>();
            foreach (var id in line.ObjectiveIds)
            {
                if (!remaining.Contains(id) || taken.Contains(id)) continue;
                if (!Ready(id, reached)) break;
                reached.Add(id);
                run.Add(id);
            }
            return run.ToArray();
        }
        var legs = new List<RouteLeg>();
        while (taken.Count < remaining.Count)
        {
            // MaxBy keeps the first of equals, so ties follow pack order.
            var next = lines.Select(line => (Line: line, Stops: Run(line))).MaxBy(x => x.Stops.Length);
            if (next.Stops is not { Length: > 0 }) throw new InvalidOperationException("The network does not reach this stop.");
            legs.Add(new(next.Line.Id, next.Stops));
            taken.UnionWith(next.Stops);
        }
        return new(destination, legs.ToArray(), remaining.Count, Math.Max(0, legs.Count - 1), Minutes(pack, remaining));
    }

    // Lesson estimates plus the interchange's cross-check. One missing estimate makes the total unknown.
    private static int? Minutes(Pack pack, HashSet<string> stops)
    {
        var lessons = pack.Lessons.Where(l => l.ObjectiveIds.Any(stops.Contains)).ToArray();
        var checks = pack.Questions.Where(q => q.CrossCheck is not null && q.ObjectiveIds.Any(stops.Contains)).ToArray();
        if (lessons.Any(l => l.Minutes is null) || checks.Any(q => q.CrossCheck!.Minutes is null)
            || stops.Any(id => !lessons.Any(l => l.ObjectiveIds.Contains(id)))) return null;
        return lessons.Sum(l => l.Minutes!.Value) + checks.Sum(q => q.CrossCheck!.Minutes!.Value);
    }
}
