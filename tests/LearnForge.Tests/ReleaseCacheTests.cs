using System.Net.Http.Json;
using System.Text.Json;
using LearnForge.Api;
using LearnForge.Api.Services.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LearnForge.Tests;

public class ReleaseCacheTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact] public async Task Publishing_an_older_version_preserves_the_active_release()
    {
        using var publisher = await TestApi.Publisher(factory);
        var newer = TestApi.LoadPack("reasoning-foundations") with { Id = "release-order", Version = "2.10.0" };
        var older = newer with { Version = "2.9.0" };
        (await publisher.PostAsJsonAsync("/api/authoring/publish", newer)).EnsureSuccessStatusCode();
        (await publisher.PostAsJsonAsync("/api/authoring/publish", older)).EnsureSuccessStatusCode();

        var catalog = await publisher.GetFromJsonAsync<JsonElement>("/api/catalog");
        var summary = catalog.EnumerateArray().Single(p => p.GetProperty("id").GetString() == newer.Id);
        var detail = await publisher.GetFromJsonAsync<JsonElement>($"/api/catalog/{newer.Id}");
        var progress = await publisher.GetFromJsonAsync<JsonElement>($"/api/me/courses/{newer.Id}");
        var attempt = await TestApi.Start(publisher, packId: newer.Id);

        foreach (var view in new[] { summary, detail, progress, attempt })
            Assert.Equal(newer.Version, view.GetProperty("version").GetString());
    }

    [Fact] public async Task The_latest_release_is_deserialized_once_and_reused()
    {
        var cache = factory.Services.GetRequiredService<ReleaseCache>();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var first = await cache.Latest(db, "reasoning-foundations");
        var second = await cache.Latest(db, "reasoning-foundations");
        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.Equal(first!.Pack.Lessons.Select(l => l.Id).Order(), first.LessonHashes.Keys.Order());
        Assert.Null(await cache.Latest(db, "missing-pack"));
        Assert.Contains(first.ReleaseId, await cache.LatestIds(db));
    }

    [Fact] public async Task Concurrent_misses_share_one_load()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var id = await db.Packs.Where(p => p.PackId == "evidence-lab").Select(p => p.Id).FirstAsync();
        using var cache = new ReleaseCache(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IConfiguration>());
        var views = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => cache.Get(id)));
        Assert.All(views, v => Assert.Same(views[0], v));
    }
}
