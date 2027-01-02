using System.Collections.Concurrent;
using System.Net;
using Labs.Checks;
using Microsoft.Extensions.Time.Testing;
using Polly;
using Polly.CircuitBreaker;

public static class Calls1
{
    public static HttpResponseMessage Answer(int status) => new((HttpStatusCode)status);

    /// <summary>Runs work on a clock that the check moves, and notes how long it took on this clock.</summary>
    public static async Task<(T? Value, Exception? Error, double Seconds)> Timed<T>(FakeTimeProvider time, Func<Task<T>> work, double limit = 120)
    {
        var start = time.GetUtcNow();
        var task = Task.Run(work);
        for (var i = 0; !task.IsCompleted; i++)
        {
            await Task.Delay(4);
            if (task.IsCompleted) break;
            if ((time.GetUtcNow() - start).TotalSeconds > limit) Check.Fail($"an answer within {limit} seconds on the clock of the test", "it still waits", "Calls");
            if (i % 2 == 1) time.Advance(TimeSpan.FromSeconds(0.5));
        }
        try { return (await task, null, (time.GetUtcNow() - start).TotalSeconds); }
        catch (Exception error) when (error is not CheckFailedException and not NotImplementedException) { return (default, error, (time.GetUtcNow() - start).TotalSeconds); }
    }
}

public static class Step1
{
    public static async Task Run()
    {
        foreach (var (answers, status, calls, what) in new[] { (new[] { 503, 500, 200 }, 200, 3, "503, 500, 200"), (new[] { 404, 200 }, 404, 1, "404"), (new[] { 400, 200 }, 400, 1, "400"), (new[] { 429, 408, 200 }, 200, 3, "429, 408, 200"), (new[] { 503, 503, 503, 503, 200 }, 503, 4, "503 without an end") })
        {
            var time = new FakeTimeProvider(); var n = 0;
            var pipeline = Calls.Retry(time);
            var (value, error, seconds) = await Calls1.Timed(time, () => pipeline.ExecuteAsync(_ => ValueTask.FromResult(Calls1.Answer(answers[n++]))).AsTask());
            Check.Equal((status, calls), ((int?)value?.StatusCode ?? 0, n), $"the status and the number of calls for the answers {what}", "Retry: ShouldHandle");
            if (calls == 4) Check.That(seconds is >= 7 and <= 9, "the pauses add up to 1 + 2 + 4 = 7 seconds", $"{seconds} seconds", "Retry: BackoffType");
        }
        var clock = new FakeTimeProvider(); var count = 0;
        var second = Calls.Retry(clock);
        var (ok, _, _) = await Calls1.Timed(clock, () => second.ExecuteAsync(_ => ++count == 1 ? throw new HttpRequestException("refused") : ValueTask.FromResult(Calls1.Answer(200))).AsTask());
        Check.Equal(200, (int?)ok?.StatusCode ?? 0, "the status after a refused connection", "Retry: HttpRequestException");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); int calls = 0, stopped = 0;
        var pipeline = Calls.RetryWithLimit(time);
        var (value, error, _) = await Calls1.Timed(time, () => pipeline.ExecuteAsync(async cancel =>
        {
            if (++calls == 3) return Calls1.Answer(200);
            try { await Task.Delay(TimeSpan.FromMinutes(10), time, cancel); } catch (OperationCanceledException) { stopped++; throw; }
            return Calls1.Answer(200);
        }).AsTask(), limit: 60);
        Check.Equal(3, calls, "the number of calls when the first two are too slow", "RetryWithLimit: is TimeoutRejectedException repeated, and is the timeout inside the retry?");
        Check.Equal(2, stopped, "the number of slow calls that were cancelled", "RetryWithLimit");
        Check.Equal(200, (int?)value?.StatusCode ?? 0, "the status at the end", "RetryWithLimit");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        foreach (var (header, least, most) in new[] { ((int?)7, 7.0, 8.0), (null, 1.0, 2.0) })
        {
            var time = new FakeTimeProvider(); var n = 0;
            var pipeline = Calls.Polite(time);
            var (value, _, seconds) = await Calls1.Timed(time, () => pipeline.ExecuteAsync(_ =>
            {
                var answer = Calls1.Answer(++n == 1 ? 429 : 200);
                if (n == 1 && header is { } s) answer.Headers.RetryAfter = new(TimeSpan.FromSeconds(s));
                return ValueTask.FromResult(answer);
            }).AsTask());
            Check.Equal(200, (int?)value?.StatusCode ?? 0, "the status at the end", "Polite");
            Check.That(seconds >= least && seconds <= most, header is null ? "a pause of 1 second without the header" : "a pause of 7 seconds for Retry-After: 7", $"{seconds} seconds", "Polite: DelayGenerator");
        }
    }
}

