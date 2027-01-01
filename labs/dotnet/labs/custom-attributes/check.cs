using System.Reflection;
using Labs.Checks;

public static class M { public static MethodInfo Of<T>(string name) => typeof(T).GetMethod(name)!; }

public static class Step1
{
    public static void Run()
    {
        var usage = typeof(OwnerAttribute).GetCustomAttribute<AttributeUsageAttribute>();
        Check.Equal(AttributeTargets.Class | AttributeTargets.Method, usage?.ValidOn ?? AttributeTargets.All, "where [Owner] may stand", "OwnerAttribute: AttributeUsage");
        Check.Equal(false, usage!.AllowMultiple, "whether a test can have two owners", "OwnerAttribute: AttributeUsage");
    }
}

public static class Step2
{
    [Bug(17)] [Bug(23, Fixed = true)] public static void Example() { }
    public static void Run()
    {
        var bugs = typeof(Step2).GetMethod("Example")!.GetCustomAttributes<BugAttribute>().OrderBy(b => b.Id).ToArray();
        Check.Sequence([(17, false), (23, true)], bugs.Select(b => (b.Id, b.Fixed)), "two bugs on one test", "BugAttribute");
    }
}

[Owner("shop")]
public class Basket { public void Inherits() { } [Owner("payment")] public virtual void Own() { } }
public class DerivedBasket : Basket { public override void Own() { } public void Extra() { } }
public class Lonely { public void Nobody() { } [Owner("x")] public void Somebody() { } public int Value { get; set; } }

public static class Step3
{
    public static void Run()
    {
        Check.Equal("payment", Metadata.Team(M.Of<Basket>("Own")), "the team when method and class name one", "Team: the method wins");
        Check.Equal("shop", Metadata.Team(M.Of<Basket>("Inherits")), "the team when only the class names one", "Team: then the class");
        Check.Equal(null, Metadata.Team(M.Of<Lonely>("Nobody")), "the team when nobody is named", "Team");
        Check.Equal("payment", Metadata.Team(M.Of<DerivedBasket>("Own")), "the team of an override whose base method names one", "Team: attributes are inherited unless you forbid it");
    }
}

[AttributeUsage(AttributeTargets.All)] public sealed class NoiseAttribute : Attribute;

public static class Step4
{
    public static void Run()
    {
        var assembly = typeof(BugAttribute);
        Check.Sequence([5, 9, 12], Metadata.OpenBugs(M.Of<Buggy>("Test")), "the open bugs of a test with three bugs in a class with two", "OpenBugs: method and class, not fixed, sorted, without repetition");
        Check.Sequence([5, 9], Metadata.OpenBugs(M.Of<Buggy>("Clean")), "the open bugs of a test without its own", "OpenBugs: the class counts as well");
    }
    [Bug(9)] [Bug(5)]
    public class Buggy { [Bug(12)] [Bug(3, Fixed = true)] [Bug(9)] public void Test() { } public void Clean() { } }
}

public static class Step5
{
    [NeedsServer("http://qa.test")] public static void Example() { }
    public static void Run()
    {
        var test = typeof(Step5).GetMethod("Example")!;
        Check.Equal("http://qa.test", Metadata.ServerAddress(test), "the address in the attribute", "ServerAddress");
        Check.Equal(0, NeedsServerAttribute.Created, "how often the attribute was created", "ServerAddress: GetCustomAttribute runs the constructor");
        Check.Equal(null, Metadata.ServerAddress(M.Of<Lonely>("Nobody")), "the address of a test without the attribute", "ServerAddress");
    }
}

public static class Step6
{
    public static void Run()
    {
        Check.Sequence(["Nobody"], Metadata.WithoutOwner(typeof(Lonely)), "the methods of Lonely without an owner", "WithoutOwner: leave out properties and the methods of object");
        Check.Sequence([], Metadata.WithoutOwner(typeof(Basket)), "the methods of Basket without an owner", "WithoutOwner: an owner on the class covers all methods");
    }
}

public static class Step7
{
    private sealed class WeekdayOnlyAttribute : Attribute, IRunCondition { public string? SkipReason(TestEnvironment e) => e.Today.DayOfWeek is DayOfWeek.Sunday ? "not on Sundays" : null; }
    public class Tests
    {
        public void Free() { }
        [OnlyOn(Os = "linux")] public void Linux() { }
        [OnlyOn(Os = "linux", Browser = "firefox")] public void Both() { }
        [OnlyOn(Os = "linux")] [OnlyOn(Os = "windows", Browser = "edge")] public void Either() { }
        [Quarantine("2027-03-01", "flaky, see bug 17")] public void Flaky() { }
        [Quarantine("1.3.2027", "typo")] public void Typo() { }
        [WeekdayOnly] public void Foreign() { }
        [OnlyOn(Browser = "chrome")] [WeekdayOnly] public void Mixed() { }
    }
    [Quarantine("2027-03-01", "server moves")] public class Moving { [OnlyOn(Os = "macos")] public void Mac() { } public void Any() { } }

    public static void Run()
    {
        var monday = new TestEnvironment("linux", "chrome", new(2027, 2, 1));
        string? Ask<T>(string test, TestEnvironment environment) => Selection.SkipReason(typeof(T).GetMethod(test)!, environment);
        Check.Equal(null, Ask<Tests>("Free", monday), "a test without conditions", "SkipReason");
        Check.Equal(null, Ask<Tests>("Linux", monday with { Os = "Linux" }), "a Linux test on Linux", "OnlyOn: ignore upper and lower case");
        Check.Equal("only on linux", Ask<Tests>("Linux", monday with { Os = "windows" }), "a Linux test on Windows", "OnlyOn");
        Check.Equal("only with firefox", Ask<Tests>("Both", monday), "a test for Linux and Firefox with Chrome", "OnlyOn: the browser");
        Check.Equal(null, Ask<Tests>("Either", monday with { Os = "windows", Browser = "edge" }), "a test with two [OnlyOn], of which the second fits", "SkipReason: one of several [OnlyOn] is enough");
        Check.Equal("only on linux", Ask<Tests>("Either", monday with { Os = "windows" }), "a test with two [OnlyOn], of which none fits", "SkipReason: the reason of the first");
        Check.Equal("quarantine until 2027-03-01: flaky, see bug 17", Ask<Tests>("Flaky", monday with { Today = new(2027, 2, 28) }), "a test on the last day of its quarantine", "Quarantine");
        Check.Equal(null, Ask<Tests>("Flaky", monday with { Today = new(2027, 3, 1) }), "the same test on the day itself", "Quarantine: runs from this day on");
        Check.Throws<FormatException>(() => Ask<Tests>("Typo", monday), "a date in another form", "Quarantine: ParseExact");
        Check.Equal("not on Sundays", Ask<Tests>("Foreign", monday with { Today = new(2027, 2, 7) }), "a condition that your code has never seen", "SkipReason: look for IRunCondition, not for your own types");
        Check.Equal("not on Sundays", Ask<Tests>("Mixed", monday with { Today = new(2027, 2, 7) }), "two different conditions, of which one refuses", "SkipReason: different conditions must all agree");
        Check.Equal("only on macos", Ask<Moving>("Mac", monday), "a condition on the method and one on the class", "SkipReason: the method first");
        Check.Equal("quarantine until 2027-03-01: server moves", Ask<Moving>("Any", monday), "a condition on the class only", "SkipReason: then the class");
    }
}
