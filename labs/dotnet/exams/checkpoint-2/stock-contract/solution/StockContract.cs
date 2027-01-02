using System.Net;
using System.Net.Http.Json;
using PactNet;
using PactNet.Matchers;

/// <summary>The client in the shop. You do not have to change it.</summary>
public sealed class StockClient(HttpClient http)
{
    public async Task<int> Pieces(string item)
    {
        using var response = await http.GetAsync($"/stock/{item}");
        if (response.StatusCode == HttpStatusCode.NotFound) return 0;
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["pieces"];
    }
}

public static class StockContract
{
    public static async Task Tea(IPactBuilderV4 pact)
    {
        // lab:begin Steps 1 and 3: describe the request and the answer.
        // lab:give throw new NotImplementedException();
        pact.UponReceiving("pieces of tea")
            .Given("tea is in stock")
            .WithRequest(HttpMethod.Get, "/stock/tea")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithJsonBody(new { pieces = Match.Integer(12) });
        // lab:end
        await Run(pact, "tea", 12);
    }

    public static async Task Milk(IPactBuilderV4 pact)
    {
        // lab:begin Steps 2 and 3: describe the request and the answer.
        // lab:give throw new NotImplementedException();
        pact.UponReceiving("pieces of milk")
            .Given("milk is unknown")
            .WithRequest(HttpMethod.Get, "/stock/milk")
            .WillRespond()
            .WithStatus(HttpStatusCode.NotFound);
        // lab:end
        await Run(pact, "milk", 0);
    }

    private static Task Run(IPactBuilderV4 pact, string item, int expected) => pact.VerifyAsync(async context =>
    {
        var pieces = await new StockClient(new HttpClient { BaseAddress = context.MockServerUri }).Pieces(item);
        if (pieces != expected) throw new InvalidOperationException($"The client reads {pieces}.");
    });
}
