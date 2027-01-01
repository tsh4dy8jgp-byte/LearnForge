using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        Check.Sequence([Outcome.Passed, Outcome.Failed, Outcome.Skipped], [Basics.FromCode("P"), Basics.FromCode("F"), Basics.FromCode("S")], "FromCode for P, F and S", "FromCode: the arms of the switch");
        var error = Check.Throws<ArgumentException>(() => Basics.FromCode("X"), "FromCode(\"X\")", "FromCode: the code that matches nothing");
        Check.Equal("code", error.ParamName, "ParamName of the exception", "FromCode: ArgumentException takes the message first and the parameter name second");
    }
}

public static class Step2
{
    public static void Run()
    {
        Check.Equal(66.7, Basics.PassRate(2, 3), "PassRate(2, 3)", "PassRate: does the division still know the part after the decimal point?");
        Check.Equal(100.0, Basics.PassRate(5, 5), "PassRate(5, 5)", "PassRate");
        Check.Equal(0.0, Basics.PassRate(0, 0), "PassRate(0, 0)", "PassRate: a run without tests");
    }
}

public static class Step3
{
    public static void Run()
    {
        Check.Equal("login [chrome, headless]", Basics.Label("login"), "Label(\"login\")", "Label: the default values");
        Check.Equal("login [chrome, headed]", Basics.Label("login", headless: false), "Label(\"login\", headless: false)", "Label: the text for a visible browser");
        Check.Equal("login [firefox, headless]", Basics.Label("login", "firefox"), "Label(\"login\", \"firefox\")", "Label: the browser");
    }
}

public static class Step4
{
    public static void Run()
    {
        Check.Equal("ANA", Basics.Owner(new("t", new("Ana"))), "Owner of a test with an owner", "Owner");
        foreach (var (name, info) in new (string, TestInfo?)[] { ("null", null), ("a test without an owner", new("t", null)), ("an owner without a name", new("t", new(null))) })
            Check.Equal("UNASSIGNED", Basics.Owner(info), $"Owner({name})", "Owner: every dot after something that can be null");
    }
}

public static class Step5
{
    public static void Run()
    {
        var log = new List<string>();
        Check.Equal(true, Basics.RunStep(() => log.Add("work"), log), "RunStep for a step that passes", "RunStep: the return value");
        Check.Sequence(["start", "work", "end"], log, "the log of a step that passes", "RunStep: the order");
        log.Clear();
        Check.Equal(false, Basics.RunStep(() => throw new TimeoutException("no answer"), log), "RunStep for a step that throws", "RunStep: the catch block");
        Check.Sequence(["start", "failed: no answer", "end"], log, "the log of a step that throws", "RunStep: what belongs in finally?");
    }
}

public static class Step6
{
    public static void Run()
    {
        string? missing = null;
        Check.Equal("Checkout with a voucher", "Checkout with a voucher".Shorten(23), "a text of exactly 23 characters, shortened to 23", "Shorten: the boundary");
        Check.Equal("Checkou…", "Checkout with a voucher".Shorten(8), "the same text shortened to 8", "Shorten: the … counts as one of the characters");
        Check.Equal("", missing.Shorten(5), "null shortened to 5", "Shorten: an extension method can be called on null");
    }
}

public static class Step7
{
    public static void Run()
    {
        Check.Equal("nothing", Basics.Describe(null), "Describe(null)", "Describe: null has no type to ask for");
        Check.Equal("number 5", Basics.Describe(5), "Describe(5)", "Describe");
        Check.Equal("empty text", Basics.Describe(""), "Describe(\"\")", "Describe: the order of the arms, special cases first");
        Check.Equal("text abc", Basics.Describe("abc"), "Describe(\"abc\")", "Describe");
        Check.Equal("TimeSpan", Basics.Describe(TimeSpan.Zero), "Describe(TimeSpan.Zero)", "Describe: any other type");
    }
}

public static class Step8
{
    public static void Run()
    {
        Check.Sequence([1, 2, 3], Basics.Attempts(3).Select(f => f()), "the numbers that the three functions return", "Attempts: how many variables do the functions share?");
        Check.Equal(0, Basics.Attempts(0).Count, "the number of functions for 0 attempts", "Attempts");
    }
}
