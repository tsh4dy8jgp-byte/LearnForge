using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Labs.Checks;

/// <summary>What the checks of a lab use. "what" names the behaviour and "look" the place, never the answer.</summary>
public static partial class Check
{
    /// <summary>The folder with the learner's own files. Checks run in a temporary copy of it.</summary>
    public static string Work => Environment.GetEnvironmentVariable("LAB_WORK") ?? Directory.GetCurrentDirectory();

    public static void Equal<T>(T expected, T actual, string what, string look)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            Fail($"{what}: {Show(expected)}", Show(actual), look);
    }

    public static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T>? actual, string what, string look)
    {
        var wanted = expected.ToArray();
        var got = actual?.ToArray();
        if (got is null || !wanted.SequenceEqual(got)) Fail($"{what}: {Show(wanted)}", Show(got), look);
    }

    public static void That(bool holds, string expected, string actual, string look)
    {
        if (!holds) Fail(expected, actual, look);
    }

    public static TException Throws<TException>(Action action, string what, string look) where TException : Exception
    {
        try { action(); }
        catch (NotImplementedException) when (typeof(TException) != typeof(NotImplementedException)) { throw; }
        catch (TException error) { return error; }
        catch (Exception other) { Fail($"{what}: {typeof(TException).Name}", $"{other.GetType().Name}: {other.Message}", look); }
        Fail($"{what}: {typeof(TException).Name}", "no exception", look);
        return null!;
    }

    public static async Task<TException> ThrowsAsync<TException>(Func<Task> action, string what, string look) where TException : Exception
    {
        try { await action(); }
        catch (NotImplementedException) when (typeof(TException) != typeof(NotImplementedException)) { throw; }
        catch (TException error) { return error; }
        catch (Exception other) { Fail($"{what}: {typeof(TException).Name}", $"{other.GetType().Name}: {other.Message}", look); }
        Fail($"{what}: {typeof(TException).Name}", "no exception", look);
        return null!;
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    public static void Fail(string expected, string actual, string look) => throw new CheckFailedException(expected, actual, look);

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    public static void Skip(string reason) => throw new StepSkippedException(reason);

    /// <summary>What the action writes to the console.</summary>
    public static string Output(Action action)
    {
        var before = Console.Out;
        using var text = new StringWriter();
        Console.SetOut(text);
        try { action(); }
        finally { Console.SetOut(before); }
        return text.ToString().ReplaceLineEndings("\n").TrimEnd('\n');
    }

    /// <summary>The learner's source without comments. Only for steps whose lesson is the technique itself.</summary>
    public static string Source(string file) => Comments().Replace(File.ReadAllText(Path.Combine(Work, file)), "");

    public static string Show(object? value) => value switch
    {
        null => "null",
        string text => $"\"{text.Replace("\r", "\\r").Replace("\n", "\\n")}\"",
        char letter => $"'{letter}'",
        bool flag => flag ? "true" : "false",
        IFormattable number and not Enum => number.ToString(null, CultureInfo.InvariantCulture),
        IEnumerable items => "[" + string.Join(", ", items.Cast<object?>().Take(20).Select(Show)) + "]",
        _ => value.ToString() ?? "null",
    };

    [GeneratedRegex(@"//[^\r\n]*|/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comments();
}
