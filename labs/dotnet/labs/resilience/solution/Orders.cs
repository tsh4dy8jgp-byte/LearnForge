using System.Net;

public static class Orders
{
    /// <summary>Places one order. A slow answer is repeated, and there is still only one order.</summary>
    public static async Task<HttpStatusCode> Place(HttpClient http, string item, TimeProvider time)
    {
        var pipeline = Calls.RetryWithLimit(time);
        // lab:begin Step 4: the second request looks like a second order.
        // lab:give var response = await pipeline.ExecuteAsync(async cancel =>
        // lab:give {
        // lab:give     var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = new StringContent(item) };
        // lab:give     return await http.SendAsync(request, cancel);
        // lab:give });
        var key = Guid.NewGuid().ToString();
        var response = await pipeline.ExecuteAsync(async cancel =>
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = new StringContent(item) };
            request.Headers.Add("Idempotency-Key", key);
            return await http.SendAsync(request, cancel);
        });
        // lab:end
        return response.StatusCode;
    }
}
