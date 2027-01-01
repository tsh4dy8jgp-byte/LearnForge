using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace Labs.Checks;

/// <summary>Runs NUnit tests inside this process.</summary>
public static class NUnitSuite
{
    /// <param name="workers">0 runs everything on one thread.</param>
    public static ITestResult Run(Assembly assembly, IEnumerable<Type>? classes = null, int workers = 0)
    {
        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        runner.Load(assembly, new Dictionary<string, object> { ["NumberOfTestWorkers"] = workers });
        var filter = classes is null ? TestFilter.Empty : TestFilter.FromXml($"<filter><or>{string.Concat(classes.Select(c => $"<class>{c.FullName}</class>"))}</or></filter>");
        return runner.Run(TestListener.NULL, filter);
    }

    public static IReadOnlyList<ITestResult> Tests(ITestResult result) =>
        result.Test.IsSuite ? result.Children.SelectMany(Tests).ToArray() : [result];
}
