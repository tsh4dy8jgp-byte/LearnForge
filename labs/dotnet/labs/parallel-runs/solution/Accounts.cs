using System.Threading.Channels;

public interface ILease : IAsyncDisposable
{
    string Account { get; }
}

/// <summary>Lends a few accounts to many tests. Nobody gets one that is in use.</summary>
public sealed class Accounts
{
    // lab:begin Step 5: wait for a free account, lend it, and take it back once.
    // lab:give public Accounts(params string[] names) { }
    // lab:give public ValueTask<ILease> Lease(CancellationToken cancel) => throw new NotImplementedException();
    private readonly Channel<string> free = Channel.CreateUnbounded<string>();

    public Accounts(params string[] names)
    {
        foreach (var name in names) free.Writer.TryWrite(name);
    }

    public async ValueTask<ILease> Lease(CancellationToken cancel) => new Loan(await free.Reader.ReadAsync(cancel), free.Writer);

    private sealed class Loan(string account, ChannelWriter<string> back) : ILease
    {
        private int given;
        public string Account => account;
        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref given, 1) == 0) back.TryWrite(account);
            return ValueTask.CompletedTask;
        }
    }
    // lab:end
}
