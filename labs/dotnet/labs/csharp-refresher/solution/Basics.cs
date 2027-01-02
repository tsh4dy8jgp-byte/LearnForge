public enum Outcome { Passed, Failed, Skipped }

public sealed record Person(string? Name);

public sealed record TestInfo(string Title, Person? Owner);

public static class Basics
{
    /// <summary>P, F and S in the nightly report. Any other code is an ArgumentException that names the parameter.</summary>
    public static Outcome FromCode(string code)
    {
        // lab:begin Step 1: one switch, and nameof for the parameter name.
        return code switch
        {
            "P" => Outcome.Passed,
            "F" => Outcome.Failed,
            "S" => Outcome.Skipped,
            _ => throw new ArgumentException($"Unknown code \"{code}\".", nameof(code)),
        };
        // lab:end
    }

    /// <summary>The share of passed tests in percent, with one decimal. 0 when nothing ran.</summary>
    public static double PassRate(int passed, int total)
    {
        // lab:begin Step 2: two ints divided by each other give an int.
        return total == 0 ? 0 : Math.Round(100.0 * passed / total, 1);
        // lab:end
    }

    /// <summary>"login [chrome, headless]" or "login [firefox, headed]".</summary>
    // lab:begin Step 3: make browser ("chrome") and headless (true) optional, and write the body.
    // lab:give public static string Label(string test, string browser, bool headless)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static string Label(string test, string browser = "chrome", bool headless = true) =>
        $"{test} [{browser}, {(headless ? "headless" : "headed")}]";
    // lab:end

    /// <summary>The owner's name in capitals, or UNASSIGNED when any part is missing.</summary>
    public static string Owner(TestInfo? info)
    {
        // lab:begin Step 4: one line with ?. and ?? is enough.
        return info?.Owner?.Name?.ToUpperInvariant() ?? "UNASSIGNED";
        // lab:end
    }

    /// <summary>Logs "start", then "failed: MESSAGE" if the step throws, and "end" in every case. Returns whether it passed.</summary>
    public static bool RunStep(Action step, List<string> log)
    {
        // lab:begin Step 5: try, catch and finally.
        log.Add("start");
        try
        {
            step();
            return true;
        }
        catch (Exception error)
        {
            log.Add("failed: " + error.Message);
            return false;
        }
        finally
        {
            log.Add("end");
        }
        // lab:end
    }

    /// <summary>At most max characters. Longer text ends with "…", which counts. null becomes "".</summary>
    // lab:begin Step 6: this should work as title.Shorten(20), also when title is null.
    // lab:give public static string Shorten(string? text, int max)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static string Shorten(this string? text, int max)
    {
        if (text is null) return "";
        return text.Length <= max ? text : text[..(max - 1)] + "…";
    }
    // lab:end

    /// <summary>"nothing", "number 5", "empty text", "text abc", or the type name for anything else.</summary>
    public static string Describe(object? value)
    {
        // lab:begin Step 7: test the type and the value with patterns.
        return value switch
        {
            null => "nothing",
            int number => $"number {number}",
            "" => "empty text",
            string text => $"text {text}",
            _ => value.GetType().Name,
        };
        // lab:end
    }

    /// <summary>One function for each attempt. The first returns 1, the second 2, and so on, whenever they are called.</summary>
    public static List<Func<int>> Attempts(int count)
    {
        // lab:begin Step 8: the functions run after the loop has ended.
        var attempts = new List<Func<int>>();
        for (var i = 1; i <= count; i++)
        {
            var number = i;
            attempts.Add(() => number);
        }
        return attempts;
        // lab:end
    }
}