public static class Step4
{
    private sealed class Shop(FakeTimeProvider time) : HttpMessageHandler
    {
        public readonly List<string> Payloads = [];
        public readonly List<string> Orders = []; public readonly ConcurrentDictionary<string, bool> Keys = new(); public int Requests;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            var first = Interlocked.Increment(ref Requests) % 2 == 1;
            var body = await request.Content!.ReadAsStringAsync(CancellationToken.None);
            var key = request.Headers.TryGetValues("Idempotency-Key", out var values) ? values.Single() : Guid.NewGuid().ToString();
            Payloads.Add(body);
            if (Keys.TryAdd(key, true)) Orders.Add(body);           // the order is saved
            if (first) await Task.Delay(TimeSpan.FromMinutes(1), time, cancel);     // and the answer comes too late
            return Calls1.Answer(201);
        }
    }
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); var shop = new Shop(time);
        using var http = new HttpClient(shop) { BaseAddress = new("http://shop.test"), Timeout = Timeout.InfiniteTimeSpan };
        var (status, error, _) = await Calls1.Timed(time, async () => (int)await Orders.Place(http, "tea", time));
        Check.Equal(201, status, "the status that the customer sees", "Place");
        Check.Equal(2, shop.Requests, "the number of requests, because the first answer came too late", "Place");
        Check.Equal(1, shop.Orders.Count, "the number of orders in the shop", "Place: how does the server recognise the second request?");
        await Calls1.Timed(time, async () => (int)await Orders.Place(http, "tea", time));
        Check.Sequence(["tea", "tea", "tea", "tea"], shop.Payloads, "the same payload on each attempt", "Place: rebuild the request without changing its body");
        Check.Equal(2, shop.Orders.Count, "the number of orders after the customer really orders again", "Place: a new order needs a new key");
    }
}

public static class Step5
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); int reached = 0, refused = 0; var healthy = false;
        var pipeline = Calls.Breaker(time);
        async Task Call() { try { await pipeline.ExecuteAsync(_ => { reached++; return healthy ? ValueTask.FromResult(Calls1.Answer(200)) : throw new HttpRequestException(); }); } catch (HttpRequestException) { } catch (BrokenCircuitException) { refused++; } }
        for (var i = 0; i < 20; i++) await Call();
        Check.Equal(4, reached, "the number of calls that reach the service, out of 20", "Breaker: MinimumThroughput and FailureRatio");
        Check.Equal(16, refused, "the number of calls that are refused", "Breaker");
        time.Advance(TimeSpan.FromSeconds(4)); await Call();
        Check.Equal(4, reached, "the calls that reach the service after 4 seconds", "Breaker: BreakDuration");
        healthy = true; time.Advance(TimeSpan.FromSeconds(2));
        for (var i = 0; i < 3; i++) await Call();
        Check.Equal(7, reached, "the calls that reach the service when it is back after 6 seconds", "Breaker: BreakDuration");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); var n = 0; var notes = new List<string>();
        var pipeline = Calls.Noted(time, notes);
        await Calls1.Timed(time, () => pipeline.ExecuteAsync(_ => ++n switch { 1 => ValueTask.FromResult(Calls1.Answer(503)), 2 => throw new HttpRequestException("refused"), _ => ValueTask.FromResult(Calls1.Answer(200)) }).AsTask());
        Check.Sequence(["attempt 1: 503, waiting 1 s", "attempt 2: HttpRequestException, waiting 2 s"], notes, "the notes about a call that was green at the third attempt", "Noted: OnRetry");
    }
}

