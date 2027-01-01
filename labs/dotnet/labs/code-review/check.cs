using Labs.Checks;
using Check = Labs.Checks.Check;

public static class Review
{
    /// <summary>The planted faults, with the lines that count as right.</summary>
    private static readonly (string File, int From, int To, Kind Kind)[] Faults =
    [
        ("UploadHelper.txt", 9, 9, Kind.AsyncVoid),
        ("Browser.txt", 5, 5, Kind.SharedDriver),
        ("CheckoutTests.txt", 17, 20, Kind.SwallowedException),
        ("CheckoutTests.txt", 11, 11, Kind.AbsoluteXPath),
        ("CheckoutTests.txt", 23, 23, Kind.PoorAssertion),
    ];

    public static void Of(string file)
    {
        var mine = Findings.All.Where(f => f.File == file).ToArray();
        if (mine.Length == 0 && Findings.All.Length == 0) throw new NotImplementedException();
        foreach (var finding in mine)
            Check.That(Faults.Any(f => f.File == file && f.Kind == finding.Kind && finding.Line >= f.From && finding.Line <= f.To), $"only real faults in {file}",
                $"line {finding.Line} has no fault of the kind {finding.Kind}", "Findings.cs");
        var left = Faults.Count(f => f.File == file && !mine.Any(m => m.Kind == f.Kind));
        Check.That(left == 0, $"all faults in {file}", $"{left} not found", $"pull-request/{file}");
    }
}

public static class Step1 { public static void Run() => Review.Of("UploadHelper.txt"); }
public static class Step2 { public static void Run() => Review.Of("Browser.txt"); }
public static class Step3 { public static void Run() => Review.Of("CheckoutTests.txt"); }

public static class Step4
{
    public static void Run()
    {
        var ranked = Findings.Ranked;
        if (ranked.Length == 0) throw new NotImplementedException();
        Check.Equal(5, ranked.Distinct().Count(), "the number of different kinds in Ranked", "Findings.Ranked");
        Check.Sequence([Kind.AsyncVoid, Kind.SwallowedException], ranked.Take(2).Order(), "the two kinds that hide failures first, in any order", "Findings.Ranked: when is the suite green although the product is broken?");
        Check.Equal(Kind.PoorAssertion, ranked[^1], "the last kind", "Findings.Ranked: which one only costs reading time?");
    }
}

public static class Step5
{
    public static async Task Run()
    {
        await Repaired.Upload(_ => Task.CompletedTask, "a.png");
        await Check.ThrowsAsync<IOException>(() => Repaired.Upload(async _ => { await Task.Delay(10); throw new IOException("refused"); }, "a.png"), "an upload that fails", "Repaired.Upload");
        var paid = 0;
        Repaired.Pay(() => throw new ElementMissingException(), () => paid++);
        Check.Equal(1, paid, "the number of payments when the voucher field is missing", "Repaired.Pay");
        Check.Throws<InvalidOperationException>(() => Repaired.Pay(() => { }, () => throw new InvalidOperationException("declined")), "a payment that fails", "Repaired.Pay: catch less, and around less");
        Check.Throws<TimeoutException>(() => Repaired.Pay(() => throw new TimeoutException(), () => { }), "a voucher field that hangs (a payment that fails for another reason)", "Repaired.Pay");
    }
}

public static class Step6
{
    public static void Run()
    {
        var breaks = Breaks.Survivors;
        if (breaks.Length == 0) throw new NotImplementedException();
        Check.Equal(2, breaks.Distinct().Count(), "the number of different changes", "Breaks.cs");
        var source = File.ReadAllText(Path.Combine(Check.Work, "Discount.cs"));
        foreach (var (find, replace) in breaks)
        {
            Check.Equal(2, source.Split(find).Length, $"how often \"{find}\" divides Discount.cs: it must occur once, which gives", "Breaks.cs");
            var broken = Rule.Of(source.Replace(find, replace)) ?? throw new CheckFailedException("a change that this check can read: another number, another comparison or another result", $"\"{replace}\"", "Breaks.cs");
            Check.That(Rule.Cases.Any(c => broken(c.Total, c.Member) != Discount.Percent(c.Total, c.Member)), "a change that makes a result wrong", $"\"{replace}\" changes nothing", "Breaks.cs");
            Check.That(broken(5_000, false) == 0 && broken(15_000, true) == 5 && broken(50_000, true) == 10, "a change that leaves the AI tests green", $"\"{replace}\" is found by them", "Breaks.cs: which values do they not use?");
        }
    }
}

