using System.Globalization;
using Labs.Checks;

public static class Data
{
    public static TestResult R(string suite, string name, string outcome, double ms = 1) => new(suite, name, Enum.Parse<Outcome>(outcome), ms);
    public static void German(Action action)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try { action(); } finally { CultureInfo.CurrentCulture = before; }
    }
}

public static class Step1
{
    public static void Run()
    {
        Data.German(() => Check.Equal(new TestResult("checkout", "pays by card", Outcome.Failed, 1250.5), RunSummary.Parse("checkout;pays by card;failed;1250.5"), "the result, on a German computer", "Parse"));
        foreach (var line in new[] { "checkout;pays;failed", "checkout;pays;broken;12", "checkout;pays;failed;fast", "checkout;pays;7;12" })
        {
            var error = Check.Throws<FormatException>(() => RunSummary.Parse(line), $"the line \"{line}\"", "Parse");
            Check.That(error.Message.Contains(line), "a message that contains the line", error.Message, "Parse");
            if (line.EndsWith("fast")) Check.That(error.InnerException is FormatException, "the first exception is kept as the reason", "there is no InnerException", "Parse");
        }
    }
}

public static class Step2
{
    public static void Run() => Check.Sequence([("cart", "b", 9.0), ("login", "x", 3.0)],
        RunSummary.Slowest([Data.R("login", "x", "Passed", 3), Data.R("cart", "a", "Failed", 5), Data.R("cart", "b", "Passed", 9), Data.R("login", "y", "Skipped", 99), Data.R("pay", "z", "Skipped", 1)]), "the slowest test of each suite", "Slowest");
}

public static class Step3
{
    public static void Run() => Check.Sequence(["cart/pays", "login/pays"],
        RunSummary.Flaky([
            [Data.R("login", "pays", "Passed"), Data.R("cart", "pays", "Failed"), Data.R("cart", "adds", "Failed"), Data.R("cart", "opens", "Passed")],
            [Data.R("login", "pays", "Failed"), Data.R("cart", "pays", "Passed"), Data.R("cart", "adds", "Failed"), Data.R("cart", "opens", "Skipped")]]), "the tests with both results", "Flaky");
}

public static class Step4
{
    public static void Run() => Data.German(() =>
    {
        Check.Equal("3 tests, 1 failed, 2.5 s", RunSummary.Line([Data.R("a", "b", "Passed", 1200), Data.R("a", "c", "Failed", 1270), Data.R("a", "d", "Skipped", 0)]), "the line on a German computer", "Line");
        Check.Equal("0 tests, 0 failed, 0 s", RunSummary.Line([]), "the line of an empty run", "Line");
    });
}