public static class Step7
{
    public static async Task Run()
    {
        var created = 0;
        var orders = new IdempotentOrders(async body => { await Task.Delay(40); return new Answer(201, $"order {Interlocked.Increment(ref created)}: {body}"); });
        Check.Equal(new Answer(201, "order 1: tea"), await orders.Place("k1", "tea"), "the first answer", "Place");
        Check.Equal(new Answer(201, "order 1: tea"), await orders.Place("k1", "tea"), "the answer for the same key and the same order", "Place: the same answer again");
        Check.Equal(422, (await orders.Place("k1", "cup")).Status, "the status when the key is used for another order", "Place");
        Check.Equal(1, created, "the number of orders so far", "Place");
        var together = Enumerable.Range(0, 8).Select(_ => orders.Place("k2", "tea")).ToArray();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var answers = await Task.WhenAll(together);
        Check.Equal(2, created, "the number of orders after 8 requests with one key at the same time", "Place");
        Check.Equal(1, answers.Distinct().Count(), "the number of different answers for these 8", "Place");
        var blocking = new IdempotentOrders(async body => { await Task.Delay(300); return new Answer(201, body); });
        clock.Restart(); var waiting = blocking.Place("k", "tea"); var returned = clock.ElapsedMilliseconds;
        Check.That(returned < 200, "Place returns a task at once, also for orders at the same time", $"the caller was blocked for {returned} ms", "Place: start the work without waiting for it");
        await waiting;
        var tries = 0;
        var shaky = new IdempotentOrders(body => ++tries == 1 ? throw new IOException("database is down") : Task.FromResult(new Answer(201, body)));
        await Check.ThrowsAsync<IOException>(() => shaky.Place("k3", "tea"), "a failure while the order is saved", "Place");
        Answer after;
        try { after = await shaky.Place("k3", "tea"); } catch (IOException) { Check.Fail("a new attempt with the same key after a failure", "the old failure again", "Place: do not keep a failure"); return; }
        Check.Equal(201, after.Status, "the status of the next attempt after a failure", "Place");
    }
}

public static class Step8
{
    public static async Task Run()
    {
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();
        var pipeline = Memory.BuildSafeGetPipeline(clock);
        var attempts = 0;
        var (res, err, _) = await Calls1.Timed(clock, () => pipeline.ExecuteAsync(_ =>
        {
            attempts++;
            return ValueTask.FromResult(new HttpResponseMessage(attempts < 3 ? System.Net.HttpStatusCode.ServiceUnavailable : System.Net.HttpStatusCode.OK));
        }).AsTask());
        Check.That(err is null, "pipeline completes without throwing after two 503s", err?.Message ?? "error", "Memory.BuildSafeGetPipeline");
        Check.Equal(3, attempts, "total attempts for two 503 responses followed by 200 (2 retries)", "Memory.BuildSafeGetPipeline");
        Check.Equal(System.Net.HttpStatusCode.OK, res!.StatusCode, "final response status", "Memory.BuildSafeGetPipeline");

        // Trigger the inner 3s timeout by advancing fake clock in background.
        attempts = 0;
        var slowClock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();
        var slowPipe = Memory.BuildSafeGetPipeline(slowClock);
        var work = Task.Run(() => slowPipe.ExecuteAsync(async ct =>
        {
            attempts++;
            await Task.Delay(TimeSpan.FromSeconds(5), slowClock, ct);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }).AsTask());
        for (var i = 0; i < 60 && !work.IsCompleted; i++)
        {
            await Task.Delay(5);
            if (!work.IsCompleted) slowClock.Advance(TimeSpan.FromSeconds(0.5));
        }
        await Check.ThrowsAsync<Polly.Timeout.TimeoutRejectedException>(() => work, "a call exceeding the 3s inner timeout and 10s outer timeout", "Memory.BuildSafeGetPipeline");
        Check.That(attempts >= 2, "at least two attempts before the outer 10s budget expires", $"only {attempts}", "Memory.BuildSafeGetPipeline: outer 10s, retry, inner 3s");
    }
}
