using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Labs.Engine;
using Labs.Page;
using NUnit.Framework;

namespace Labs.Tests;

public class ReasonTests
{
    private const string Solution = "public static class Code\n{\n    public static int One()\n    {\n        // lab:begin Step 1\n        return 1;\n        // lab:end\n    }\n}\n";
    private const string Right = "public static class Code { public static int One() => 1; }";
    private const string Checks = """
        using Labs.Checks;
        public static class Step1 { public static void Run() => Check.Equal(1, Code.One(), "one", "One"); }
        """;
    private TestKit kit = null!;

    [SetUp] public void Open() => kit = new TestKit(Solution, Checks, [TestKit.Step() with { Reason = new("Why is it one?", "Because of the contract.") }]);
    [TearDown] public void Close() => kit.Dispose();

    [Test]
    public async Task The_question_comes_only_after_the_step_passes()
    {
        await kit.Command("start", "small");
        Assert.That((await kit.Command("check")).Text, Does.Not.Contain("Why is it one?"));
        Assert.That((await kit.Command("why", "too early")).Code, Is.EqualTo(2));
        File.WriteAllText(kit.CodeFile, Right);
        Assert.That((await kit.Command("check")).Text, Does.Contain("Step 1 passes. Why is it one?").And.Not.Contain("the contract"));
    }

    [Test]
    public async Task A_sentence_is_saved_next_to_the_model_and_survives_a_fresh_start()
    {
        await kit.Command("start", "small");
        File.WriteAllText(kit.CodeFile, Right);
        await kit.Command("check");
        var (code, text) = await kit.Command("why", "small", "It", "has to be");
        Assert.That((code, text), Is.EqualTo((0, text)).And.Matches<(int, string)>(r => r.Item2.Contains("You:    It has to be") && r.Item2.Contains("Model:  Because of the contract.")));
        Assert.That((await kit.Command("check")).Text, Does.Not.Contain("Why is it one?"));
        await kit.Command("start", "small", "--again");
        Assert.That((await kit.Command("why")).Text, Does.Contain("It has to be"));
        Assert.That(File.ReadAllText(Path.Combine(kit.Kit.WorkFolder, "progress.json")), Does.Contain("It has to be"));
    }

    [Test]
    public async Task The_page_sends_the_model_only_together_with_a_sentence()
    {
        await kit.Command("start", "small");
        File.WriteAllText(kit.CodeFile, Right);
        await using var page = await PageServer.Start(kit.Kit);
        using var client = new HttpClient { BaseAddress = page.Address };
        client.DefaultRequestHeaders.Add(PageGuard.TokenHeader, page.Token);
        client.DefaultRequestHeaders.Add("Origin", page.Address.GetLeftPart(UriPartial.Authority));
        async Task<(HttpStatusCode, string)> Post(string path, object? body = null)
        {
            using var answer = await client.PostAsync(path, body is null ? null : JsonContent.Create(body));
            return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
        }

        var (_, checkedLab) = await Post("/api/labs/small/check");
        Assert.That(checkedLab, Does.Contain("Why is it one?").And.Not.Contain("the contract"));
        Assert.That((await Post("/api/labs/small/reason", new { step = 1, text = "  " })).Item1, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await Post("/api/labs/small/reason", new { step = 1, text = new string('x', LabDesk.MaxReason + 1) })).Item1, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await Post("/api/labs/small/reason", new { step = 7, text = "no such step" })).Item1, Is.EqualTo(HttpStatusCode.Conflict));
        var (status, saved) = await Post("/api/labs/small/reason", new { step = 1, text = "<b>by contract</b>" });
        Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
        var reason = JsonDocument.Parse(saved).RootElement.GetProperty("reasons")[0];
        Assert.That((reason.GetProperty("answer").GetString(), reason.GetProperty("model").GetString()), Is.EqualTo(("<b>by contract</b>", "Because of the contract.")));
    }
}
