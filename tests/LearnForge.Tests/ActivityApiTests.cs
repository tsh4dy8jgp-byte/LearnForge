using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LearnForge.Api;
using LearnForge.Api.Services.Learning;
using LearnForge.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LearnForge.Tests;

public sealed class ActivityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string PackId = "activity-sampler";
    private const string Lesson = $"/api/me/courses/{PackId}/lessons/test-the-edges";
    private const string Card = "testing/two-cases/forward";

    private static Task<HttpResponseMessage> Answer(HttpClient client, object answer, string? requestId = null, string questionId = "pick-the-pair", string version = "1.0.0") =>
        client.PostAsJsonAsync(Lesson + "/answers", new { requestId = requestId ?? Guid.NewGuid().ToString(), version, questionId, answer });
    private static object Pick(string option, string? confidence = null) => new { selected = new[] { option }, slots = new { }, confidence };
    private static Task<HttpResponseMessage> Recall(HttpClient client, string rating, string? requestId = null, string unitId = Card) =>
        client.PostAsJsonAsync($"/api/me/courses/{PackId}/flashcards/recall", new { requestId = requestId ?? Guid.NewGuid().ToString(), unitId, rating });

    private async Task<T> Database<T>(Func<AppDb, Task<T>> read)
    {
        using var scope = factory.Services.CreateScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDb>());
    }

    [Fact] public async Task Lesson_questions_need_an_account_and_carry_no_key()
    {
        var visitor = factory.CreateClient();
        Assert.DoesNotContain("9 and 10", await visitor.GetStringAsync("/api/catalog/" + PackId));
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Lesson + "/activities")).StatusCode);
        var client = await TestApi.Account(factory);
        var text = await client.GetStringAsync(Lesson + "/activities");
        Assert.Contains("9 and 10", text);
        foreach (var secret in new[] { "explanation", "correct", "faults\"", "too young" }) Assert.DoesNotContain(secret, text);
        Assert.Equal(text, await client.GetStringAsync(Lesson + "/activities"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/me/courses/{PackId}/lessons/nowhere/activities")).StatusCode);
    }

    [Fact] public async Task Only_the_first_try_is_evidence_and_no_try_reaches_history()
    {
        var client = await TestApi.Account(factory);
        var requestId = Guid.NewGuid().ToString();
        var first = await (await Answer(client, Pick("b", "certain"), requestId)).Content.ReadAsStringAsync();
        var replay = await (await Answer(client, Pick("b", "certain"), requestId)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.Conflict, (await Answer(client, Pick("a"), requestId)).StatusCode);
        var result = JsonDocument.Parse(first).RootElement;
        foreach (var field in new[] { "attemptId", "answer", "grade", "counted" })
            Assert.Equal(result.GetProperty(field).GetRawText(), replay.GetProperty(field).GetRawText());
        Assert.True(result.GetProperty("counted").GetBoolean());
        Assert.False(result.GetProperty("grade").GetProperty("fullyCorrect").GetBoolean());

        var second = await (await Answer(client, Pick("a"))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(second.GetProperty("counted").GetBoolean());
        Assert.True(second.GetProperty("grade").GetProperty("fullyCorrect").GetBoolean());
        var activities = await client.GetFromJsonAsync<JsonElement>(Lesson + "/activities");
        Assert.Equal("a", activities.GetProperty("results").GetProperty("pick-the-pair").GetProperty("answer").GetProperty("selected")[0].GetString());

        Assert.Equal(0, (await client.GetFromJsonAsync<JsonElement>("/api/me/attempts")).GetArrayLength());
        var dashboard = await client.GetFromJsonAsync<JsonElement>("/api/me/dashboard");
        Assert.Equal(0, dashboard.GetProperty("recentAttempts").GetArrayLength());
        Assert.DoesNotContain("inline", dashboard.GetRawText());

        var export = await client.GetFromJsonAsync<JsonElement>("/api/me/export");
        var evidence = export.GetProperty("evidence").EnumerateArray().Single();
        Assert.Equal(("inline", "certain"), (evidence.GetProperty("source").GetString(), evidence.GetProperty("confidence").GetString()));
        // The repeat has no evidence on purpose, so a restart must not add any.
        Assert.Equal(0, await Database(db => EvidenceBackfill.PendingAsync(db)));
    }

    [Fact] public async Task Bad_lesson_answers_are_refused()
    {
        var client = await TestApi.Account(factory);
        Assert.Equal(HttpStatusCode.BadRequest, (await Answer(client, new { selected = Array.Empty<string>(), slots = new { }, confidence = "certain" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Answer(client, Pick("a"), questionId: "write-ten")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Answer(client, Pick("a"), version: "0.9.0")).StatusCode);
        var start = await client.PostAsJsonAsync("/api/me/attempts", new { packId = PackId, blueprintId = "practice", mode = "inline", requestId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, start.StatusCode);
    }

    [Fact] public async Task A_lesson_answer_never_holds_the_active_session()
    {
        var client = await TestApi.Account(factory);
        await TestApi.Start(client, "learn", PackId, "practice");
        (await Answer(client, Pick("a"))).EnsureSuccessStatusCode();
        (await Answer(client, new { selected = Array.Empty<string>(), slots = new { }, cases = new[] { new { input = "17", expected = "Refused" } } }, questionId: "age-lab")).EnsureSuccessStatusCode();
    }

    [Fact] public async Task Recall_uses_the_review_schedule_and_shows_the_server_date()
    {
        var client = await TestApi.Account(factory);
        var requestId = Guid.NewGuid().ToString();
        var before = DateTime.UtcNow;
        var first = await Recall(client, "good", requestId);
        var body = await first.Content.ReadAsStringAsync();
        var due = JsonDocument.Parse(body).RootElement.GetProperty("dueAt").GetDateTime();
        Assert.InRange(due, before.AddDays(1).AddMinutes(-1), DateTime.UtcNow.AddDays(1).AddMinutes(1));
        // PostgreSQL stores microseconds, so a stored date can differ from the first reply in its last digit.
        var close = TimeSpan.FromMilliseconds(1);
        Assert.Equal(due, (await (await Recall(client, "good", requestId)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("dueAt").GetDateTime(), close);
        Assert.Equal(HttpStatusCode.Conflict, (await Recall(client, "easy", requestId)).StatusCode);
        // Not due again until tomorrow, so rating it twice cannot push it further away.
        Assert.Equal(HttpStatusCode.Conflict, (await Recall(client, "easy")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Recall(client, "good", unitId: "testing/nowhere/forward")).StatusCode);
        var activities = await client.GetFromJsonAsync<JsonElement>(Lesson + "/activities");
        Assert.Equal(due, activities.GetProperty("cards").EnumerateArray().Single().GetProperty("dueAt").GetDateTime(), close);
        var summary = await client.GetFromJsonAsync<JsonElement>($"/api/me/courses/{PackId}/flashcards/");
        Assert.Equal((1, JsonValueKind.Null), (summary.GetProperty("introduced").GetInt32(), summary.GetProperty("activeSessionId").ValueKind));
        (await client.GetAsync("/api/me/export")).EnsureSuccessStatusCode();
    }

    [Fact] public async Task Labs_and_writing_run_in_a_session_and_confidence_reaches_the_results()
    {
        var client = await TestApi.Account(factory);
        var attempt = await TestApi.Start(client, "learn", PackId, "practice");
        Assert.DoesNotContain("faults\"", attempt.GetRawText());
        var pack = TestApi.LoadPack(PackId);
        var revision = 0;
        foreach (var id in TestApi.QuestionIds(attempt))
        {
            var q = pack.Questions.Single(q => q.Id == id);
            var answer = q.Lab is { } lab ? new Answer([], [], Confidence: Confidence.Certain, Cases: CaseLabGrader.Solve(lab))
                : new Answer([], [], Confidence: Confidence.Guessing, Strokes: [[new(10, 10), new(20, 20)]]);
            var saved = await client.PutAsJsonAsync($"/api/me/attempts/{TestApi.Id(attempt)}/responses",
                JsonSerializer.SerializeToElement(new { revision = revision++, requestId = Guid.NewGuid().ToString(), questionId = id, answer, check = false }, Json.Options));
            saved.EnsureSuccessStatusCode();
        }
        var done = await (await client.PostAsJsonAsync($"/api/me/attempts/{TestApi.Id(attempt)}/submit", new { revision })).Content.ReadFromJsonAsync<JsonElement>();
        var bands = done.GetProperty("summary").GetProperty("confidence").EnumerateArray()
            .Select(b => (b.GetProperty("confidence").GetString(), b.GetProperty("answered").GetInt32(), b.GetProperty("correct").GetInt32())).ToArray();
        Assert.Equal([("certain", 1, 1), ("guessing", 2, 0)], bands);
        Assert.Contains("details", done.GetProperty("results").GetRawText());
        var stored = await Database(db => db.Evidence.Where(e => e.AttemptId == TestApi.Id(attempt)).Select(e => e.Confidence).ToArrayAsync());
        Assert.Equal(3, stored.Length);
        Assert.DoesNotContain(null, stored);
    }

    [Fact] public async Task An_answer_saved_without_confidence_still_replays()
    {
        var client = await TestApi.Account(factory);
        var attempt = await TestApi.Start(client);
        var body = new { revision = 0, requestId = Guid.NewGuid().ToString(), questionId = TestApi.QuestionIds(attempt)[0], answer = TestApi.Correct(CoreTests.Demo(), TestApi.QuestionIds(attempt)[0]), check = false };
        var url = $"/api/me/attempts/{TestApi.Id(attempt)}/responses";
        (await client.PutAsJsonAsync(url, body)).EnsureSuccessStatusCode();
        var payload = await Database(db => db.Responses.Where(r => r.AttemptId == TestApi.Id(attempt)).Select(r => r.Payload).SingleAsync());
        Assert.DoesNotContain("confidence", payload);
        (await client.PutAsJsonAsync(url, body)).EnsureSuccessStatusCode();
    }
}
