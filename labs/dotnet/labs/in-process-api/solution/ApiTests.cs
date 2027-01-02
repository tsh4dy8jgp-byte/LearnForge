using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

public static class ApiTests
{
    /// <summary>Starts the shop API in memory via UseTestServer() with zero TCP ports and returns the TestApi wrapper.</summary>
    public static async Task<TestApi> StartClient()
    {
        // lab:begin Step 1: attach UseTestServer(), map ShopApp endpoints, start app, and return TestApi.
        var builder = ShopApp.CreateBuilder();
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        ShopApp.MapEndpoints(app);
        await app.StartAsync();
        return new TestApi(app, app.GetTestClient());
        // lab:end
    }

    /// <summary>Starts the shop API in memory with IRates overridden in DI by customRates.</summary>
    public static async Task<TestApi> WithRates(IRates customRates)
    {
        // lab:begin Step 2: override IRates through DI without changing production endpoint code.
        var builder = ShopApp.CreateBuilder(services =>
        {
            services.AddSingleton(customRates);
        });
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        ShopApp.MapEndpoints(app);
        await app.StartAsync();
        return new TestApi(app, app.GetTestClient());
        // lab:end
    }

    /// <summary>Starts an authenticated shop API with its own isolated in-memory SQLite NoteDb instance.</summary>
    public static async Task<TestApi> IsolatedApi()
    {
        // lab:begin Step 4: give every test server instance its own fresh NoteDb and enable TestAuthHandler.
        var builder = ShopApp.CreateBuilder(services =>
        {
            services.AddSingleton(_ => new NoteDb());
            UseTestAuth(services);
        });
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        ShopApp.MapEndpoints(app);
        await app.StartAsync();
        return new TestApi(app, app.GetTestClient());
        // lab:end
    }

    /// <summary>
    /// Calls GET /notes/{noteId} using separate HttpRequestMessage instances for owner ("ana"),
    /// stranger ("bob"), and anonymous (no X-Test-User header), returning all three status codes.
    /// </summary>
    public static async Task<AccessReport> AccessMatrix(HttpClient client, int noteId)
    {
        // lab:begin Step 5: send owner, stranger, and anonymous requests without leaking headers across calls.
        async Task<int> StatusFor(string? user)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"/notes/{noteId}");
            if (user is not null)
                req.Headers.Add(TestAuthHandler.UserHeader, user);
            using var resp = await client.SendAsync(req);
            return (int)resp.StatusCode;
        }

        var owner = await StatusFor("ana");
        var stranger = await StatusFor("bob");
        var anonymous = await StatusFor(null);
        return new AccessReport(owner, stranger, anonymous);
        // lab:end
    }

    /// <summary>Starts the shop API in memory with TimeProvider replaced by clock.</summary>
    public static async Task<TestApi> WithClock(FakeTimeProvider clock)
    {
        // lab:begin Step 6: register FakeTimeProvider as the TimeProvider singleton in DI.
        var builder = ShopApp.CreateBuilder(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
        });
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        ShopApp.MapEndpoints(app);
        await app.StartAsync();
        return new TestApi(app, app.GetTestClient());
        // lab:end
    }

    public static void UseTestAuth(IServiceCollection services)
    {
        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.Scheme;
                options.DefaultChallengeScheme = TestAuthHandler.Scheme;
                options.DefaultForbidScheme = TestAuthHandler.Scheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.Scheme, _ => { });
    }
}
