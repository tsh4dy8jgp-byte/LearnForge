using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LearnForge.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LearnForge.Tests;

public sealed class MarketplaceApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("learnforge-market-").FullName;
    private readonly string suffix = Guid.NewGuid().ToString("N")[..8];

    public void Dispose() => Directory.Delete(directory, true);

    private string FreeId => "market-free-" + suffix;
    private string PaidId => "market-paid-" + suffix;

    // Writes a listing pack and an index; the free listing can be re-written with a newer version.
    private WebApplicationFactory<Program> Market(string freeVersion = "1.0.0")
    {
        Directory.CreateDirectory(Path.Combine(directory, "packs"));
        File.WriteAllText(Path.Combine(directory, "packs", "free.json"), Json.Write(FlashcardTests.Sample() with { Id = FreeId, Version = freeVersion }));
        File.WriteAllText(Path.Combine(directory, "packs", "paid.json"), Json.Write(FlashcardTests.Sample() with { Id = PaidId }));
        File.WriteAllText(Path.Combine(directory, "packs", "duplicate.json"), Json.Write(FlashcardTests.Sample() with { Id = FreeId, Version = "0.1.0" }));
        File.WriteAllText(Path.Combine(directory, "packs", "broken.json"), "{ \"id\": \"broken\" }");
        File.WriteAllText(Path.Combine(directory, "index.json"), $$"""
            { "listings": [
              { "file": "packs/free.json", "publisher": "Example publisher", "category": "Study skills", "status": "preview" },
              { "file": "packs/paid.json", "publisher": "Example publisher", "category": "Study skills", "status": "ga",
                "price": { "amount": 12.5, "currency": "EUR", "billing": "monthly" } },
              { "file": "packs/duplicate.json", "publisher": "Example publisher", "category": "Study skills", "status": "ga" },
              { "file": "packs/broken.json", "publisher": "Example publisher", "category": "Study skills", "status": "ga" },
              { "file": "../outside.json", "publisher": "Example publisher", "category": "Study skills", "status": "ga" },
              { "file": "packs/free.json", "publisher": "", "category": "Study skills", "status": "ga" }
            ] }
            """);
        File.SetLastWriteTimeUtc(Path.Combine(directory, "index.json"), DateTime.UtcNow.AddSeconds(freeVersion == "1.0.0" ? 0 : 5));
        return factory.WithWebHostBuilder(b => b.UseSetting("Marketplace:Directory", directory));
    }

    private static async Task<JsonElement> Listing(HttpClient client, string id) =>
        await client.GetFromJsonAsync<JsonElement>("/api/marketplace/" + id);

    [Fact]
    public async Task Listings_show_compiled_contents_and_skip_invalid_entries()
    {
        var market = Market();
        var learner = await TestApi.Account(market);
        var listings = (await learner.GetFromJsonAsync<JsonElement>("/api/marketplace")).EnumerateArray().ToArray();
        Assert.Equal([FreeId, PaidId], listings.Select(l => l.GetProperty("packId").GetString()));
        var free = listings[0];
        Assert.Equal("preview", free.GetProperty("status").GetString());
        Assert.Equal("available", free.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, free.GetProperty("price").ValueKind);
        Assert.Equal(0, free.GetProperty("rating").GetProperty("count").GetInt32());
        var price = listings[1].GetProperty("price");
        Assert.Equal(12.5m, price.GetProperty("amount").GetDecimal());
        Assert.Equal("monthly", price.GetProperty("billing").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync("/api/marketplace/broken")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await market.CreateClient().GetAsync("/api/marketplace")).StatusCode);
    }

    [Fact]
    public async Task A_listing_whose_version_would_leave_no_room_is_not_offered_as_an_update()
    {
        var publisher = await TestApi.Publisher(Market());
        (await publisher.PostAsync($"/api/marketplace/{FreeId}/install", null)).EnsureSuccessStatusCode();
        publisher = await TestApi.Publisher(Market("2147483647.0.0"));
        Assert.Equal("installed", (await Listing(publisher, FreeId)).GetProperty("state").GetString());
        var refused = await publisher.PostAsync($"/api/marketplace/{FreeId}/install", null);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("major version up to 10001", await refused.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Publishers_install_free_listings_once_and_updates_when_the_listing_is_newer()
    {
        var market = Market();
        var learner = await TestApi.Account(market);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.PostAsync($"/api/marketplace/{FreeId}/install", null)).StatusCode);
        var publisher = await TestApi.Publisher(market);
        var installed = await publisher.PostAsync($"/api/marketplace/{FreeId}/install", null);
        installed.EnsureSuccessStatusCode();
        Assert.Equal("installed", (await installed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("state").GetString());
        Assert.Equal(HttpStatusCode.OK, (await learner.GetAsync("/api/catalog/" + FreeId)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await publisher.PostAsync($"/api/marketplace/{FreeId}/install", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await publisher.PostAsync($"/api/marketplace/{PaidId}/install", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await publisher.PostAsync("/api/marketplace/missing/install", null)).StatusCode);

        var updated = Market("1.1.0");
        var update = await Listing(learner, FreeId);
        Assert.Equal("updateAvailable", update.GetProperty("state").GetString());
        Assert.Equal("1.0.0", update.GetProperty("installedVersion").GetString());
        (await publisher.PostAsync($"/api/marketplace/{FreeId}/install", null)).EnsureSuccessStatusCode();
        Assert.Equal("1.1.0", (await learner.GetFromJsonAsync<JsonElement>("/api/catalog/" + FreeId)).GetProperty("version").GetString());
        using var scope = updated.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        Assert.Equal(2, await db.Audit.CountAsync(a => a.Action == "pack.installed" && db.Packs.Any(p => p.Id == a.ResourceId && p.PackId == FreeId)));
    }

    [Fact]
    public async Task Learners_rate_installed_packs_and_ratings_follow_their_account()
    {
        var market = Market();
        var alice = await TestApi.Account(market);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.PutAsJsonAsync($"/api/marketplace/{FreeId}/rating", new { stars = 4 })).StatusCode);
        var publisher = await TestApi.Publisher(market);
        (await publisher.PostAsync($"/api/marketplace/{FreeId}/install", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.PutAsJsonAsync($"/api/marketplace/{FreeId}/rating", new { stars = 6 })).StatusCode);
        (await alice.PutAsJsonAsync($"/api/marketplace/{FreeId}/rating", new { stars = 3 })).EnsureSuccessStatusCode();
        (await alice.PutAsJsonAsync($"/api/marketplace/{FreeId}/rating", new { stars = 4 })).EnsureSuccessStatusCode();
        var rated = await publisher.PutAsJsonAsync($"/api/marketplace/{FreeId}/rating", new { stars = 5 });
        var view = await rated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4.5, view.GetProperty("rating").GetProperty("average").GetDouble());
        Assert.Equal(2, view.GetProperty("rating").GetProperty("count").GetInt32());
        Assert.Equal(5, view.GetProperty("myRating").GetInt32());
        Assert.Equal(4, (await Listing(alice, FreeId)).GetProperty("myRating").GetInt32());

        var export = await alice.GetFromJsonAsync<JsonElement>("/api/me/export");
        Assert.Equal(4, export.GetProperty("ratings").EnumerateArray().Single().GetProperty("stars").GetInt32());
        (await alice.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/me/account") { Content = JsonContent.Create(new { password = TestApi.Password }) })).EnsureSuccessStatusCode();
        var after = await Listing(publisher, FreeId);
        Assert.Equal(1, after.GetProperty("rating").GetProperty("count").GetInt32());
    }
}

public class BundledMarketplaceTests
{
    // The shipped listings must all load, so a broken sample is caught here rather than silently skipped at runtime.
    [Fact]
    public void Every_bundled_listing_compiles()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "marketplace");
        var index = Json.Read<LearnForge.Api.Services.Marketplace.MarketplaceIndex>(File.ReadAllText(Path.Combine(root, "index.json")));
        Assert.NotEmpty(index.Listings);
        foreach (var entry in index.Listings.Select(l => Json.Read<LearnForge.Api.Services.Marketplace.MarketplaceEntry>(l.GetRawText())))
        {
            var compiled = ContentEngine.Compile(File.ReadAllText(Path.Combine(root, entry.File)));
            Assert.True(compiled.Success, entry.File + ": " + string.Join("; ", compiled.Diagnostics.Select(d => d.Message)));
        }
    }
}
