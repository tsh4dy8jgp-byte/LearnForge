using System.Net;
using System.Net.Http.Json;
using Labs.Checks;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

public static class Step1
{
    public static async Task Run()
    {
        await using var api = await ApiTests.StartClient();
        var ok = await api.Client.GetAsync("/price/1000?tier=gold");
        Check.Equal(HttpStatusCode.OK, ok.StatusCode, "status for valid integer route", "ApiTests.StartClient");
        var price = await ok.Content.ReadFromJsonAsync<PriceResponse>();
        Check.Equal(new PriceResponse(1000, 900), price, "JSON price body for gold tier", "ApiTests.StartClient");

        var bad = await api.Client.GetAsync("/price/tea");
        Check.Equal(HttpStatusCode.NotFound, bad.StatusCode, "status for non-integer route /price/tea", "ApiTests.StartClient: real ASP.NET routing constraint");
    }
}

public static class Step2
{
    private sealed class HalfOffRates : IRates
    {
        public int DiscountPercent(string tier) => tier == "gold" ? 50 : 0;
    }

    public static async Task Run()
    {
        await using var custom = await ApiTests.WithRates(new HalfOffRates());
        var price = await custom.Client.GetFromJsonAsync<PriceResponse>("/price/1000?tier=gold");
        Check.Equal(new PriceResponse(1000, 500), price, "custom DI IRates discount", "ApiTests.WithRates: register customRates in DI");

        await using var normal = await ApiTests.StartClient();
        var defaultPrice = await normal.Client.GetFromJsonAsync<PriceResponse>("/price/1000?tier=gold");
        Check.Equal(new PriceResponse(1000, 900), defaultPrice, "default host still uses DefaultRates", "ApiTests.WithRates: do not mutate static state");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var builder = ShopApp.CreateBuilder(ApiTests.UseTestAuth);
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        ShopApp.MapEndpoints(app);
        await app.StartAsync();
        await using var api = new TestApi(app, app.GetTestClient());

        var anon = await api.Client.GetAsync("/me");
        Check.Equal(HttpStatusCode.Unauthorized, anon.StatusCode, "anonymous request to /me", "TestAuthHandler: return NoResult when X-Test-User is absent");

        using var req = new HttpRequestMessage(HttpMethod.Get, "/me");
        req.Headers.Add(TestAuthHandler.UserHeader, "ana");
        req.Headers.Add(TestAuthHandler.RoleHeader, "admin");
        var auth = await api.Client.SendAsync(req);
        Check.Equal(HttpStatusCode.OK, auth.StatusCode, "authenticated request to /me", "TestAuthHandler: return Success ticket");
        var me = await auth.Content.ReadFromJsonAsync<MeResponse>();
        Check.Equal(new MeResponse("ana", "admin"), me, "claims mapped to /me response", "TestAuthHandler: set ClaimTypes.Name and ClaimTypes.Role");
    }
}

public static class Step4
{
    private sealed record CountResponse(int Count);

    public static async Task Run()
    {
        await using var first = await ApiTests.IsolatedApi();
        await using var second = await ApiTests.IsolatedApi();

        using var post = new HttpRequestMessage(HttpMethod.Post, "/notes")
        {
            Content = JsonContent.Create(new NoteRequest("secret"))
        };
        post.Headers.Add(TestAuthHandler.UserHeader, "ana");
        var created = await first.Client.SendAsync(post);
        Check.Equal(HttpStatusCode.Created, created.StatusCode, "creating note in first server", "ApiTests.IsolatedApi: enable TestAuthHandler");

        var firstCount = await first.Client.GetFromJsonAsync<CountResponse>("/notes");
        var secondCount = await second.Client.GetFromJsonAsync<CountResponse>("/notes");
        Check.Equal(1, firstCount?.Count, "note count in first server", "ApiTests.IsolatedApi");
        Check.Equal(0, secondCount?.Count, "note count in second isolated server", "ApiTests.IsolatedApi: create a fresh NoteDb per server instance");
    }
}

public static class Step5
{
    public static async Task Run()
    {
        await using var api = await ApiTests.IsolatedApi();
        using var post = new HttpRequestMessage(HttpMethod.Post, "/notes")
        {
            Content = JsonContent.Create(new NoteRequest("private"))
        };
        post.Headers.Add(TestAuthHandler.UserHeader, "ana");
        var created = await api.Client.SendAsync(post);
        var note = await created.Content.ReadFromJsonAsync<NoteItem>();
        Check.That(note is not null, "note created", "null", "Step5 setup");

        var report = await ApiTests.AccessMatrix(api.Client, note!.Id);
        Check.Equal(new AccessReport(200, 403, 401), report, "access matrix (owner, stranger, anonymous)", "ApiTests.AccessMatrix: send separate HttpRequestMessage per caller");
        Check.That(!api.Client.DefaultRequestHeaders.Contains(TestAuthHandler.UserHeader),
            "no X-Test-User left in DefaultRequestHeaders",
            "header leaked into DefaultRequestHeaders",
            "ApiTests.AccessMatrix: use per-request headers only");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.Zero));
        await using var api = await ApiTests.WithClock(clock);

        var created = await api.Client.PostAsync("/quotes", null);
        Check.Equal(HttpStatusCode.Created, created.StatusCode, "quote created", "ApiTests.WithClock");

        var fresh = await api.Client.GetAsync("/quotes/q-1");
        Check.Equal(HttpStatusCode.OK, fresh.StatusCode, "quote status before expiry", "ApiTests.WithClock");

        clock.Advance(TimeSpan.FromMinutes(6));
        var expired = await api.Client.GetAsync("/quotes/q-1");
        Check.Equal(HttpStatusCode.Gone, expired.StatusCode, "quote status after advancing FakeTimeProvider 6 minutes", "ApiTests.WithClock: register clock as TimeProvider");
    }
}

public static class Step7
{
    private sealed class ScopedRepo;
    private sealed class SingletonConsumer(ScopedRepo repo)
    {
        public ScopedRepo Repo { get; } = repo;
    }
    private sealed class GoodSingleton;
    private sealed class GoodSingletonConsumer(GoodSingleton dep)
    {
        public GoodSingleton Dep { get; } = dep;
    }
    private sealed class ScopedConsumer(ScopedRepo repo)
    {
        public ScopedRepo Repo { get; } = repo;
    }

    public static void Run()
    {
        Check.Equal(
            true,
            DiVerifier.HasCaptiveDependency(services =>
            {
                services.AddScoped<ScopedRepo>();
                services.AddSingleton<SingletonConsumer>();
            }),
            "singleton depending on scoped service is detected",
            "DiVerifier.HasCaptiveDependency: set ValidateScopes = true and ValidateOnBuild = true");

        Check.Equal(
            false,
            DiVerifier.HasCaptiveDependency(services =>
            {
                services.AddSingleton<GoodSingleton>();
                services.AddSingleton<GoodSingletonConsumer>();
            }),
            "singleton depending on singleton is valid",
            "DiVerifier.HasCaptiveDependency");

        Check.Equal(
            false,
            DiVerifier.HasCaptiveDependency(services =>
            {
                services.AddScoped<ScopedRepo>();
                services.AddScoped<ScopedConsumer>();
            }),
            "scoped depending on scoped is valid",
            "DiVerifier.HasCaptiveDependency");
    }
}
