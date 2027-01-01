using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Polly;
using Polly.Retry;
using Polly.Timeout;

public sealed class OrderClient
{
    private readonly HttpClient http;
    private readonly ResiliencePipeline<HttpResponseMessage> pipeline;

    public OrderClient(HttpClient http, TimeProvider time)
    {
        this.http = http;
        var retry = new RetryStrategyOptions<HttpResponseMessage>
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                // lab:begin Steps 2 and 3: what is worth another attempt?
                // lab:give .HandleResult(r => !r.IsSuccessStatusCode)
                .Handle<TimeoutRejectedException>()
                .HandleResult(r => (int)r.StatusCode is 408 or 429 or >= 500)
                // lab:end
        };
        pipeline = new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }
        // lab:begin Step 3: inside or outside?
        // lab:give .AddTimeout(TimeSpan.FromSeconds(2))
        // lab:give .AddRetry(retry)
        .AddRetry(retry)
        .AddTimeout(TimeSpan.FromSeconds(2))
        // lab:end
        .Build();
    }

    public async Task<HttpStatusCode> Send(string item) => (await Post(item)).StatusCode;

    private async Task<HttpResponseMessage> Post(string item)
    {
        // lab:begin Step 1: one click is one order.
        // lab:give return await pipeline.ExecuteAsync(async cancel =>
        // lab:give {
        // lab:give     var key = Guid.NewGuid().ToString();
        // lab:give     var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = new StringContent(item) };
        // lab:give     request.Headers.Add("Idempotency-Key", key);
        // lab:give     return await http.SendAsync(request, cancel);
        // lab:give });
        var key = Guid.NewGuid().ToString();
        return await pipeline.ExecuteAsync(async cancel =>
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = new StringContent(item) };
            request.Headers.Add("Idempotency-Key", key);
            return await http.SendAsync(request, cancel);
        });
        // lab:end
    }

    /// <summary>The discount in percent. null means no discount.</summary>
    public async Task<int> Discount(string customer)
    {
        using var response = await http.PostAsJsonAsync("/graphql", new { query = "query D($c: String!) { discount(customer: $c) }", variables = new { c = customer } });
        response.EnsureSuccessStatusCode();
        var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        // lab:begin Step 4: status 200 is not enough.
        // lab:give
        if (answer.TryGetProperty("errors", out var errors) && errors.GetArrayLength() > 0) throw new InvalidOperationException(errors[0].GetProperty("message").GetString());
        // lab:end
        var discount = answer.GetProperty("data").GetProperty("discount");
        return discount.ValueKind == JsonValueKind.Null ? 0 : discount.GetInt32();
    }

    public async Task SaveReceipt(int order, string path)
    {
        using var response = await http.GetAsync($"/receipts/{order}", HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        // lab:begin Step 5: the connection can break at any moment.
        // lab:give await using var file = File.Create(path);
        // lab:give await response.Content.CopyToAsync(file);
        var part = path + ".part";
        await using (var file = File.Create(part)) await response.Content.CopyToAsync(file);
        if (part != path) File.Move(part, path, overwrite: true);
        // lab:end
    }
}
