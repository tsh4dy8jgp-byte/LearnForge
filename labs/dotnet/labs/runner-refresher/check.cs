using Labs.Checks;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

public static class Runner
{
    public static ITestResult Run(Type fixture, string filter)
    {
        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        runner.Load(fixture.Assembly, new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
        return runner.Run(TestListener.NULL, TestFilter.FromXml($"<filter><and><class>{fixture.FullName}</class>{filter}</and></filter>"));
    }
}

public static class Step6
{
    public static void Run()
    {
        var predicted = Lifecycle.Predicted();
        if (predicted.Length == 0) throw new NotImplementedException();
        Lifecycle.Log.Clear();
        Runner.Run(typeof(Lifecycle), "");
        var first = Lifecycle.Log.Zip(predicted).TakeWhile(p => p.First == p.Second).Count();
        Check.That(Lifecycle.Log.SequenceEqual(predicted), $"{Lifecycle.Log.Count} lines in the order that NUnit really uses",
            $"{predicted.Length} lines, and the first {first} are right", "Predicted: a fixture object is shared by its tests, and teardown also runs after a failure");
    }
}

public static class Step7
{
    public static void Run()
    {
        Suite.Ran.Clear();
        Runner.Run(typeof(Suite), "<not><cat>Slow</cat></not>");
        Check.Sequence(["name", "price"], Suite.Ran.Order(), "the tests that run without the category Slow", "Suite: which tests wait for something outside?");
        Suite.Ran.Clear();
        Runner.Run(typeof(Suite), "<cat>Slow</cat>");
        Check.Sequence(["import", "mail"], Suite.Ran.Order(), "the tests in the category Slow", "Suite: the name of the category, with a capital S");
    }
}

public static class Step8
{
    public static void Run()
    {
        Check.Equal(0, Suite.EmptyRunExitCode("VSTest"), "VSTest exit code when a filter matches zero tests", "EmptyRunExitCode");
        Check.Equal(8, Suite.EmptyRunExitCode("Microsoft.Testing.Platform"), "Microsoft.Testing.Platform exit code when a filter matches zero tests", "EmptyRunExitCode");
        Check.Equal("--logger trx", Suite.TrxOption("VSTest"), "the TRX report option for VSTest", "TrxOption");
        Check.Equal("--report-trx", Suite.TrxOption("Microsoft.Testing.Platform"), "the TRX report option for Microsoft.Testing.Platform", "TrxOption");
        Check.Throws<ArgumentOutOfRangeException>(() => Suite.EmptyRunExitCode("Other"), "an unknown platform name", "EmptyRunExitCode");
    }
}
