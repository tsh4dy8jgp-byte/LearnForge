using System.Net;
using Labs.Checks;
using Microsoft.Extensions.Time.Testing;

public sealed class Shop(FakeTimeProvider time, params string[] answers) : HttpMessageHandler
{
    private readonly HashSet<string> keys = [];
    public int Orders, Requests;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        var answer = answers[Math.Min(Requests++, answers.Length - 1)];
        if (answer == "refused") throw new HttpRequestException("refused");
        if (answer is "400" or "429" or "503") return new((HttpStatusCode)int.Parse(answer));
        if (keys.Add(request.Headers.TryGetValues("Idempotency-Key", out var v) ? v.Single() : Guid.NewGuid().ToString())) Orders++;
        if (answer == "hang") await Task.Delay(TimeSpan.FromMinutes(1), time, cancel);
        return new(HttpStatusCode.Created);
    }

    public static async Task<(Shop Shop, string Result)> Order(params string[] answers)
    {
        var time = new FakeTimeProvider(); var shop = new Shop(time, answers);
        using var http = new HttpClient(shop) { BaseAddress = new("http://shop.test"), Timeout = Timeout.InfiniteTimeSpan };
        var work = Task.Run(() => new OrderClient(http, time).Send("tea"));
        for (var i = 1; !work.IsCompleted && i < 1500; i++) { await Task.Delay(3); if (i % 3 == 0) time.Advance(TimeSpan.FromSeconds(0.5)); }
        try { return (shop, ((int)await work.WaitAsync(TimeSpan.FromSeconds(1))).ToString()); } catch (Exception error) { return (shop, error.GetType().Name); }
    }
}

public static class Step1
{
    public static async Task Run()
    {
        // A lost connection after the order was saved: it does not depend on the limit of step 3.
        var time = new FakeTimeProvider(); var saved = new HashSet<string>(); var orders = 0; var requests = 0;
        using var http = new HttpClient(new Answer(request => { if (saved.Add(request.Headers.TryGetValues("Idempotency-Key", out var v) ? v.Single() : Guid.NewGuid().ToString())) orders++; return ++requests == 1 ? throw new HttpRequestException("lost") : new(HttpStatusCode.Created); })) { BaseAddress = new("http://shop.test") };
        async Task Send() { var work = Task.Run(() => new OrderClient(http, time).Send("tea")); while (!work.IsCompleted) { await Task.Delay(5); time.Advance(TimeSpan.FromSeconds(0.2)); } await work; }
        await Send();
        Check.Equal((2, 1), (requests, orders), "the number of requests and the number of orders after one click", "Send: how does the shop recognise the second request?");
        await Send();
        Check.Equal(2, orders, "the number of orders after a second click", "Send");
    }
}

public sealed class Answer(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) => Task.Run(() => answer(request));
}

public static class Step2
{
    public static async Task Run()
    {
        var (shop, result) = await Shop.Order("400");
        Check.Equal((1, "400"), (shop.Requests, result), "the number of requests and the answer for a card that is declined", "OrderClient: which answers can get better?");
        foreach (var answer in new[] { "503", "429", "refused" }) Check.Equal((2, "201"), await Requests(answer, "201"), $"the number of requests and the answer after {answer}", "OrderClient");
    }
    private static async Task<(int, string)> Requests(params string[] answers) { var (shop, result) = await Shop.Order(answers); return (shop.Requests, result); }
}

public static class Step3
{
    public static async Task Run()
    {
        var (shop, result) = await Shop.Order("hang", "hang", "201");
        Check.Equal((3, "201"), (shop.Requests, result), "the number of requests and the answer after two slow attempts", "OrderClient: the order of retry and timeout, and what the retry handles");
    }
}

public static class Step4
{
    private static async Task<int> Ask(string body)
    {
        using var http = new HttpClient(new Answer(_ => new(HttpStatusCode.OK) { Content = new StringContent(body) })) { BaseAddress = new("http://shop.test") };
        return await new OrderClient(http, TimeProvider.System).Discount("ana");
    }
    public static async Task Run()
    {
        Check.Equal(10, await Ask("""{"data":{"discount":10}}"""), "a good answer", "Discount");
        Check.Equal(0, await Ask("""{"data":{"discount":null}}"""), "a customer without a discount", "Discount");
        var error = await Check.ThrowsAsync<InvalidOperationException>(() => Ask("""{"data":{"discount":null},"errors":[{"message":"rules are down"}]}"""), "an error in the body, with status 200", "Discount");
        Check.Equal("rules are down", error.Message, "the message", "Discount");
    }
}

public static class Step5
{
    private sealed class Broken : Stream
    {
        private int given;
        public override int Read(byte[] buffer, int offset, int count) { if (given > 0) throw new IOException("lost"); given = Math.Min(count, 100); return given; }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false; public override long Length => throw new NotSupportedException(); public override long Position { get; set; }
        public override void Flush() { } public override long Seek(long o, SeekOrigin s) => 0; public override void SetLength(long v) { } public override void Write(byte[] b, int o, int c) { }
    }
    public static async Task Run()
    {
        using var good = new HttpClient(new Answer(_ => new(HttpStatusCode.OK) { Content = new StringContent("receipt 1") })) { BaseAddress = new("http://shop.test") };
        await new OrderClient(good, TimeProvider.System).SaveReceipt(1, "r.txt");
        Check.Equal("receipt 1", File.ReadAllText("r.txt"), "a complete receipt", "SaveReceipt");
        using var bad = new HttpClient(new Answer(_ => new(HttpStatusCode.OK) { Content = new StreamContent(new Broken()) })) { BaseAddress = new("http://shop.test") };
        foreach (var file in new[] { "r.txt", "new.txt" })
            try { await new OrderClient(bad, TimeProvider.System).SaveReceipt(2, file); Check.Fail("an exception when the connection breaks", "none", "SaveReceipt"); } catch (Exception error) when (error is IOException or HttpRequestException) { }
        Check.That(!File.Exists("new.txt"), "no file after a broken download", "half a receipt", "SaveReceipt");
        Check.Equal("receipt 1", File.ReadAllText("r.txt"), "the old receipt after a broken download", "SaveReceipt");
    }
}
