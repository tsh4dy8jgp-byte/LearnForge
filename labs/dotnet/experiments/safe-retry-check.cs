// Runs the cross-check "A safe retry" of the course. "lab verify-course" puts one choice for each part into the three places
// marked with slot, runs all 27 combinations, and compares what they print with the table in the pack.
using System.Net;
using Microsoft.Extensions.Time.Testing;
using Polly;
using Polly.Retry;
using Polly.Timeout;

foreach (var (situation, answers) in new (string, string[])[] { ("all-well", ["201"]), ("lost-answer", ["hang", "201"]), ("short-break", ["503", "503", "201"]), ("declined", ["400"]) })
{
    var time = new FakeTimeProvider();
    var shop = new Shop(time, answers);
    using var http = new HttpClient(shop) { BaseAddress = new("http://shop.test"), Timeout = Timeout.InfiniteTimeSpan };
    var start = time.GetUtcNow();
    var work = Task.Run(() => Checkout.Place(http, time));
    for (var i = 1; !work.IsCompleted; i++)
    {
        await Task.Delay(3);
        if (i % 3 == 0 && !work.IsCompleted) time.Advance(TimeSpan.FromSeconds(0.5));
    }
    string seen;
    try { seen = ((int)await work).ToString(); }
    catch (Exception error) when (error is TimeoutRejectedException or OperationCanceledException) { seen = "no answer"; }
    if (time.GetUtcNow() - start > TimeSpan.FromSeconds(30)) seen += " after 60 s";
    Console.WriteLine($"{situation}|Orders={shop.Orders}|Requests={shop.Requests}|Answer={seen}");
}

static class Checkout
{
    /* slot:repeat */

    public static async Task<HttpStatusCode> Place(HttpClient http, TimeProvider time)
    {
        var retry = new RetryStrategyOptions<HttpResponseMessage> { MaxRetryAttempts = 3, Delay = TimeSpan.FromSeconds(1), ShouldHandle = args => ValueTask.FromResult(Again(args.Outcome)) };
        /* slot:limit */
        /* slot:request */
    }

    static HttpRequestMessage Order(string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = new StringContent("tea") };
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return request;
    }
}

/// <summary>Saves an order with each new key. "hang" saves it too, and then answers a minute too late.</summary>
sealed class Shop(TimeProvider time, string[] answers) : HttpMessageHandler
{
    private readonly HashSet<string> keys = [];
    public int Orders, Requests;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        var answer = answers[Math.Min(Requests++, answers.Length - 1)];
        if (answer is "503" or "400") return new((HttpStatusCode)int.Parse(answer));
        if (keys.Add(request.Headers.TryGetValues("Idempotency-Key", out var values) ? values.Single() : Guid.NewGuid().ToString())) Orders++;
        if (answer == "hang") await Task.Delay(TimeSpan.FromSeconds(60), time, cancel);
        return new(HttpStatusCode.Created);
    }
}
