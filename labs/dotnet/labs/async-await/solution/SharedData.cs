using System.Collections.Concurrent;

/// <summary>
/// Creates expensive test data once and shares it between tests that run at the same time.
/// - Get(key, create) returns the value for the key. Only the first caller creates it. Others who ask meanwhile wait for the same value.
/// - Different keys never wait for each other.
/// - A failed creation reaches everybody who waits for it, but it is not remembered: the next call tries again.
/// - It makes no difference whether create throws at once or returns a task that fails later.
/// - Get(key, create, cancel): cancelling ends the waiting of this caller only. The creation goes on for the others.
/// </summary>
public sealed class SharedData<TKey, TValue> where TKey : notnull
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public Task<TValue> Get(TKey key, Func<TKey, Task<TValue>> create, CancellationToken cancel = default) => throw new NotImplementedException();
    private readonly ConcurrentDictionary<TKey, Lazy<Task<TValue>>> values = new();

    public Task<TValue> Get(TKey key, Func<TKey, Task<TValue>> create, CancellationToken cancel = default)
    {
        Lazy<Task<TValue>>? mine = null;
        // GetOrAdd may call its function twice at the same time. The Lazy makes sure that create still runs once.
        mine = new(async () =>
        {
            try { return await create(key); }
            catch
            {
                values.TryRemove(new(key, mine!));
                throw;
            }
        });
        return values.GetOrAdd(key, mine).Value.WaitAsync(cancel);
    }
    // lab:end
}
