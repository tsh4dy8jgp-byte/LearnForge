using Labs.Checks;
using Check = Labs.Checks.Check;

public static class Suite
{
    public static async Task<IReadOnlyList<TestRun>> Of(params Type[] classes)
    {
        var results = await XunitSuite.Run(classes[0].Assembly, classes);
        var failed = results.FirstOrDefault(r => r.Outcome == TestOutcome.Failed);
        if (failed?.Message?.Contains("NotImplementedException") == true) throw new NotImplementedException();
        return results;
    }

    public static async Task<IReadOnlyList<TestRun>> Green(int count, string look, params Type[] classes)
    {
        var results = await Of(classes);
        Check.That(results.All(r => r.Outcome == TestOutcome.Passed), "every test passes in xUnit", results.FirstOrDefault(r => r.Outcome != TestOutcome.Passed) is { } bad ? $"{bad.Name}: {bad.Message}" : "", look);
        Check.Equal(count, results.Count, $"the number of tests that xUnit finds ({count} cases)", look);
        return results;
    }
}

public static class Step1
{
    public static async Task Run()
    {
        await Suite.Green(2, "UserTests", typeof(UserTests));
        Check.Equal(2, Users.Created, "the number of users that were created", "UserTests: one for each test");
        Check.Sequence([], Users.All, "the users that are left behind", "UserTests: what runs after each test?");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var tests = await Suite.Green(2, "OrderTests: Pays needs its own order", typeof(OrderTests));
        foreach (var name in new[] { "Creates", "Pays" })
            Check.That(tests.Any(t => t.Name.EndsWith("." + name, StringComparison.Ordinal)),
                $"a discovered {name} case", "the run lost a scenario", "OrderTests: compare test names as well as counts");
        Check.That(!typeof(OrderTests).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Any(), "no static field", "the tests still depend on each other", "OrderTests");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var results = await Suite.Of(typeof(PriceTests));
        Check.Equal(3, results.Count(r => r.Name.Contains("Parses")), "the cases of Parses (3 cases)", "PriceTests: Parses");
        Check.Equal(3, results.Count(r => r.Name.Contains("Needs_a_manager")), "the cases of Needs_a_manager, one for each entry in Limits", "PriceTests: Needs_a_manager");
        Check.Sequence([(99, false), (100, true), (101, true)], PriceTests.Limits.Select(row => (row.Data.Item1, row.Data.Item2)), "the entries in Limits", "PriceTests: from 100 on, a manager is needed");
        Check.That(results.All(r => r.Outcome == TestOutcome.Passed), "every case is green", results.FirstOrDefault(r => r.Outcome != TestOutcome.Passed)?.Message ?? "", "PriceTests");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        await Suite.Green(3, "CatalogTests: one server for the class", typeof(CatalogTests));
        Check.Equal(1, Server.Started, "the number of starts of the server", "CatalogTests: share the server");
        Check.Equal(1, Server.Stopped, "how often the server is stopped", "Server: DisposeAsync");
    }
}

public static class Step5
{
    public static async Task Run()
    {
        for (var round = 0; round < 3; round++) await Suite.Of(typeof(DayReportTests), typeof(MonthReportTests));
        Check.Equal(0, ReportFile.Clashes, "how often both classes used the file at the same time", "ReportTests: one collection for both");
        await Suite.Green(4, "ReportTests", typeof(DayReportTests), typeof(MonthReportTests));
    }
}

public static class Step6
{
    public static async Task Run()
    {
        await Suite.Green(3, "WordTests", typeof(WordTests));
        Product.Broken = true;
        var results = await Suite.Of(typeof(WordTests));
        Check.Equal(3, results.Count(r => r.Outcome == TestOutcome.Failed), "the number of tests that fail for a broken product: each still finds its fault", "WordTests: do not weaken an assertion too much");
    }
}

public static class Step7
{
    public static void Run()
    {
        var lost = Migration.Compare(["Shop.PayTests.Pays", "Shop.PayTests.Refunds"], ["Shop.PayTests.Pays"]);
        Check.Sequence(["Shop.PayTests.Refunds: lost"], lost, "a test that is gone", "Compare");
        Check.Sequence([], Migration.Compare(["Shop.PayTests.Pays(\"4.50\",450)", "Shop.PayTests.Pays(\"1\",100)"], ["Shop.PayTests.Pays(text: \"4.50\", cents: 450)", "Shop.PayTests.Pays(text: \"1\", cents: 100)"]), "the same cases, written in the way of each runner", "Compare: only the number of cases counts");
        Check.Sequence(["Shop.PayTests.Pays: 1 of 3 cases"], Migration.Compare(["Shop.PayTests.Pays(1)", "Shop.PayTests.Pays(2)", "Shop.PayTests.Pays(3)"], ["Shop.PayTests.Pays(x: 1)"]), "a theory with fewer cases", "Compare");
        Check.Sequence([], Migration.Compare(["Shop.Tests+Pay.Pays"], ["Shop.Tests.Pay.Pays", "Shop.New.Test"]), "a nested class, and a new test", "Compare: + and . mean the same, and new tests are fine");
        Check.Sequence(["A.One: lost", "B.Two: 1 of 2 cases", "C.Three: lost"], Migration.Compare(["C.Three", "B.Two(1)", "B.Two(2)", "A.One(\"a(b).c\")"], ["B.Two(n: 2)"]), "several problems, sorted by name", "Compare");
    }
}
