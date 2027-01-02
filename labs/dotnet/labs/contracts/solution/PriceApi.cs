using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

/// <summary>The service of the other team, in four versions. You do not have to change it.</summary>
public static class PriceApi
{
    public static void Version1(WebApplication app, Dictionary<string, int> prices) => Map(app, prices, (item, cents) => new { cents });
    public static void Version2(WebApplication app, Dictionary<string, int> prices) => Map(app, prices, (item, cents) => new { item, cents, currency = "EUR" });
    public static void Version3(WebApplication app, Dictionary<string, int> prices) => Map(app, prices, (item, cents) => new { amount = cents });
    public static void Version4(WebApplication app, Dictionary<string, int> prices) => Map(app, prices, (item, cents) => new { cents = cents.ToString() });

    private static void Map(WebApplication app, Dictionary<string, int> prices, Func<string, int, object> answer) =>
        app.MapGet("/prices/{item}", (string item) => prices.TryGetValue(item, out var cents) ? Results.Json(answer(item, cents)) : Results.NotFound());

    /// <summary>Pact calls this before each interaction. It exists only in the test of the provider.</summary>
    public static void States(WebApplication app, Dictionary<string, int> prices) => app.MapPost("/provider-states", async (HttpContext context) =>
    {
        using var body = await JsonDocument.ParseAsync(context.Request.Body);
        prices.Clear();
        if (body.RootElement.GetProperty("state").GetString() == "tea costs 450") prices["tea"] = 450;
        return Results.Ok();
    });
}
