using Labs.Checks;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

public static class Step1
{
    public static void Run()
    {
        var tests = NUnitSuite.Tests(NUnitSuite.Run(typeof(Prices).Assembly, [typeof(Prices)]));
        if (tests.Count == 0 || tests.All(t => t.ResultState.Status != TestStatus.Passed && t.Message?.Contains("NotImplemented") == true)) throw new NotImplementedException();
        Labs.Checks.Check.Equal(3, tests.Count(t => t.ResultState.Status == TestStatus.Passed), "the number of green tests (three green tests)", "Prices: Cases");
        Labs.Checks.Check.Sequence(["price 0.99", "price 12", "price 4.50"], tests.Select(t => t.Name).Order(StringComparer.Ordinal), "the name of each test", "Prices: SetName");
    }
}

public static class Step2
{
    public static void Run()
    {
        Pairs.Seen.Clear();
        NUnitSuite.Run(typeof(Pairs).Assembly, [typeof(Pairs)]);
        var seen = Pairs.Seen;
        Labs.Checks.Check.That(seen.Count is > 0 and < 36, "fewer than 36 tests", $"{seen.Count} tests", "Pairs: an attribute on the method");
        var missing = (from b in new[] { "chrome", "edge", "firefox", "safari" } from l in new[] { "en", "de", "kk" } where !seen.Any(s => s.Browser == b && s.Language == l) select $"{b} with {l}")
            .Concat(from b in new[] { "chrome", "edge", "firefox", "safari" } from r in new[] { "guest", "user", "admin" } where !seen.Any(s => s.Browser == b && s.Role == r) select $"{b} with {r}")
            .Concat(from l in new[] { "en", "de", "kk" } from r in new[] { "guest", "user", "admin" } where !seen.Any(s => s.Language == l && s.Role == r) select $"{l} with {r}").ToArray();
        Labs.Checks.Check.That(missing.Length == 0, "every pair of two values in at least one test", $"{missing.Length} pairs never meet, such as {missing.FirstOrDefault()}", "Pairs");
    }
}

public static class Step3
{
    public static void Run()
    {
        var tests = NUnitSuite.Tests(NUnitSuite.Run(typeof(BasketTests).Assembly, [typeof(BasketTests)]));
        var failed = tests.FirstOrDefault(t => t.ResultState.Status == TestStatus.Failed);
        Labs.Checks.Check.That(failed is null && tests.Count == 2, "both tests are green", $"{failed?.Name} failed: {failed?.Message?.Trim()}", "BasketTests: an attribute on the class");
    }
}

public static class Step4
{
    public static void Run()
    {
        EvidenceTests.Shots.Clear();
        NUnitSuite.Run(typeof(EvidenceTests).Assembly, [typeof(EvidenceTests)]);
        Labs.Checks.Check.Sequence(["screenshot of Pays"], EvidenceTests.Shots, "a screenshot only of the failed test", "EvidenceTests: AfterEach");
    }
}

public static class Step5
{
    public static void Run()
    {
        var test = NUnitSuite.Tests(NUnitSuite.Run(typeof(ReceiptTests).Assembly, [typeof(ReceiptTests)])).Single();
        var text = test.Message ?? "";
        var found = new[] { "shop", "total", "currency" }.Where(text.Contains).ToArray();
        Labs.Checks.Check.That(found.Length == 3, "a message with all three wrong fields: shop, total and currency", $"it names {Labs.Checks.Check.Show(found)}", "ReceiptTests");
    }
}

public static class Step6
{
    public static void Run()
    {
        Export.Stopped = false;
        var test = NUnitSuite.Tests(NUnitSuite.Run(typeof(LimitTests).Assembly, [typeof(LimitTests)])).Single();
        Labs.Checks.Check.Equal(TestStatus.Failed, test.ResultState.Status, "the result of a test over its limit", "LimitTests");
        Labs.Checks.Check.That(Export.Stopped, "the export is stopped", "it still runs", "LimitTests: pass the token on");
    }
}

public static class Step7
{
    private static TestCaseData[] Read(string text) => CaseTable.Read(text).ToArray();
    public static void Run()
    {
        var cases = Read("name | text | cents | until\nplain | 4.50 | 450 |\n\nbig | 1000 | 100000 |\nold bug | 1,5 | 150 | 2999-12-31");
        Labs.Checks.Check.Sequence(["plain", "big", "old bug"], cases.Select(c => c.TestName), "the names of the cases, without the empty line", "Read");
        Labs.Checks.Check.Sequence(new object?[] { "4.50", 450 }, cases[0].Arguments, "the arguments of the first case", "Read: a text and an int");
        Labs.Checks.Check.Equal(RunState.Ignored, cases[2].RunState, "a case with a date in Until", "Read: it waits for this day");
        Labs.Checks.Check.That(cases[2].Properties.Get(NUnit.Framework.Internal.PropertyNames.IgnoreUntilDate)?.ToString()?.StartsWith("2999-12-31") == true, "the date of the column Until is used", $"{cases[2].Properties.Get(NUnit.Framework.Internal.PropertyNames.IgnoreUntilDate)}", "Read: Until");
        Labs.Checks.Check.Equal(RunState.Runnable, cases[0].RunState, "a case without a date", "Read");
        Labs.Checks.Check.Equal(RunState.Runnable, Read("name | text | cents | until\nold | 1 | 100 | 2020-01-01")[0].RunState, "a case whose day has passed", "Read: it runs again");
        var gap = Labs.Checks.Check.Throws<FormatException>(() => Read("name | text | cents | until\nplain | 4.50"), "a line with a missing cell", "Read");
        Labs.Checks.Check.That(gap.Message.Contains("Line 2"), "a message with the number of the line: Line 2", gap.Message, "Read");
        Labs.Checks.Check.That(Labs.Checks.Check.Throws<FormatException>(() => Read("name | text | cents | until\n\nplain | 4.50 | much |"), "cents that are no number", "Read").Message.Contains("Line 3"), "the number of the line in the file, empty lines included", "another number", "Read");
        var twice = Labs.Checks.Check.Throws<FormatException>(() => CaseTable.Read("name | text | cents | until\na | 1 | 100 |\na | 2 | 200 |"), "a repeated name, as soon as Read is called", "Read: two tests with one name cannot be told apart");
        Labs.Checks.Check.That(twice.Message.Contains("\"a\""), "a message with the repeated name: \"a\"", twice.Message, "Read");
    }
}
