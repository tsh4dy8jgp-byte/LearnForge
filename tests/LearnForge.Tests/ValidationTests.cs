using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LearnForge.Tests;

public class ValidationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static string[] Fields(JsonElement problem) => problem.GetProperty("errors").EnumerateObject().Select(p => p.Name).ToArray();

    [Fact] public async Task Invalid_registration_returns_field_errors()
    {
        var client = factory.CreateClient(new() { HandleCookies = true });
        await TestApi.Token(client);
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = "learner@example.test", password = "short", displayName = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var fields = Fields(await response.Content.ReadFromJsonAsync<JsonElement>());
        Assert.Contains(fields, f => f.Equals("Password", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fields, f => f.Equals("DisplayName", StringComparison.OrdinalIgnoreCase));
    }

    [Fact] public async Task Oversized_start_requests_are_rejected_before_the_handler()
    {
        var client = await TestApi.Account(factory);
        var response = await client.PostAsJsonAsync("/api/me/attempts", new { packId = new string('x', 101), blueprintId = "short", mode = "mock", requestId = Guid.NewGuid().ToString() });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(Fields(await response.Content.ReadFromJsonAsync<JsonElement>()), f => f.Equals("PackId", StringComparison.OrdinalIgnoreCase));
    }

    [Fact] public async Task Undefined_enrollment_status_is_rejected()
    {
        var client = await TestApi.Account(factory);
        var response = await client.PutAsJsonAsync("/api/me/enrollments/reasoning-foundations", new { status = 7 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(Grader.MaxResponseEntries, true)]
    [InlineData(Grader.MaxResponseEntries + 1, false)]
    public void Sequence_keys_must_fit_the_response_limit(int count, bool supported)
    {
        var pack = CoreTests.Demo();
        var original = pack.Questions.First(q => q.Kind == QuestionKind.Sequence);
        var options = Enumerable.Range(1, count).Select(i => new Option($"item-{i}", $"Item {i}")).ToArray();
        var question = original with { Options = options, Grading = original.Grading with { Correct = options.Select(o => o.Id).ToArray() } };
        var revised = pack with { Questions = pack.Questions.Select(q => q.Id == question.Id ? question : q).ToArray() };

        Assert.Equal(supported, ContentEngine.Compile(Json.Write(revised)).Success);
        Assert.Equal(supported, Grader.Validate(question, new(question.Grading.Correct, [])) is null);
    }
}
