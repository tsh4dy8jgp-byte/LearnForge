using System.Diagnostics;
using System.Runtime.CompilerServices;
using NUnit.Framework;

// lab:begin Step 3: leave this class out of stack traces.
// lab:give
[StackTraceHidden]
// lab:end
public static class Expect
{
    // lab:begin Step 2: the compiler can deliver the text.
    // lab:give public static void True(bool condition, string? text = null)
    public static void True(bool condition, [CallerArgumentExpression(nameof(condition))] string? text = null)
    // lab:end
    {
        if (!condition) throw new AssertionException($"{text} is false");
    }
}
