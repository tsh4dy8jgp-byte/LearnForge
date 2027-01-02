using System.Collections.Concurrent;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Commands;

/// <summary>
/// [NeedsService("mail")]: this test makes sense only when the service is there.
/// - Probe(name) says whether it is. Each service is asked at most once in a run, also when 200 tests need it. Forget() starts afresh.
/// - Service there: the test runs as usual.
/// - Service missing: the body does not run. The result is Ignored with the message "mail is not available".
/// - Probe throws: as missing, and the message goes on with the reason: "mail is not available: no route".
/// - With Required = true, as on a build server, a missing service is a Failure with the same message. A skipped test there would hide the gap.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class NeedsServiceAttribute(string name) : NUnitAttribute, IWrapTestMethod
{
    public static Func<string, bool> Probe { get; set; } = _ => true;
    public static bool Required { get; set; }
    public string Name => name;

    // lab:begin Challenge: fulfil the contract above.
    // lab:give public static void Forget() => throw new NotImplementedException();
    // lab:give public TestCommand Wrap(TestCommand command) => command;
    private static readonly ConcurrentDictionary<string, Lazy<string?>> Answers = new();

    public static void Forget() => Answers.Clear();

    public TestCommand Wrap(TestCommand command) => new Guard(command, this);

    /// <summary>Null when the service is there, otherwise what went wrong, which may be empty.</summary>
    private static string? Ask(string name)
    {
        try { return Probe(name) ? null : ""; }
        catch (Exception error) { return error.Message; }
    }

    private string? Problem() => Answers.GetOrAdd(Name, name => new(() => Ask(name))).Value;

    private sealed class Guard(TestCommand inner, NeedsServiceAttribute need) : DelegatingTestCommand(inner)
    {
        public override TestResult Execute(TestExecutionContext context)
        {
            if (need.Problem() is not { } problem) return innerCommand.Execute(context);
            context.CurrentResult.SetResult(Required ? ResultState.Failure : ResultState.Ignored, $"{need.Name} is not available{(problem.Length > 0 ? ": " + problem : "")}");
            return context.CurrentResult;
        }
    }
    // lab:end
}
