using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Commands;

/// <summary>Runs a failing test again, up to attempts times in total. It changes the run only because NUnit looks for IRepeatTest.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AgainAttribute(int attempts) : NUnitAttribute, IRepeatTest
{
    public TestCommand Wrap(TestCommand command) => new AgainCommand(command, attempts);

    private sealed class AgainCommand(TestCommand inner, int attempts) : DelegatingTestCommand(inner)
    {
        private readonly TestCommand inner = inner;

        public override TestResult Execute(TestExecutionContext context)
        {
            // lab:begin Step 7: run the test until it does not fail, but at most attempts times.
            // lab:give _ = attempts;
            // lab:give return inner.Execute(context);
            for (var attempt = 1; ; attempt++)
            {
                try { context.CurrentResult = inner.Execute(context); }
                catch (Exception error) { context.CurrentResult.RecordException(error); }
                if (context.CurrentResult.ResultState.Status != TestStatus.Failed || attempt == attempts) return context.CurrentResult;
                context.CurrentResult = context.CurrentTest.MakeTestResult();
                // The new result has an empty output, so the earlier notes are written again.
                for (var failed = 1; failed <= attempt; failed++) context.OutWriter.WriteLine($"attempt {failed} failed");
            }
            // lab:end
        }
    }
}
