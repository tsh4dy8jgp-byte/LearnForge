using System.Diagnostics;
using System.Reflection;
using Labs.Checks;

namespace Labs.Runner;

internal static class StepHost
{
    public static async Task<StepReport> Run(Assembly assembly, string type)
    {
        try
        {
            var method = assembly.GetType(type, throwOnError: true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
                ?? throw new InvalidOperationException($"The lab itself is broken: {type} has no public static Run.");
            if (method.Invoke(null, null) is Task task) await task;
            return new(StepOutcome.Passed);
        }
        catch (Exception error)
        {
            return Describe(error, assembly);
        }
    }

    private static StepReport Describe(Exception error, Assembly assembly)
    {
        while (error is TargetInvocationException or TypeInitializationException or AggregateException { InnerExceptions.Count: 1 } && error.InnerException is { } inner) error = inner;
        return error switch
        {
            StepSkippedException => new(StepOutcome.Skipped, Actual: error.Message),
            CheckFailedException failed => new(StepOutcome.Missed, failed.Expected, failed.Actual, failed.Look),
            NotImplementedException => new(StepOutcome.Todo, Look: Place(error, assembly)),
            _ => new(StepOutcome.Missed, "your code runs without an unexpected exception", $"{error.GetType().Name}: {error.Message}", Place(error, assembly)),
        };
    }

    /// <summary>The learner's line closest to the exception. Lines of the check itself are left out.</summary>
    private static string? Place(Exception error, Assembly assembly)
    {
        var frame = new StackTrace(error, fNeedFileInfo: true).GetFrames()
            .FirstOrDefault(f => f.GetMethod()?.DeclaringType?.Assembly == assembly && f.GetFileName() is { } file && Path.GetFileName(file) != "check.cs");
        return frame is null ? null : $"{Path.GetFileName(frame.GetFileName())}, line {frame.GetFileLineNumber()}";
    }
}
