/// <summary>
/// Keeps hold of work that runs beside a test, such as reading a log or watching a queue, so that no failure is lost.
/// - Start(job) starts a job and returns at once. The job gets a token. It never throws because of the job, even if the job throws before its first await.
/// - The first job that fails cancels the token, so that the other jobs stop too.
/// - DisposeAsync cancels the token and waits until every job has ended.
/// - DisposeAsync then throws one AggregateException with every failure. A job that ended because the token was cancelled did not fail.
/// - After DisposeAsync has begun, Start is an ObjectDisposedException. A second DisposeAsync does nothing.
/// </summary>
public sealed class BackgroundJobs : IAsyncDisposable
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public void Start(Func<CancellationToken, Task> job) => throw new NotImplementedException();
    // lab:give public ValueTask DisposeAsync() => throw new NotImplementedException();
    private readonly CancellationTokenSource stop = new();
    private readonly List<Task<Exception?>> jobs = [];
    private bool closed;

    public void Start(Func<CancellationToken, Task> job)
    {
        lock (jobs)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            jobs.Add(Task.Run(() => Watch(job)));
        }
    }

    private async Task<Exception?> Watch(Func<CancellationToken, Task> job)
    {
        try { await job(stop.Token); return null; }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return null; }
        catch (Exception error)
        {
            await stop.CancelAsync();
            return error;
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (jobs)
        {
            if (closed) return;
            closed = true;
        }
        await stop.CancelAsync();
        var failures = (await Task.WhenAll(jobs)).OfType<Exception>().ToArray();
        stop.Dispose();
        if (failures.Length > 0) throw new AggregateException("Work in the background failed.", failures);
    }
    // lab:end
}
