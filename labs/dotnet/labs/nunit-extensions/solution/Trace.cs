using NUnit.Framework;
using NUnit.Framework.Interfaces;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class TraceAttribute : TestActionAttribute
{
    public static readonly List<string> Lines = [];

    // lab:begin Step 1: around each test.
    public override ActionTargets Targets => ActionTargets.Test;
    public override void BeforeTest(ITest test) => Lines.Add($"> {test.Name}");
    public override void AfterTest(ITest test) => Lines.Add($"< {test.Name} {TestContext.CurrentContext.Result.Outcome.Status}");
    // lab:give
    // lab:end
}
