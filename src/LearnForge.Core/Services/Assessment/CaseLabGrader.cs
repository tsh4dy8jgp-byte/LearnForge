using System.Numerics;

namespace LearnForge.Core;

public static class CaseLabGrader
{
    public const int MaxFaults = 8;

    internal static bool Catches(CaseLab lab, PlantedFault fault, TestCase test) =>
        lab.Rows.Any(r => r.Input == test.Input && r.Outcome == test.Expected)
        && fault.Outcomes.TryGetValue(test.Input, out var broken) && broken != test.Expected;

    // A case with a wrong expected outcome catches nothing and counts against the score, so guessing every pair cannot win.
    public static (int Right, int Count, GradeDetail[] Details) Judge(CaseLab lab, TestCase[] cases)
    {
        var rows = lab.Rows.ToDictionary(r => r.Input, r => r.Outcome);
        var wrong = cases.Where(c => rows[c.Input] != c.Expected).ToArray();
        var caught = lab.Faults.Select(f => (Fault: f, By: cases.FirstOrDefault(c => Catches(lab, f, c)))).ToArray();
        return (caught.Count(c => c.By is not null), lab.Faults.Length + wrong.Length,
        [
            .. wrong.Select(c => new GradeDetail($"{c.Input} → {c.Expected}", false, $"The rule gives {rows[c.Input]} here, so this case would reject correct code.")),
            .. caught.Select(c => new GradeDetail(c.Fault.Title, c.By is not null,
                c.By is { } by ? $"Caught by {by.Input} → {by.Expected}." : c.Fault.Feedback))
        ]);
    }

    // The fewest cases that catch every fault, or null when the inputs on offer cannot.
    public static TestCase[]? Solve(CaseLab lab)
    {
        var all = (1 << lab.Faults.Length) - 1;
        var best = new TestCase[]?[all + 1];
        best[0] = [];
        var tests = lab.Rows.Select(r => new TestCase(r.Input, r.Outcome))
            .Select(t => (Test: t, Mask: lab.Faults.Select((f, i) => Catches(lab, f, t) ? 1 << i : 0).Sum())).ToArray();
        // Each added case only sets bits, so visiting masks in order of bit count settles every shorter answer first.
        foreach (var mask in Enumerable.Range(0, all + 1).OrderBy(m => BitOperations.PopCount((uint)m)))
        {
            if (best[mask] is not { } chosen) continue;
            foreach (var (test, adds) in tests)
                if ((mask | adds) is var next && next != mask && (best[next] is not { } known || known.Length > chosen.Length + 1))
                    best[next] = [.. chosen, test];
        }
        return best[all];
    }
}
