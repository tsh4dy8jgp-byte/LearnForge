using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LearnForge.Api;
using LearnForge.Api.Services.Content;
using LearnForge.Core;
using Microsoft.EntityFrameworkCore;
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
        Assert.Contains(first, await cache.Latest(db));
    }

    [Fact] public async Task Concurrent_misses_share_one_load()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var id = await db.Packs.Where(p => p.PackId == "evidence-lab").Select(p => p.Id).FirstAsync();
        using var cache = ActivatorUtilities.CreateInstance<ReleaseCache>(factory.Services);
        var views = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => cache.Get(id)));
        Assert.All(views, v => Assert.Same(views[0], v));
    }

    private const string Unreadable = """{ "fromANewerBuild": true }""";

    // Writes the row directly, as a newer build sharing this database would.
    private async Task<string> Store(string packId, string version, string content)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var release = new PackRelease { PackId = packId, Version = version, ContentJson = content, Hash = "newer-build" };
        db.Packs.Add(release);
        await db.SaveChangesAsync();
        return release.Id;
    }

    private static async Task<HttpResponseMessage> Publish(HttpClient publisher, Pack pack) => await publisher.PostAsJsonAsync("/api/authoring/publish", pack);

    [Theory]
    [InlineData("2.0.0", Unreadable)]
    [InlineData("2.0.0", "not json")]
    [InlineData("2.0.0-beta", Unreadable)]
    public async Task An_unreadable_release_falls_back_to_the_newest_version_this_build_can_read(string version, string content)
    {
        using var publisher = await TestApi.Publisher(factory);
        var pack = TestApi.LoadPack("reasoning-foundations") with { Id = "fallback-" + Guid.NewGuid().ToString("N")[..8] };
        (await Publish(publisher, pack with { Version = "1.0.0" })).EnsureSuccessStatusCode();
        (await Publish(publisher, pack with { Version = "1.1.0" })).EnsureSuccessStatusCode();
        await Store(pack.Id, version, content);

        var attempt = await TestApi.Start(publisher, packId: pack.Id); // Also enrols the learner, so the dashboard loads the course.
        var catalog = (await publisher.GetFromJsonAsync<JsonElement>("/api/catalog")).EnumerateArray().ToArray();
        var summary = catalog.Single(p => p.GetProperty("id").GetString() == pack.Id);
        var detail = await publisher.GetFromJsonAsync<JsonElement>($"/api/catalog/{pack.Id}");
        var dashboard = await publisher.GetFromJsonAsync<JsonElement>("/api/me/dashboard");
        var course = dashboard.GetProperty("courses").EnumerateArray().Single(c => c.GetProperty("packId").GetString() == pack.Id);

        foreach (var view in new[] { attempt, summary, detail, course }) Assert.Equal("1.1.0", view.GetProperty("version").GetString());
        Assert.Contains(catalog, p => p.GetProperty("id").GetString() == "evidence-lab");
        Assert.Equal(HttpStatusCode.OK, (await publisher.GetAsync("/api/me/export")).StatusCode);
    }

    [Fact] public async Task A_pack_without_a_readable_release_is_treated_as_not_installed()
    {
        using var learner = await TestApi.Account(factory);
        var id = "unreadable-" + Guid.NewGuid().ToString("N")[..8];
        await Store(id, "1.0.0", Unreadable);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var user = await learner.GetFromJsonAsync<JsonElement>("/api/auth/me");
            db.Enrollments.Add(new() { UserId = user.GetProperty("id").GetString()!, PackId = id });
            await db.SaveChangesAsync();
        }

        var catalog = await learner.GetFromJsonAsync<JsonElement>("/api/catalog");
        Assert.DoesNotContain(catalog.EnumerateArray(), p => p.GetProperty("id").GetString() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync("/api/catalog/" + id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync($"/api/catalog/{id}/flashcards/exports?version=1.0.0")).StatusCode);
        Assert.Empty((await learner.GetFromJsonAsync<JsonElement>("/api/me/dashboard")).GetProperty("courses").EnumerateArray());
    }

    [Fact] public async Task An_unreadable_release_is_parsed_once_rather_than_on_every_request()
    {
        var cache = factory.Services.GetRequiredService<ReleaseCache>();
        var id = await Store("parsed-once", "1.0.0", Unreadable);
        var first = cache.Get(id);
        Assert.Null(await first);
        Assert.Same(first, cache.Get(id));
    }

    [Fact] public async Task A_version_always_leaves_room_for_the_next_one()
    {
        using var publisher = await TestApi.Publisher(factory);
        var pack = TestApi.LoadPack("reasoning-foundations") with { Id = "version-room" };
        var refused = await Publish(publisher, pack with { Version = "2147483647.0.0" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("major version up to 10000", await refused.Content.ReadAsStringAsync());
        (await Publish(publisher, pack with { Version = "2026.12.27" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Publish(publisher, pack with { Version = "12027.0.0" })).StatusCode);
        (await Publish(publisher, pack with { Version = "12026.0.0" })).EnsureSuccessStatusCode();
        (await Publish(publisher, pack with { Version = "1.0.0" })).EnsureSuccessStatusCode(); // Older versions never become live.
        Assert.Equal("12026.0.0", (await publisher.GetFromJsonAsync<JsonElement>("/api/catalog/version-room")).GetProperty("version").GetString());
    }
}
