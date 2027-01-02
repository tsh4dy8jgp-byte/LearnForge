// lab:begin Step 9, from memory: a class Memory with an async generic method Both(first, second). It runs two requests together and returns both results.
public static class Memory
{
    public static async Task<(A, B)> Both<A, B>(Func<Task<A>> first, Func<Task<B>> second)
    {
        static async Task<T> Start<T>(Func<Task<T>> load) => await load();
        var a = Start(first);
        var b = Start(second);
        var all = Task.WhenAll(a, b);
        try { await all; }
        catch when (all.Exception is not null) { throw all.Exception; }
        return (await a, await b);
    }
}
// lab:end
