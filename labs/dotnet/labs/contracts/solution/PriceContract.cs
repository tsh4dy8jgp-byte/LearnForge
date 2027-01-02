using System.Net;
using System.Net.Http.Json;
using PactNet;
using PactNet.Matchers;

/// <summary>The client in the shop. It uses only the field cents.</summary>
public sealed class PriceClient(HttpClient http)
{
    public async Task<int?> Cents(string item)
    {
        using var response = await http.GetAsync($"/prices/{item}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        // lab:begin Step 7: accept additional fields without weakening the cents check.
        // lab:give return (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["cents"];
        using var document = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>();
        if (document is null || document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("cents", out var value) ||
            value.ValueKind != System.Text.Json.JsonValueKind.Number || !value.TryGetInt32(out var cents))
            throw new System.Text.Json.JsonException("Expected an integer cents field.");
        return cents;
        // lab:end
    }
}

/// <summary>Each method is the heart of one test of the consumer.</summary>
public static class PriceContract
{
    public static async Task Tea(IPactBuilderV4 pact)
    {
        // lab:begin Steps 1, 2 and 4: describe the request and the answer.
        // lab:give throw new NotImplementedException();
        pact.UponReceiving("a price for tea")
            .Given("tea costs 450")
            .WithRequest(HttpMethod.Get, "/prices/tea")
            .WillRespond()
            .WithStatus(HttpStatusCode.OK)
            .WithJsonBody(new { cents = Match.Integer(450) });
        // lab:end

        await pact.VerifyAsync(async context =>
        {
            var cents = await new PriceClient(new HttpClient { BaseAddress = context.MockServerUri }).Cents("tea");
            if (cents != 450) throw new InvalidOperationException($"The client reads {cents}.");
        });
    }

    public static async Task Milk(IPactBuilderV4 pact)
    {
        // lab:begin Steps 3 and 4: the product that does not exist.
        // lab:give throw new NotImplementedException();
        pact.UponReceiving("no price for milk")
            .Given("there is no milk")
            .WithRequest(HttpMethod.Get, "/prices/milk")
            .WillRespond()
            .WithStatus(HttpStatusCode.NotFound);
        // lab:end

        await pact.VerifyAsync(async context =>
        {
            var cents = await new PriceClient(new HttpClient { BaseAddress = context.MockServerUri }).Cents("milk");
            if (cents is not null) throw new InvalidOperationException($"The client reads {cents}.");
        });
    }
}
