using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Labs.Engine;
using Labs.Page;
using NUnit.Framework;

namespace Labs.Tests;

public class PageTests
{
    private const string Solution = """
        public static class Code
        {
            public static int One()
            {
                // lab:begin Step 1
                return 1;
                // lab:end
            }
        }
        """;
    private const string Checks = """
        using Labs.Checks;
        public static class Step1 { public static void Run() => Check.Equal(1, Code.One(), "one", "One"); }
        """;

    private TestKit kit = null!;
    private PageServer page = null!;
    private HttpClient client = null!;

    [SetUp]
    public async Task Open()
    {
        kit = new TestKit(Solution, Checks);
        page = await PageServer.Start(kit.Kit);
        client = new HttpClient { BaseAddress = page.Address };
    }

    [TearDown]
    public async Task Close()
    {
        client.Dispose();
        await page.DisposeAsync();
        kit.Dispose();
    }

    private async Task<(HttpStatusCode Status, string Text)> Send(HttpMethod method, string path, string? token = "right", string? origin = "own", string? host = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (token is not null) request.Headers.Add(PageGuard.TokenHeader, token == "right" ? page.Token : token);
        if (origin is not null) request.Headers.Add("Origin", origin == "own" ? page.Address.GetLeftPart(UriPartial.Authority) : origin);
        if (host is not null) request.Headers.Host = host;
        using var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public void It_listens_on_the_loopback_address_only() => Assert.That(page.Address.Host, Is.EqualTo("127.0.0.1"));

    [Test]
    public async Task The_token_is_needed_for_every_action_and_every_answer()
    {
        foreach (var (method, path) in new[] { (HttpMethod.Get, "/api/labs"), (HttpMethod.Get, "/api/labs/small"), (HttpMethod.Get, "/api/labs/small/saved"), (HttpMethod.Post, "/api/labs/small/start"),
            (HttpMethod.Post, "/api/labs/small/reset"), (HttpMethod.Post, "/api/labs/small/check"), (HttpMethod.Post, "/api/labs/small/hint"), (HttpMethod.Post, "/api/labs/small/reason") })
            foreach (var token in new[] { null, "", "wrong", page.Token[..^1], page.Token + "0" })
                Assert.That((await Send(method, path, token)).Status, Is.EqualTo(HttpStatusCode.Unauthorized), $"{method} {path} with {token ?? "no token"}");
        Assert.That(Directory.Exists(kit.Work), Is.False);
    }

    [Test]
    public async Task Each_start_has_another_token()
    {
        await using var second = await PageServer.Start(kit.Kit);
        Assert.That(second.Token, Is.Not.EqualTo(page.Token).And.Length.EqualTo(64));
    }

    [TestCase("evil.test")]
    [TestCase("127.0.0.1")]
    [TestCase("127.0.0.1.evil.test:80")]
    public async Task Another_host_name_is_refused_everywhere(string host)
    {
        Assert.That((await Send(HttpMethod.Get, "/", host: host)).Status, Is.EqualTo(HttpStatusCode.MisdirectedRequest));
        Assert.That((await Send(HttpMethod.Get, "/api/labs", host: host)).Status, Is.EqualTo(HttpStatusCode.MisdirectedRequest));
    }

    [TestCase("http://evil.test")]
    [TestCase("null")]
    [TestCase("https://127.0.0.1")]
    [TestCase(null)]
    public async Task A_change_from_another_page_is_refused_even_with_the_token(string? origin)
    {
        Assert.That((await Send(HttpMethod.Post, "/api/labs/small/start", origin: origin)).Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(Directory.Exists(kit.Work), Is.False);
    }

    [Test]
    public async Task Localhost_is_this_computer_too()
    {
        var own = $"localhost:{page.Address.Port}";
        Assert.That((await Send(HttpMethod.Post, "/api/labs/small/start", origin: "http://" + own, host: own)).Status, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("/check.cs")]
    [TestCase("/solution/Code.cs")]
    [TestCase("/..%2f..%2flabs%2fsmall%2fsolution%2fCode.cs")]
    [TestCase("/work/progress.json")]
    [TestCase("/api/labs/..%2f..%2fsrc")]
    [TestCase("/api/labs/%2e%2e")]
    [TestCase("/api/labs/small/solution")]
    public async Task Files_are_never_served(string path)
    {
        var (status, text) = await Send(HttpMethod.Get, path);
        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound).Or.EqualTo(HttpStatusCode.Conflict));
        Assert.That(text, Does.Not.Contain("return 1"));
    }

    [Test]
    public async Task The_page_forbids_foreign_scripts_and_frames()
    {
        using var response = await client.GetAsync("/");
        var policy = string.Join(";", response.Headers.GetValues("Content-Security-Policy"));
        Assert.That(policy, Does.Contain("default-src 'none'").And.Contain("frame-ancestors 'none'").And.Not.Contain("unsafe"));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain(page.Token));
        Assert.That(response.Headers.Contains("Access-Control-Allow-Origin"), Is.False);
    }

    [Test]
    public async Task The_page_and_the_command_line_give_the_same_result()
    {
        await Send(HttpMethod.Post, "/api/labs/small/start");
        foreach (var code in new[] { "public static class Code { public static int One() => 2; }", "public static class Code {", "public static class Code { public static int One() => 1; }" })
        {
            File.WriteAllText(kit.CodeFile, code);
            var expected = await new LabDesk(kit.Kit).Check(kit.Lab);
            var (_, text) = await Send(HttpMethod.Post, "/api/labs/small/check");
            var steps = JsonDocument.Parse(text).RootElement.GetProperty("result").GetProperty("steps").Deserialize<StepResult[]>(JsonSerializerOptions.Web)!;
            Assert.That(JsonSerializer.Serialize(steps), Is.EqualTo(JsonSerializer.Serialize(expected.Steps)));
        }
        Assert.That((await kit.Command("list")).Text, Does.Contain("done  small"));
    }

    [Test]
    public async Task A_save_is_noticed()
    {
        await Send(HttpMethod.Post, "/api/labs/small/start");
        var first = JsonDocument.Parse((await Send(HttpMethod.Get, "/api/labs/small/saved")).Text).RootElement.GetProperty("saved").GetString();
        var waiting = Send(HttpMethod.Get, "/api/labs/small/saved?seen=" + first);
        await Task.Delay(600);
        Assert.That(waiting.IsCompleted, Is.False);
        File.AppendAllText(kit.CodeFile, "// saved");
        Assert.That(await Task.WhenAny(waiting, Task.Delay(5000)), Is.SameAs(waiting));
        Assert.That((await waiting).Text, Does.Not.Contain(first!));
    }

    [Test]
    public async Task Reset_keeps_the_earlier_files()
    {
        await Send(HttpMethod.Post, "/api/labs/small/start");
        File.WriteAllText(kit.CodeFile, "mine");
        await Send(HttpMethod.Post, "/api/labs/small/reset");
        Assert.That(File.ReadAllText(kit.CodeFile), Does.Contain("TODO"));
        Assert.That(File.ReadAllText(Path.Combine(kit.Work + ".old", "Code.cs")), Is.EqualTo("mine"));
    }
}
