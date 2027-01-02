// lab:begin Task 2. This file is empty on purpose. Write a class Wait with one method Until, including its signature. A test uses it like this:
// lab:give //
// lab:give //     Order order = await Wait.Until(cancel => api.GetOrder(7, cancel), o => o.State == "paid", attempts: 5, pause);
// lab:give //
// lab:give // - It reads a value of any type, until the condition accepts it, and returns this value.
// lab:give // - It reads at most attempts times. Between two reads it awaits pause(cancel). pause is a Func<CancellationToken, Task>. There is none after the last read.
// lab:give // - When no value is accepted, it throws a TimeoutException whose message contains the last value, as text.
// lab:give // - An HttpRequestException while reading counts as an attempt. If the last attempt fails like this, it is the InnerException. Other exceptions reach the caller at once.
// lab:give // - A fifth parameter, cancel, is optional. It is passed to read and to pause.
public static class Wait
{
    public static async Task<T> Until<T>(Func<CancellationToken, Task<T>> read, Func<T, bool> accepts, int attempts, Func<CancellationToken, Task> pause, CancellationToken cancel = default)
    {
        var seen = "nothing";
        HttpRequestException? failure = null;
        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            if (attempt > 1) await pause(cancel);
            try
            {
                failure = null;
                var value = await read(cancel);
                if (accepts(value)) return value;
                seen = value?.ToString() ?? "null";
            }
            catch (HttpRequestException error) { failure = error; }
        }
        throw new TimeoutException($"Not accepted after {attempts} attempts. Last value: {seen}", failure);
    }
}
// lab:end
