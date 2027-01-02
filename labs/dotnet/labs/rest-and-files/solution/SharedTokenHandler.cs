using System.Net;
using System.Net.Http.Headers;

/// <summary>Token handler safe for parallel tests: one shared login task, cleared if login fails.</summary>
public sealed class SharedTokenHandler(Func<CancellationToken, Task<string>> getToken) : DelegatingHandler
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private Task<string>? current;

    public async Task<string> GetTokenAsync(CancellationToken cancel)
    {
        // lab:begin Step 7: share one in-flight login across parallel callers, and drop a failed task so the next call retries.
        Task<string> pending;
        await gate.WaitAsync(cancel);
        try
        {
            if (current is null || current.IsFaulted || current.IsCanceled)
                current = getToken(cancel);
            pending = current;
        }
        finally { gate.Release(); }
        return await pending;
        // lab:end
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        request.Headers.Authorization ??= new AuthenticationHeaderValue("Bearer", await GetTokenAsync(cancel));
        return await base.SendAsync(request, cancel);
    }

    public static async Task<HttpResponseMessage> PostWithReplayAsync(
        HttpClient http,
        string path,
        Func<HttpContent> bodyFactory,
        Func<CancellationToken, Task<string>> refreshToken,
        CancellationToken cancel)
    {
        // lab:begin Step 7: build a fresh HttpRequestMessage and HttpContent on the single retry after a 401.
        using var first = new HttpRequestMessage(HttpMethod.Post, path) { Content = bodyFactory() };
        var response = await http.SendAsync(first, cancel);
        if (response.StatusCode != HttpStatusCode.Unauthorized) return response;
        response.Dispose();
        var fresh = await refreshToken(cancel);
        using var retry = new HttpRequestMessage(HttpMethod.Post, path) { Content = bodyFactory() };
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fresh);
        return await http.SendAsync(retry, cancel);
        // lab:end
    }
}
