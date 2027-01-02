// lab:begin Step 10, from memory: a class Memory with an async generic method Retry(action, attempts). The caller gets the first value, or the last exception.
public static class Memory
{
    public static async Task<T> Retry<T>(Func<Task<T>> action, int attempts)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(); }
            catch (OperationCanceledException) { throw; }
            catch when (attempt < attempts) { }
        }
    }
}
// lab:end
