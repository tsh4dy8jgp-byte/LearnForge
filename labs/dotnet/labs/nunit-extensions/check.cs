using System.Globalization;
using Labs.Checks;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using Check = Labs.Checks.Check;

[Trace]
public class TracedTests
{
    [Test, Order(1)] public void Opens() { }
    [Test, Order(2)] public void Pays() => Assert.Fail("declined");
}

public class BugTests { [Test, Bug(17)] public void Pays() { } }

public class CultureTests
{
    public static readonly List<string> Seen = [];
    [Test, Order(1), InCulture("de-DE")] public void Green() => Seen.Add(CultureInfo.CurrentCulture.Name);
    [Test, Order(2), InCulture("fr-FR")] public void Red() { Seen.Add(CultureInfo.CurrentCulture.Name); throw new IOException("broken"); }
}

public class RoleTests
{
    public static readonly List<string> Seen = [];
    [Test] public void Signs_in([Roles] string role) => Seen.Add(role);
}

public class ServiceTests
{
    public static int Ran;
    [Test, NeedsService("mail")] public void Mail1() => Ran++;
    [Test, NeedsService("mail")] public void Mail2() => Ran++;
    [Test, NeedsService("bank")] public void Bank1() => Ran++;
    [Test, NeedsService("bank")] public void Bank2() => Ran++;
    [Test, NeedsService("files")] public void Files() => Ran++;
}

public static class Suite
{
    public static ITestResult[] Of<T>() => NUnitSuite.Tests(NUnitSuite.Run(typeof(T).Assembly, [typeof(T)])).ToArray();

    public static string Message(Action assert)
    {
        using (new TestExecutionContext.IsolatedContext())
        {
            try { assert(); return ""; } catch (AssertionException error) { return error.Message; }
        }
    }
}

public static class Step1
{
    public static void Run()
    {
        Suite.Of<TracedTests>();
        if (TraceAttribute.Lines.Count == 0) throw new NotImplementedException();
        Check.Sequence(["> Opens", "< Opens Passed", "> Pays", "< Pays Failed"], TraceAttribute.Lines, "the lines around each test", "Trace.cs: BeforeTest, AfterTest and Targets");
    }
}

public static class Step2
{
    public static void Run()
    {
        bool Fits(object? value) => new CentsConstraint(450, 2).ApplyTo(value).IsSuccess;
        Check.Sequence([true, true, true, false, false], new object[] { 448, 450, 452, 447, 453 }.Select(Fits), "448, 450, 452, 447 and 453 against 450 with a tolerance of 2", "ApplyTo");
        Check.Equal(false, Fits("450"), "a text instead of an int", "ApplyTo");
        Check.Equal("450 cents, give or take 2", new CentsConstraint(450, 2).Description, "the description (give or take)", "Description");
        Check.That(Suite.Message(() => Assert.That(500, new CentsConstraint(450, 2))).Contains("But was:  500"), "a message with both values", "another message", "ApplyTo: give actual to the result");
    }
}

public static class Step3
{
    public static void Run()
    {
        Check.Equal("", Suite.Message(() => Assert.That(450, Is.Cents(450))), "the message for the same amount", "Is.Cents");
        Check.That(Suite.Message(() => Assert.That(451, Is.Cents(450))).Contains("450 cents"), "without a tolerance, 451 is not 450", "it passes", "Is.Cents: 0 is the default");
        Check.Equal("", Suite.Message(() => Assert.That(460, Is.Not.Cents(450, 2))), "Is.Not.Cents(450, 2) for 460", "Is.Not.Cents");
        Check.That(Suite.Message(() => Assert.That(451, Is.Not.Cents(450, 2))).Contains("not 450 cents"), "Is.Not.Cents(450, 2) refuses 451", "it passes, so the Not is lost", "Is.Not.Cents: append to the expression");
    }
}

public static class Step4
{
    public static void Run()
    {
        var test = Suite.Of<BugTests>().Single().Test;
        Check.Equal(17, test.Properties.Get("Bug") as int? ?? 0, "the property Bug of the test", "BugAttribute: ApplyToTest");
        Check.Sequence(["known-bug"], test.Properties[PropertyNames.Category].Cast<string>(), "the category of the test", "BugAttribute");
    }
}

public static class Step5
{
    public static void Run()
    {
        CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        var during = "";
        var context = TestExecutionContext.CurrentContext;
        string Around(Func<string> action, string culture)
        {
            var command = new InCultureAttribute(culture).Wrap(new Probe(() => during = CultureInfo.CurrentCulture.Name, action));
            try { command.Execute(context); } catch (IOException) { }
            return CultureInfo.CurrentCulture.Name;
        }
        Check.Equal("en-GB", Around(() => "", "de-DE"), "the culture after a green test", "InCulture");
        Check.Equal("de-DE", during, "the culture during the test", "InCulture");
        Check.Equal("en-GB", Around(() => throw new IOException(), "fr-FR"), "the culture after a test that fails", "InCulture: what runs in any case?");
        Suite.Of<CultureTests>();
        Check.Sequence(["de-DE", "fr-FR"], CultureTests.Seen, "the cultures in a real run", "InCulture");
    }

    private sealed class Probe(Action note, Func<string> action) : NUnit.Framework.Internal.Commands.TestCommand(new NUnit.Framework.Internal.TestSuite("probe"))
    {
        public override TestResult Execute(TestExecutionContext context) { note(); action(); return context.CurrentResult; }
    }
}

public static class Step6
{
    public static void Run()
    {
        Shop.Roles = ["guest", "admin", "auditor"];
        Suite.Of<RoleTests>();
        Check.Sequence(["admin", "auditor", "guest"], RoleTests.Seen.Order(), "the roles that are tested, with a new role", "Roles.cs: ask Shop");
    }
}

public static class Step7
{
    public static void Run()
    {
        var asked = new List<string>();
        NeedsServiceAttribute.Probe = name => { lock (asked) asked.Add(name); return name == "files" ? throw new IOException("no route") : name == "mail"; };
        NeedsServiceAttribute.Required = false;
        var results = Suite.Of<ServiceTests>().ToDictionary(r => r.Name);
        Check.Equal(2, ServiceTests.Ran, "the number of tests whose body runs", "NeedsService: skip before the test starts");
        Check.Sequence(["bank", "files", "mail"], asked.Order(), "each service is asked once in a run", "NeedsService: keep the answer");
        Check.Equal(ResultState.Ignored, results["Bank1"].ResultState, "the result without the service", "NeedsService");
        Check.Equal("bank is not available", results["Bank2"].Message, "the reason", "NeedsService");
        Check.Equal("files is not available: no route", results["Files"].Message, "the reason after a probe that throws", "NeedsService");
        NeedsServiceAttribute.Forget();
        NeedsServiceAttribute.Required = true;
        results = Suite.Of<ServiceTests>().ToDictionary(r => r.Name);
        Check.Equal(ResultState.Failure, results["Bank1"].ResultState, "the result where the service is required", "NeedsService: on the build server a missing service is an error");
        Check.Equal(TestStatus.Passed, results["Mail1"].ResultState.Status, "a test whose service is there", "NeedsService");
    }
}
