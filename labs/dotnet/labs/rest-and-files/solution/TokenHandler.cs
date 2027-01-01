using System.Net;
using System.Net.Http.Headers;

/// <summary>Sits between HttpClient and the network, so that no test has to think about tokens. For requests without a body.</summary>
public sealed class TokenHandler(Func<CancellationToken, Task<string>> getToken) : DelegatingHandler
{
    private string? token;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        // lab:begin Step 1: add the token, and after a 401 try once more with a new one.
        // lab:give token = await getToken(cancel);
        // lab:give return await base.SendAsync(request, cancel);
        token ??= await getToken(cancel);
        var response = await Send();
        if (response.StatusCode != HttpStatusCode.Unauthorized) return response;
        response.Dispose();
        token = await getToken(cancel);
        return await Send();

        Task<HttpResponseMessage> Send()
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return base.SendAsync(request, cancel);
        }
        // lab:end
    }
}
