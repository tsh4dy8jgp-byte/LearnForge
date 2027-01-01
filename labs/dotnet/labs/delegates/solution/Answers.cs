public static class Answers
{
    /// <summary>What each check says about the page, in order. A check that throws says "TYPE: message".</summary>
    public static List<string> Of(Func<string, string> checks, string page)
    {
        // lab:begin Step 7: checks(page) runs every target and returns the last answer only.
        var answers = new List<string>();
        foreach (Func<string, string> check in checks.GetInvocationList())
        {
            try { answers.Add(check(page)); }
            catch (Exception error) { answers.Add($"{error.GetType().Name}: {error.Message}"); }
        }
        return answers;
        // lab:end
    }
}
