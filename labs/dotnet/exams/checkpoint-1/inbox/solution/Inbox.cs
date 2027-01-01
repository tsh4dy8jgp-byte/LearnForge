/// <summary>A mail server in a test environment. It raises Received from any thread.</summary>
public interface IMailServer
{
    event Action<Mail>? Received;
}

public sealed record Mail(string To, string Subject);

/// <summary>
/// Collects the mails of a test, so that it can wait for one.
/// - Mails gives the mails so far. A list that somebody got earlier never changes, and nobody can change it, not even with a cast.
/// - WaitFor returns the first mail that fits, whether it has arrived already or comes later. Several calls may wait at the same time.
/// - When the time is over it is a TimeoutException, whose message contains the subjects that did arrive. Cancelling is an OperationCanceledException.
/// - Dispose stops listening to the server.
/// </summary>
public sealed class Inbox : IDisposable
{
    // lab:begin Task 2
    // lab:give public Inbox(IMailServer server) { }
    // lab:give public IReadOnlyList<Mail> Mails => throw new NotImplementedException();
    // lab:give public Task<Mail> WaitFor(Func<Mail, bool> fits, TimeSpan limit, CancellationToken cancel = default) => throw new NotImplementedException();
    // lab:give public void Dispose() => throw new NotImplementedException();
    private readonly IMailServer server;
    private readonly List<Mail> mails = [];
    private readonly List<(Func<Mail, bool> Fits, TaskCompletionSource<Mail> Found)> waiting = [];

    public Inbox(IMailServer server)
    {
        this.server = server;
        server.Received += Keep;
    }

    public IReadOnlyList<Mail> Mails { get { lock (mails) return mails.ToArray().AsReadOnly(); } }

    private void Keep(Mail mail)
    {
        lock (mails)
        {
            mails.Add(mail);
            foreach (var (fits, found) in waiting) if (fits(mail)) found.TrySetResult(mail);
        }
    }

    public async Task<Mail> WaitFor(Func<Mail, bool> fits, TimeSpan limit, CancellationToken cancel = default)
    {
        var found = new TaskCompletionSource<Mail>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (mails)
        {
            // Looking back and starting to wait happen under one lock. Otherwise a mail could arrive in between.
            if (mails.FirstOrDefault(fits) is { } early) return early;
            waiting.Add((fits, found));
        }
        try { return await found.Task.WaitAsync(limit, cancel); }
        catch (TimeoutException) { throw new TimeoutException($"No mail fits. Arrived: {string.Join(", ", Mails.Select(m => m.Subject))}"); }
        finally { lock (mails) waiting.RemoveAll(w => w.Found == found); }
    }

    public void Dispose() => server.Received -= Keep;
    // lab:end
}
