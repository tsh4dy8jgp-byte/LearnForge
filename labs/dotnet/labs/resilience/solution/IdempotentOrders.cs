using System.Collections.Concurrent;

public record Answer(int Status, string Text);

/// <summary>
/// Makes a repeated POST harmless. create(body) saves an order and returns the answer.
/// - A new key: create runs once, and its answer is kept.
/// - The same key with the same body: the kept answer comes back, and create does not run.
/// - The same key with another body: status 422. The old answer stays.
/// - Several requests with one key at the same time: create runs once, and all of them get its answer. Nobody blocks a thread.
/// - When create fails, all who wait get the exception. It is not kept, so a later request with this key tries again.
/// </summary>
public sealed class IdempotentOrders(Func<string, Task<Answer>> create)
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public Task<Answer> Place(string key, string body) => throw new NotImplementedException();
    private sealed record Entry(string Body, Lazy<Task<Answer>> Work);
    private readonly ConcurrentDictionary<string, Entry> saved = new();

    public async Task<Answer> Place(string key, string body)
    {
        var entry = saved.GetOrAdd(key, _ => new(body, new(() => create(body))));
        if (entry.Body != body) return new(422, "This key belongs to another order.");
        try { return await entry.Work.Value; }
        catch
        {
            saved.TryRemove(new(key, entry));
            throw;
        }
    }
    // lab:end
}
