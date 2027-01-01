/// <summary>
/// Lets the parts of a test framework talk without knowing each other.
/// - Subscribe&lt;T&gt;(handler) registers a handler for events of exactly the type T. Disposing the result removes that registration,
///   once. The same handler may be registered twice and is then called twice.
/// - Publish&lt;T&gt;(event) calls the handlers in the order of their registration and returns how many there were.
/// - A handler that throws does not stop the others. Afterwards Publish throws an AggregateException with all failures.
/// - Handlers may subscribe and unsubscribe while an event is published. This affects only later events.
/// - Several threads may use the bus at the same time.
/// </summary>
public sealed class EventBus
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give
    private readonly Lock gate = new();
    private readonly Dictionary<Type, List<(object Key, Delegate Handler)>> handlers = [];

    public IDisposable Subscribe<T>(Action<T> handler)
    {
        var key = new object();
        lock (gate)
        {
            if (!handlers.TryGetValue(typeof(T), out var list)) handlers[typeof(T)] = list = [];
            list.Add((key, handler));
        }
        return new Subscription(() => { lock (gate) handlers[typeof(T)].RemoveAll(h => h.Key == key); });
    }

    public int Publish<T>(T message)
    {
        Delegate[] now;
        // The handlers run outside the lock, or one that waits for another thread could block for ever.
        lock (gate) now = handlers.TryGetValue(typeof(T), out var list) ? list.Select(h => h.Handler).ToArray() : [];
        var failures = new List<Exception>();
        foreach (var handler in now)
        {
            try { ((Action<T>)handler)(message); }
            catch (Exception failure) { failures.Add(failure); }
        }
        return failures.Count > 0 ? throw new AggregateException(failures) : now.Length;
    }
    // lab:end
}
