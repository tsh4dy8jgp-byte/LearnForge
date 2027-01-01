using NUnit.Framework;
using NUnit.Framework.Interfaces;

public class EvidenceTests
{
    public static readonly List<string> Shots = [];

    [Test] public void Opens() { }
    [Test] public void Pays() => Assert.Fail("The button is missing.");

    [TearDown]
    public void AfterEach()
    {
        // lab:begin Step 4: only after a failure.
        // lab:give Shots.Add("screenshot");
        if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed) Shots.Add("screenshot of " + TestContext.CurrentContext.Test.Name);
        // lab:end
    }
}
