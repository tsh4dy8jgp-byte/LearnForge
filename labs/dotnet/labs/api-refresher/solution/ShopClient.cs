using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

public sealed record Order(int Id, string Item, decimal Price);

public sealed record NewOrder(string Item, decimal Price);

/// <summary>A client for the shop's API. http already knows the address of the server.</summary>
public sealed class ShopClient(HttpClient http)
{
    /// <summary>The status code as a number, also for errors.</summary>
    public async Task<int> StatusOf(string path)
    {
        // lab:begin Step 1: GET the path and return the code without throwing for 404 or 500.
        using var response = await http.GetAsync(path);
        return (int)response.StatusCode;
        // lab:end
    }

    /// <summary>GET orders/5. null for 404, an HttpRequestException for any other error.</summary>
    public async Task<Order?> Find(int id)
    {
        // lab:begin Step 2: look at the status before you read the body.
        using var response = await http.GetAsync($"orders/{id}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Order>();
        // lab:end
    }

    /// <summary>POST orders. Returns the address of the new order, which the server sends in a header.</summary>
    public async Task<Uri?> Create(NewOrder order)
    {
        // lab:begin Step 3: send the order as JSON and return the Location header.
        using var response = await http.PostAsJsonAsync("orders", order);
        response.EnsureSuccessStatusCode();
        return response.Headers.Location;
        // lab:end
    }

    /// <summary>The value of an Authorization header for basic authentication.</summary>
    public static AuthenticationHeaderValue Basic(string user, string password)
    {
        // lab:begin Step 4: the scheme is Basic, the value is user:password as UTF-8 in Base64.
        return new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
        // lab:end
    }

    /// <summary>GET me with a bearer token. Tests for several users share this client at the same time.</summary>
    public async Task<string> WhoAmI(string token)
    {
        // lab:begin Step 5: put the token on this request, not on the client.
        using var request = new HttpRequestMessage(HttpMethod.Get, "me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
        // lab:end
    }

    /// <summary>A client that remembers the cookies of the server, with the API key "lab-key" on every request.</summary>
    public static HttpClient WithSession(Uri server)
    {
        // lab:begin Step 6: a handler with a CookieContainer, and the header X-Api-Key.
        var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
        var client = new HttpClient(handler) { BaseAddress = server };
        client.DefaultRequestHeaders.Add("X-Api-Key", "lab-key");
        return client;
        // lab:end
    }
}

/// <summary>
/// Stands in for the server. It is a stub, because it returns a prepared answer, and a spy, because it remembers the requests.
/// </summary>
public sealed class FakeServer(HttpStatusCode status, string json) : HttpMessageHandler
{
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        // lab:begin Step 7: remember "GET /orders/5", and answer with the status and the JSON.
        Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
            RequestMessage = request,
        });
        // lab:end
    }
}
