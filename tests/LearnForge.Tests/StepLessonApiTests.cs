using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LearnForge.Tests;

public sealed class StepLessonApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string PackId = "microsoft-foundry";
    private const string Lessons = $"/api/me/courses/{PackId}/lessons/ask-before-acting";
    private static readonly Pack Foundry = TestApi.LoadPack(PackId);
    private static readonly Question Build = Foundry.Questions.Single(q => q.Id == "aa-build");

    private static async Task<JsonElement> Answer(HttpClient client, string part, string questionId, params string[] selected)
    {
        var response = await client.PostAsJsonAsync($"{Lessons}-{part}/answers",
            new { requestId = Guid.NewGuid(), version = Foundry.Version, questionId, answer = new { selected, slots = new { } } });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact] public async Task Walk_predictions_are_graded_on_the_server_and_leave_no_evidence()
    {
        var visitor = factory.CreateClient();
        var catalog = await visitor.GetStringAsync("/api/catalog/" + PackId);
        Assert.Contains("aa-next-same", catalog);
        Assert.DoesNotContain("What will the desk do on this line?", catalog);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Lessons + "-walk/activities")).StatusCode);

        var client = await TestApi.Account(factory);
        var activities = await client.GetStringAsync(Lessons + "-walk/activities");
        Assert.Contains("What will the desk do on this line?", activities);
        foreach (var secret in new[] { "explanation", "\"correct\"", "The key is on the list, so the two lines that pay" }) Assert.DoesNotContain(secret, activities);

        var guess = Foundry.Questions.Single(q => q.Id == "aa-next-same");
        var right = await Answer(client, "walk", guess.Id, guess.Grading.Correct);
        Assert.True(right.GetProperty("grade").GetProperty("fullyCorrect").GetBoolean());
        Assert.False(right.GetProperty("counted").GetBoolean());
        var export = await client.GetFromJsonAsync<JsonElement>("/api/me/export");
        Assert.Equal(0, export.GetProperty("evidence").GetArrayLength());
    }

    [Fact] public async Task A_wrong_order_shows_its_first_mistake_and_keeps_the_rest_to_itself()
    {
        var client = await TestApi.Account(factory);
        var activities = await client.GetStringAsync(Lessons + "-build/activities");
        Assert.Contains("def pay_refund", activities);
        Assert.DoesNotContain("It pays before it looks", activities);

        var key = Build.Grading.Correct;
        var wrong = await Answer(client, "build", Build.Id, key[0], key[2], key[1], key[3], key[4]);
        var grade = wrong.GetProperty("grade");
        Assert.Equal((0, ""), (grade.GetProperty("correct").GetArrayLength(), grade.GetProperty("explanation").GetString()));
        Assert.Equal(["key = (booking, reason)", "It pays before it looks"], grade.GetProperty("details").EnumerateArray().Select(d => d.GetProperty("title").GetString()!));
        // Reloading the lesson shows the same verdict, without the order.
        var again = await client.GetFromJsonAsync<JsonElement>(Lessons + "-build/activities");
        Assert.Equal(0, again.GetProperty("results").GetProperty(Build.Id).GetProperty("grade").GetProperty("correct").GetArrayLength());

        var solved = (await Answer(client, "build", Build.Id, key)).GetProperty("grade");
        Assert.True(solved.GetProperty("fullyCorrect").GetBoolean());
        Assert.Equal(key, solved.GetProperty("correct").EnumerateArray().Select(id => id.GetString()!));
    }

    [Fact] public async Task Stop_practice_never_asks_a_prediction()
    {
        var client = await TestApi.Account(factory);
        var response = await client.PostAsJsonAsync("/api/me/attempts", new { packId = PackId, blueprintId = "whole-desk", mode = "learn", focus = "objective", objectiveId = "ask-before-acting", requestId = Guid.NewGuid() });
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync();
        Assert.Contains("aa-twice", text);
        Assert.DoesNotContain("aa-next", text);
    }
}
