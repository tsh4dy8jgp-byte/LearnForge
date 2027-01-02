using Labs.Checks;

public static class Data { public static readonly double[] Pilot = [3, 2, 14, 4, 1, 3, 6, 2, 5, 4]; }

public static class Step1
{
    public static void Run()
    {
        var mine = Data.Pilot.ToArray();
        Check.Equal(3.5, Estimate.Typical(mine), "the median of ten pilot tests", "Estimate.Typical");
        Check.Sequence(Data.Pilot, mine, "the list of the caller, unchanged", "Estimate.Typical");
        Check.Equal(4.0, Estimate.Typical([9, 1, 4]), "the median of 9, 1 and 4", "Estimate.Typical");
    }
}

public static class Step2
{
    public static void Run()
    {
        var (low, high) = Estimate.Range(Data.Pilot, 40, 30);
        Check.Equal(170.0, low, "the lower end for 40 tests and 30 hours of fixed work", "Estimate.Range");
        Check.Equal(230.0, high, "the upper end for 40 tests and 30 hours of fixed work", "Estimate.Range");
        Check.Equal((172.0, 226.0), Estimate.Range(Data.Pilot, 36, 30 + 8 * 2), "revised scope with eight setup surcharges", "Estimate.Range: recompute both endpoints");
        Check.Equal((10.0, 10.0), Estimate.Range(Data.Pilot, 0, 10), "the range without any test", "Estimate.Range");
    }
}

public static class Step3
{
    public static void Run()
    {
        Check.Equal(20, Estimate.RunsUntilItPays(3, 10, 1), "the number of runs for 3 hours of work, 10 minutes by hand and 1 minute of care", "Estimate.RunsUntilItPays");
        Check.Equal(7, Estimate.RunsUntilItPays(1, 10, 1), "the number of runs for 1 hour of work", "Estimate.RunsUntilItPays: round up");
        foreach (var care in new[] { 10, 12 })
        {
            int? runs;
            try { runs = Estimate.RunsUntilItPays(3, 10, care); } catch (Exception error) when (error is DivideByZeroException or OverflowException) { runs = -1; }
            Check.Equal(null, runs, $"the answer for a test that never pays: 10 minutes by hand and {care} minutes of care", "Estimate.RunsUntilItPays");
        }
    }
}

public static class Shop
{
    public static readonly Candidate[] All = [new("search", "function", 3, 2, 8), new("pay", "function", 3, 5, 10), new("import", "data", 4, 3, 20), new("logo", "look", 1, 1, 1), new("foreign order", "security", 2, 5, 3), new("refund", "function", 2, 5, 9)];
}

public static class Step4
{
    public static void Run()
    {
        Check.Sequence(["pay", "foreign order", "search"], Strategy.Choose(Shop.All, 21).Select(c => c.Name), "the choice for 21 hours (import and refund do not fit and are skipped)", "Strategy.Choose");
        Check.Sequence(["pay", "import", "foreign order"], Strategy.Choose(Shop.All, 33).Select(c => c.Name), "the choice for 33 hours", "Strategy.Choose");
        Check.Sequence([], Strategy.Choose(Shop.All, 0), "the choice without any time", "Strategy.Choose");
    }
}

public static class Step5
{
    public static void Run()
    {
        Candidate[] chosen = [Shop.All[1], Shop.All[2]];
        Check.Sequence(["not tested: foreign order, risk 10", "not tested: refund, risk 10", "not tested: search, risk 6", "not tested: logo, risk 1", "no test at all: security", "no test at all: speed"],
            Strategy.LeftOut(Shop.All, chosen, ["function", "data", "security", "speed"]), "the lines for the report, with an area without a chosen test at the end", "Strategy.LeftOut");
        Check.Sequence([], Strategy.LeftOut(chosen, chosen, ["data"]), "nothing left out", "Strategy.LeftOut");
    }
}

public static class Step6
{
    public static void Run()
    {
        double[] pilot = [2, 2, 2, 2, 2];
        Check.Equal(new Outlook(26, 26, "on track"), Forecast.Renew(pilot, [], 13, 30), "the outlook before the start", "Forecast.Renew");
        Check.Equal(new Outlook(36, 56, "at risk"), Forecast.Renew(pilot, [4, 4, 4, 4], 14, 40), "the outlook after four real values: together with the pilot tests", "Forecast.Renew");
        Check.Equal(new Outlook(40, 40, "on track"), Forecast.Renew(pilot, [4, 4, 4, 4, 4], 10, 40), "the outlook after five real values: without the pilot tests", "Forecast.Renew");
        Check.Equal(new Outlook(56, 56, "too long"), Forecast.Renew(pilot, [4, 4, 4, 4, 4], 14, 50), "the outlook when even the good case is too long", "Forecast.Renew");
        Check.Equal(new Outlook(20, 20, "on track"), Forecast.Renew(pilot, [4, 4, 4, 4, 4], 5, 20), "the outlook when everything is done", "Forecast.Renew");
    }
}
