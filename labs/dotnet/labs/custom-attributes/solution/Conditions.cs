using System.Globalization;
using System.Reflection;

/// <summary>Where and when the tests run.</summary>
public sealed record TestEnvironment(string Os, string Browser, DateOnly Today);

/// <summary>An attribute that can keep a test from running. Returns the reason, or null when the test may run.</summary>
public interface IRunCondition
{
    string? SkipReason(TestEnvironment environment);
}

// The attributes and the class of the challenge:
//
// [OnlyOn(Os = "linux", Browser = "chrome")]
//   Both are optional. Skips when one that is given differs, without looking at upper and lower case.
//   Reason: "only on linux" or "only with chrome". The system is looked at first.
// [Quarantine("2027-03-01", "flaky, see bug 17")]
//   Skips before this day, and runs from this day on, so that nobody forgets the test. Reason: "quarantine until 2027-03-01: flaky, see bug 17".
//   The text is a date in the form yyyy-MM-dd. Another form is a FormatException, not a silent skip.
//
// Both may stand on methods and classes, and [OnlyOn] several times: then ONE of those at the same place must fit,
// and the reason is that of the first.
//
// Selection.SkipReason(MethodInfo test, TestEnvironment environment)
//   Looks at the method first, then at its class. Returns the first reason, or null.
//   Other attributes that implement IRunCondition, which your code has never seen, work as well.

// lab:begin Challenge: write the two attributes and the class Selection.
// lab:give
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class OnlyOnAttribute : Attribute, IRunCondition
{
    public string? Os { get; init; }
    public string? Browser { get; init; }

    public string? SkipReason(TestEnvironment environment) =>
        !Fits(Os, environment.Os) ? $"only on {Os}" : !Fits(Browser, environment.Browser) ? $"only with {Browser}" : null;

    private static bool Fits(string? wanted, string actual) => wanted is null || wanted.Equals(actual, StringComparison.OrdinalIgnoreCase);
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class QuarantineAttribute(string until, string reason) : Attribute, IRunCondition
{
    public string? SkipReason(TestEnvironment environment) =>
        environment.Today < DateOnly.ParseExact(until, "yyyy-MM-dd", CultureInfo.InvariantCulture) ? $"quarantine until {until}: {reason}" : null;
}

public static class Selection
{
    public static string? SkipReason(MethodInfo test, TestEnvironment environment) => At(test, environment) ?? At(test.ReflectedType!, environment);

    private static string? At(MemberInfo place, TestEnvironment environment)
    {
        // Attributes of the same type are alternatives, different types must all agree.
        foreach (var group in place.GetCustomAttributes().OfType<IRunCondition>().GroupBy(c => c.GetType()))
        {
            var reasons = group.Select(c => c.SkipReason(environment)).ToArray();
            if (!reasons.Contains(null)) return reasons[0];
        }
        return null;
    }
}
// lab:end