/// <summary>Reads the one line of the rule, so that a change can be tried without a compiler.</summary>
public static class Rule
{
    public static IEnumerable<(int Total, bool Member)> Cases => from t in new[] { -1, 0, 1, 4_999, 5_000, 9_999, 10_000, 10_001, 15_000, 19_999, 20_000, 20_001, 50_000, 90_000 } from m in new[] { true, false } select (t, m);

    public static Func<int, bool, int>? Of(string source)
    {
        var m = System.Text.RegularExpressions.Regex.Match(source, @"=>\s*(!?)(member|true|false)\s*\?\s*(\d+)\s*:\s*total\s*(>=|>|<|<=|==)\s*([\d_]+(?:\s*[-+]\s*[\d_]+)?)\s*\?\s*(\d+)\s*:\s*total\s*(>=|>|<|<=|==)\s*([\d_]+(?:\s*[-+]\s*[\d_]+)?)\s*\?\s*(\d+)\s*:\s*(\d+)\s*;");
        if (!m.Success) return null;
        static int Number(string text)
        {
            var parts = System.Text.RegularExpressions.Regex.Matches(text.Replace("_", "").Replace(" ", ""), @"[-+]?\d+");
            return parts.Sum(p => int.Parse(p.Value));
        }
        static bool Compare(int a, string op, int b) => op switch { ">=" => a >= b, ">" => a > b, "<" => a < b, "<=" => a <= b, _ => a == b };
        return (total, member) =>
        {
            var first = m.Groups[2].Value switch { "true" => true, "false" => false, _ => member };
            if (m.Groups[1].Value == "!") first = !first;
            return first ? int.Parse(m.Groups[3].Value) : Compare(total, m.Groups[4].Value, Number(m.Groups[5].Value)) ? int.Parse(m.Groups[6].Value)
                : Compare(total, m.Groups[7].Value, Number(m.Groups[8].Value)) ? int.Parse(m.Groups[9].Value) : int.Parse(m.Groups[10].Value);
        };
    }
}

public static class Step8
{
    public static void Run()
    {
        Func<int, int> good = n => n >= 10 ? 1 : 0;
        Dictionary<string, Func<int, int>> broken = new() { ["> 10"] = n => n > 10 ? 1 : 0, ["always 0"] = _ => 0, ["negative"] = n => n < 0 ? 9 : good(n) };
        void Equal(int a, int b) { if (a != b) throw new InvalidOperationException($"{a} is not {b}"); }
        var tests = new Dictionary<string, Action<Func<int, int>>> { ["at the limit"] = f => Equal(1, f(10)), ["far above"] = f => Equal(1, f(99)), ["far below"] = f => Equal(0, f(1)), ["no check"] = f => f(5) };
        var report = Mutants.Run(good, broken, tests);
        Check.Sequence(["negative"], report.Survivors, "the broken versions that no test finds", "Mutants.Run");
        Check.Sequence(["far below", "no check"], report.Idle, "the tests that find nothing (each one kills nothing)", "Mutants.Run");
        tests["wrong"] = f => Equal(7, f(1));
        var error = Check.Throws<InvalidOperationException>(() => Mutants.Run(good, broken, tests), "a test that is red for the correct product", "Mutants.Run: try the tests on the correct product first");
        Check.That(error.Message.Contains("wrong"), "the name of this test in the message", error.Message, "Mutants.Run");
        Check.Sequence([], Mutants.Run(good, new Dictionary<string, Func<int, int>>(), new Dictionary<string, Action<Func<int, int>>>()).Survivors, "no versions and no tests", "Mutants.Run");
    }
}
