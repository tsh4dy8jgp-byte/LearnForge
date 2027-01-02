using NUnit.Framework;

/// <summary>Each method writes its name to Log. NUnit runs this fixture for real when you check step 6.</summary>
public class Lifecycle
{
    public static readonly List<string> Log = [];

    public Lifecycle() => Log.Add("constructor");
    [OneTimeSetUp] public void Once() => Log.Add("one-time setup");
    [SetUp] public void Before() => Log.Add("setup");
    [Test] public void A() => Log.Add("test A");
    [Test] public void B() => Assert.Fail("B always fails. Does its teardown still run?");
    [TearDown] public void After() => Log.Add("teardown");
    [OneTimeTearDown] public void Last() => Log.Add("one-time teardown");

    /// <summary>What Log holds after the run, from first to last. B writes nothing of its own.</summary>
    public static string[] Predicted() =>
    [
        // lab:begin Step 6: list the lines, for example "constructor", "one-time setup", ...
        // lab:give
        "constructor",
        "one-time setup",
        "setup", "test A", "teardown",
        "setup", "teardown",
        "one-time teardown",
        // lab:end
    ];
}
