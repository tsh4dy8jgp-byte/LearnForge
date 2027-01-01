using System.Net;

/// <summary>Says which part of a test's preparation failed. The original exception is kept as InnerException.</summary>
public sealed class SetupException(string part, Exception inner) : Exception($"Setup failed: {part}", inner);

public static class Errors
{
    /// <summary>Returns fallback when the service answers 503. Every other exception passes through untouched.</summary>
    public static string Ask(Func<string> request, string fallback)
    {
        // lab:begin Step 1: an exception filter decides before the stack is unwound.
        try { return request(); }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.ServiceUnavailable) { return fallback; }
        // lab:end
    }

    /// <summary>Runs one part of the setup. A failure becomes a SetupException that names the part and keeps the cause.</summary>
    public static void Prepare(string part, Action action)
    {
        // lab:begin Step 2: a SetupException from a nested Prepare passes through without a second wrapper.
        try { action(); }
        catch (Exception error) when (error is not SetupException) { throw new SetupException(part, error); }
        // lab:end
    }

    /// <summary>Logs the message and lets the same exception continue with its original stack trace.</summary>
    public static void Logged(Action action, List<string> log)
    {
        // lab:begin Step 3: "throw error;" starts a new stack trace here.
        try { action(); }
        catch (Exception error)
        {
            log.Add(error.Message);
            throw;
        }
        // lab:end
    }
}
