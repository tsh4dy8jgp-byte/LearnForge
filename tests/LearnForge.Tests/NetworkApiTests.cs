using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LearnForge.Api;
using LearnForge.Api.Contracts.Attempts;
using LearnForge.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LearnForge.Tests;

public sealed class NetworkApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string PackId = "data-engineering";
    private const string Stop = "a-load-you-can-rerun";
    private static readonly Dictionary<string, string> Right = new() { ["clean"] = "comma-safe", ["load"] = "merge", ["schedule"] = "data-date" };
    private static readonly Dictionary<string, string> Wrong = new() { ["clean"] = "comma-safe", ["load"] = "insert", ["schedule"] = "data-date" };

    private static Task<HttpResponseMessage> Run(HttpClient client, JsonElement attempt, int revision, Dictionary<string, string> slots, string? requestId = null) =>
        client.PostAsJsonAsync($"/api/me/attempts/{TestApi.Id(attempt)}/runs", new { revision, requestId = requestId ?? Guid.NewGuid().ToString(), questionId = "rerun-check", slots });

    private static Task<JsonElement> Open(HttpClient client) => TestApi.Start(client, "learn", PackId, null!, "crossCheck", Stop);

    private async Task<EvidenceRecord[]> Evidence(JsonElement attempt)
    {
        using var scope = factory.Services.CreateScope();
        var id = TestApi.Id(attempt);
        return await scope.ServiceProvider.GetRequiredService<AppDb>().Evidence.Where(e => e.AttemptId == id).OrderBy(e => e.Id).ToArrayAsync();
    }

    private static string State(JsonElement progress, string stop) =>
        progress.GetProperty("stops").EnumerateArray().Single(s => s.GetProperty("objectiveId").GetString() == stop).GetProperty("state").GetString()!;

    [Fact] public async Task The_catalog_carries_the_network_and_the_seeded_design()
    {
        var client = factory.CreateClient();
        var course = await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + PackId);
        Assert.Equal(12, course.GetProperty("network").GetProperty("lines").GetArrayLength());
        Assert.Equal("signage", course.GetProperty("design").GetProperty("type").GetString());
        Assert.Equal(12, course.GetProperty("design").GetProperty("map").GetProperty("lines").GetArrayLength());
        Assert.DoesNotContain("adds the same three orders", course.GetRawText());
        var cards = await client.GetFromJsonAsync<JsonElement>("/api/catalog");
        var card = cards.EnumerateArray().Single(c => c.GetProperty("id").GetString() == PackId);
        Assert.Equal(65, card.GetProperty("objectiveCount").GetInt32());
        Assert.Equal("DE", card.GetProperty("design").GetProperty("cover").GetProperty("mark").GetString());
    }

    [Fact] public async Task Routes_work_signed_out_and_refuse_planned_stops()
    {
        var client = factory.CreateClient();
        var route = await client.GetFromJsonAsync<JsonElement>($"/api/catalog/{PackId}/route?to=ship-a-platform");
        Assert.Equal(31, route.GetProperty("stops").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/catalog/{PackId}/route?to=aws-storage")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/catalog/{PackId}/route?to=nowhere")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/catalog/reasoning-foundations/route?to=sets")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/me/courses/{PackId}/route?to=filtering")).StatusCode);
    }

    [Fact] public async Task Reading_moves_a_learner_along_the_map()
    {
        // The bundled pack asks for evidence, so reading alone leaves its stop open.
        var client = await TestApi.Publisher(factory);
        (await TestApi.CompleteLesson(client, PackId, "filtering-overview")).EnsureSuccessStatusCode();
        Assert.Equal("open", State(await client.GetFromJsonAsync<JsonElement>("/api/me/courses/" + PackId), "filtering"));
        // In a reading course, finishing every lesson of a stop finishes the stop.
        var pack = await PublishMockPack(client);
        foreach (var lesson in pack.Lessons.Where(l => l.ObjectiveIds.Contains("filtering")))
            (await TestApi.CompleteLesson(client, pack.Id, lesson.Id)).EnsureSuccessStatusCode();
        var progress = await client.GetFromJsonAsync<JsonElement>("/api/me/courses/" + pack.Id);
        Assert.Equal("done", State(progress, "filtering"));
        Assert.Equal("open", State(progress, "joins-merges"));
        Assert.Equal("planned", State(progress, "gcp-warehouse"));
        Assert.Equal(65, progress.GetProperty("goal").GetProperty("objectiveCount").GetInt32());
        var route = await client.GetFromJsonAsync<JsonElement>($"/api/me/courses/{pack.Id}/route?to=joins-merges");
        Assert.Equal(1, route.GetProperty("stops").GetInt32());
    }

    [Fact] public async Task Three_wrong_runs_then_a_pass_leave_one_set_of_part_rows_and_one_whole_row()
    {
        var client = await TestApi.Account(factory);
        var attempt = await Open(client);
        foreach (var secret in new[] { "outcomes", "feedback\":{\"", "adds the same three orders", "matches" }) Assert.DoesNotContain(secret, attempt.GetRawText());
        for (var run = 0; run < 3; run++)
        {
            var body = await (await Run(client, attempt, run, Wrong)).Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.GetProperty("passed").GetBoolean());
            Assert.Equal((run + 1, run + 1), (body.GetProperty("run").GetInt32(), body.GetProperty("revision").GetInt32()));
            Assert.Equal(["right", "wrong", "wrong"], body.GetProperty("situations").EnumerateArray().Select(s => s.GetProperty("status").GetString()));
            Assert.DoesNotContain("Orders are matched by id", body.GetRawText());
        }
        var stops = await client.GetFromJsonAsync<JsonElement>("/api/me/courses/" + PackId);
        Assert.True(stops.GetProperty("stops").EnumerateArray().Single(s => s.GetProperty("objectiveId").GetString() == "joins-merges").GetProperty("detour").GetBoolean());

        Assert.True((await (await Run(client, attempt, 3, Right)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("passed").GetBoolean());
        var rows = await Evidence(attempt);
        Assert.Equal([("clean", true), ("load", false), ("schedule", true), ("", true)], rows.Select(r => (r.PartId, r.FullyCorrect)));
        Assert.Equal([null, null, null, 4], rows.Select(r => r.Runs));
        Assert.All(rows, r => Assert.Equal(EvidenceSource.CrossCheck, r.Source));
        Assert.Equal("rerun-check/load", rows[1].FamilyId);

        var after = await client.GetFromJsonAsync<JsonElement>("/api/me/courses/" + PackId);
        Assert.Equal("done", State(after, Stop));
        Assert.Equal("testedOut", State(after, "schedules"));
        Assert.Equal("open", State(after, "testing-code"));
        Assert.Contains("\"runs\": 4", await client.GetStringAsync("/api/me/export"));
        Assert.Equal(HttpStatusCode.Conflict, (await Run(client, attempt, 4, Right)).StatusCode);
    }

    [Fact] public async Task A_replayed_run_returns_the_same_body_and_adds_nothing()
    {
        var client = await TestApi.Account(factory);
        var attempt = await Open(client);
        var request = Guid.NewGuid().ToString();
        var first = await (await Run(client, attempt, 0, Wrong, request)).Content.ReadAsStringAsync();
        Assert.Equal(first, await (await Run(client, attempt, 0, Wrong, request)).Content.ReadAsStringAsync());
        Assert.Equal(3, (await Evidence(attempt)).Length);
        Assert.Equal(HttpStatusCode.Conflict, (await Run(client, attempt, 0, Right, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Run(client, attempt, 0, Right)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Run(client, attempt, 1, new() { ["load"] = "merge" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Run(client, attempt, 1, new(Right) { ["load"] = "nope" })).StatusCode);
        // An answer saved the ordinary way can't be passed off as a run, or checked for its key.
        var saved = Guid.NewGuid().ToString();
        var save = new { revision = 1, requestId = saved, questionId = "rerun-check", answer = new Answer([], Right), check = false };
        (await client.PutAsJsonAsync($"/api/me/attempts/{TestApi.Id(attempt)}/responses", save)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Run(client, attempt, 1, Right, saved)).StatusCode);
        var check = new { revision = 2, requestId = Guid.NewGuid().ToString(), questionId = "rerun-check", answer = new Answer([], Right), check = true };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/me/attempts/{TestApi.Id(attempt)}/responses", check)).StatusCode);
    }

    [Fact] public async Task Starting_a_cross_check_needs_learning_mode_and_a_stop_that_has_one()
    {
        var client = await TestApi.Account(factory);
        await Assert.ThrowsAsync<HttpRequestException>(() => TestApi.Start(client, "mock", PackId, null!, "crossCheck", Stop));
        await Assert.ThrowsAsync<HttpRequestException>(() => TestApi.Start(client, "learn", PackId, null!, "crossCheck", "filtering"));
        await Assert.ThrowsAsync<HttpRequestException>(() => TestApi.Start(client, "learn", PackId, null!, "crossCheck"));
        await Assert.ThrowsAsync<HttpRequestException>(() => TestApi.Start(client, "learn", PackId, null!));
    }

    // A pack with sessions as well as a network: the bundled one has no mocks.
    private static async Task<Pack> PublishMockPack(HttpClient publisher)
    {
        var data = TestApi.LoadPack(PackId);
        var bank = data.AvailableObjectives().Select(o => new Question("q-" + o.Id, "q-" + o.Id, QuestionKind.Single, "Pick", [o.Id],
            [new("a", "A"), new("b", "B")], [], 1, false, new(ScoringPolicy.Exact, ["a"]), "Because."));
        var pack = data with { Id = "net-" + Guid.NewGuid().ToString("N")[..8], Capabilities = new(true, true, true),
            Goal = CourseGoal.Completion, FlashcardDecks = null, Questions = [data.Questions[0], .. bank],
            // Activity blocks name the questions and cards that this pack leaves out.
            Lessons = data.Lessons.Select(l => l with { Blocks = l.Blocks.Where(b => b.QuestionId is null && b.CardId is null).ToArray() }).ToArray(),
            Blueprints = [new("short", "Short", 2, 10, AssessmentSize.Short, ["filtering", "joins-merges"], [])] };
        var response = await publisher.PostAsync("/api/authoring/publish", new StringContent(ContentEngine.ToSource(pack), System.Text.Encoding.UTF8, "application/json"));
        Assert.True(response.IsSuccessStatusCode, string.Join("; ", ContentEngine.Validate(pack).Select(d => d.Path + d.Message)));
        return pack;
    }

    [Fact] public async Task A_mock_can_start_while_a_cross_check_is_open_and_never_contains_one()
    {
        var client = await TestApi.Publisher(factory);
        var pack = await PublishMockPack(client);
        await TestApi.Start(client, "learn", pack.Id, null!, "crossCheck", Stop);
        var mock = await TestApi.Start(client, "mock", pack.Id);
        Assert.DoesNotContain("rerun-check", TestApi.QuestionIds(mock));
        await TestApi.Complete(client, mock, pack);
        Assert.Equal(["q-" + Stop], TestApi.QuestionIds(await TestApi.Start(client, "learn", pack.Id, focus: "objective", objectiveId: Stop)));
    }

    [Fact] public async Task Designs_publish_with_rising_revisions_and_a_broken_map_is_not_served()
    {
        var client = await TestApi.Publisher(factory);
        var pack = await PublishMockPack(client);
        var design = DesignEngine.Compile(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", PackId + ".design.json"))).Design! with { PackId = pack.Id };
        Task<HttpResponseMessage> Send(string action, CourseDesign d) =>
            client.PostAsync("/api/authoring/designs/" + action, new StringContent(Json.Write(d), System.Text.Encoding.UTF8, "application/json"));
        var before = await client.GetFromJsonAsync<JsonElement>("/api/me/courses/" + pack.Id);
        var bad = design with { Palette = new(design.Palette.Light with { Muted = "#797979" }) };
        Assert.Contains("LF120", await (await Send("validate", bad)).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("publish", bad)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("publish", design with { PackId = "not-installed" })).StatusCode);
        (await Send("publish", design)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Send("publish", design)).StatusCode);
        (await Send("publish", design with { Revision = design.Revision + 1, Corners = DesignCorners.Round })).EnsureSuccessStatusCode();
        var course = await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + pack.Id);
        Assert.Equal("round", course.GetProperty("design").GetProperty("corners").GetString());
        // The release did not change, so nothing release-scoped (readiness included) did either.
        Assert.Equal(before.GetProperty("version").GetString(), (await client.GetFromJsonAsync<JsonElement>("/api/me/courses/" + pack.Id)).GetProperty("version").GetString());

        // A later release without the network keeps the colours and loses the map.
        var plain = pack with { Version = "99.0.0", Network = new(pack.Network!.Lines.Where(l => l.Id != "aws").ToArray()),
            Objectives = pack.Objectives.Where(o => !o.Id.StartsWith("aws-")).ToArray() };
        (await client.PostAsync("/api/authoring/publish", new StringContent(ContentEngine.ToSource(plain), System.Text.Encoding.UTF8, "application/json"))).EnsureSuccessStatusCode();
        var served = (await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + pack.Id)).GetProperty("design");
        Assert.False(served.TryGetProperty("map", out _));
        Assert.Equal("signage", served.GetProperty("type").GetString());
        var learner = await TestApi.Account(factory);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.PostAsync("/api/authoring/designs/publish", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode);
    }

    private static CourseDesign DesignFor(Pack pack) =>
        DesignEngine.Compile(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", PackId + ".design.json"))).Design! with { PackId = pack.Id };

    private static Task<HttpResponseMessage> PublishDesign(HttpClient client, CourseDesign design) =>
        client.PostAsync("/api/authoring/designs/publish", new StringContent(Json.Write(design), System.Text.Encoding.UTF8, "application/json"));

    [Theory]
    [InlineData("""{ "format": "design/1", "fromANewerBuild": true }""")]
    [InlineData("not json")]
    public async Task A_stored_design_this_build_cannot_read_only_costs_its_own_pack_the_look(string stored)
    {
        var client = await TestApi.Publisher(factory);
        var pack = await PublishMockPack(client);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            db.Designs.Add(new() { PackId = pack.Id, Revision = 5, DesignJson = stored, Hash = "newer-build" });
            await db.SaveChangesAsync();
        }

        var cards = (await client.GetFromJsonAsync<JsonElement>("/api/catalog")).EnumerateArray().ToDictionary(c => c.GetProperty("id").GetString()!);
        Assert.Equal(JsonValueKind.Null, cards[pack.Id].GetProperty("design").ValueKind);
        Assert.Equal("signage", cards[PackId].GetProperty("design").GetProperty("type").GetString());
        var course = await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + pack.Id);
        Assert.Equal(JsonValueKind.Null, course.GetProperty("design").ValueKind);

        // The next revision replaces it.
        (await PublishDesign(client, DesignFor(pack) with { Revision = 6 })).EnsureSuccessStatusCode();
        Assert.Equal("signage", (await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + pack.Id)).GetProperty("design").GetProperty("type").GetString());
    }

    [Fact] public async Task A_design_revision_always_leaves_room_for_the_next_one()
    {
        var client = await TestApi.Publisher(factory);
        var design = DesignFor(await PublishMockPack(client));
        var refused = await PublishDesign(client, design with { Revision = int.MaxValue });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("from 1 to 1000", await refused.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await PublishDesign(client, design with { Revision = 1001 })).StatusCode);
        (await PublishDesign(client, design with { Revision = 1000 })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await PublishDesign(client, design with { Revision = 2001 })).StatusCode);
        (await PublishDesign(client, design with { Revision = 2000 })).EnsureSuccessStatusCode();
    }

    [Fact] public async Task Listings_install_a_design_with_the_pack_and_later_designs_alone()
    {
        var root = Directory.CreateTempSubdirectory("learnforge-design-").FullName;
        try
        {
            var id = "listed-" + Guid.NewGuid().ToString("N")[..8];
            var design = DesignEngine.Compile(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", PackId + ".design.json"))).Design! with { PackId = id };
            void Write(CourseDesign d, int touch)
            {
                File.WriteAllText(Path.Combine(root, "look.json"), Json.Write(d));
                File.SetLastWriteTimeUtc(Path.Combine(root, "look.json"), DateTime.UtcNow.AddSeconds(touch));
            }
            File.WriteAllText(Path.Combine(root, "pack.json"), ContentEngine.ToSource(TestApi.LoadPack(PackId) with { Id = id }));
            File.WriteAllText(Path.Combine(root, "index.json"), """
                { "listings": [
                  { "file": "pack.json", "publisher": "P", "category": "C", "status": "ga", "fromTheFuture": true },
                  { "file": "pack.json", "publisher": "P", "category": "C", "status": "ga", "design": "look.json" } ] }
                """);
            Write(design with { Corners = (DesignCorners)0, Palette = new(design.Palette.Light with { Ink = "#dddddd" }) }, 0);
            var client = await TestApi.Publisher(factory.WithWebHostBuilder(b => b.UseSetting("Marketplace:Directory", root)));
            Task<JsonElement> Listing() => client.GetFromJsonAsync<JsonElement>("/api/marketplace/" + id);
            Assert.Equal(JsonValueKind.Null, (await Listing()).GetProperty("design").ValueKind); // Refused design, listed pack.
            Write(design, 5);
            Assert.Equal("network", (await Listing()).GetProperty("design").GetProperty("view").GetString());
            (await client.PostAsync($"/api/marketplace/{id}/install", null)).EnsureSuccessStatusCode();
            Assert.Equal(JsonValueKind.Object, (await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + id)).GetProperty("design").ValueKind);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/marketplace/{id}/install", null)).StatusCode);
            Write(design with { Revision = design.Revision + 1, Corners = DesignCorners.Soft }, 10);
            Assert.Equal("updateAvailable", (await Listing()).GetProperty("state").GetString());
            (await client.PostAsync($"/api/marketplace/{id}/install", null)).EnsureSuccessStatusCode();
            Assert.Equal("soft", (await client.GetFromJsonAsync<JsonElement>("/api/catalog/" + id)).GetProperty("design").GetProperty("corners").GetString());
            // A revision that could never be followed is not offered, so the listing does not ask for an update that fails.
            Write(design with { Revision = int.MaxValue }, 15);
            Assert.Equal("installed", (await Listing()).GetProperty("state").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/marketplace/{id}/install", null)).StatusCode);
        }
        finally { Directory.Delete(root, true); }
    }
}
