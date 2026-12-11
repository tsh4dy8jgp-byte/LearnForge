using System.Net;
using System.Net.Http.Json;
using LearnForge.Api.Contracts.Plugins;
using LearnForge.Api.Contracts.Content;
using LearnForge.Api.Services.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LearnForge.Tests;

public class PluginApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("github", "https://api.github.com/user/repos", "owner/repo")]
    [InlineData("gitlab", "https://gitlab.com/api/v4/projects", "group/project")]
    [InlineData("azure-foundry", "https://account.services.ai.azure.com/api/projects/demo/agents/tutor", "tutor")]
    public async Task Verified_connections_are_private_and_removable(string id, string target, string resource)
    {
        const string token = "test-token";
        const string endpoint = "https://account.services.ai.azure.com/api/projects/demo";
        using var handler = new ProviderHandler(id, target, token);
        using var app = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddHttpClient<PluginProvider>().ConfigurePrimaryHttpMessageHandler(() => handler)));
        using var owner = await TestApi.Account(app);
        using var other = await TestApi.Account(app);
        var path = "/api/plugins/" + id;
        var request = new PluginConnectionRequest(token, id == "azure-foundry" ? endpoint : null, id == "azure-foundry" ? resource : null);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(path + "/connection", request)).StatusCode);
        var listing = await owner.GetStringAsync("/api/plugins");
        Assert.DoesNotContain(token, listing);
        Assert.True((await owner.GetFromJsonAsync<PluginListing[]>("/api/plugins"))!.Single(x => x.Id == id).Connected);
        Assert.False((await other.GetFromJsonAsync<PluginListing[]>("/api/plugins"))!.Single(x => x.Id == id).Connected);
        Assert.Equal(HttpStatusCode.Conflict, (await other.GetAsync(path + "/resources")).StatusCode);
        Assert.Equal(resource, Assert.Single((await owner.GetFromJsonAsync<PluginResources>(path + "/resources"))!.Names));
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(path + "/connection")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.GetAsync(path + "/resources")).StatusCode);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task Invalid_targets_and_planned_plugins_cannot_connect()
    {
        using var owner = await TestApi.Account(factory);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync("/api/plugins/azure-foundry/connection",
            new PluginConnectionRequest("test-token", "https://account.services.ai.azure.com.example.com/api/projects/demo", "tutor"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.PutAsJsonAsync("/api/plugins/amazon-bedrock/connection",
            new PluginConnectionRequest("test-token"))).StatusCode);
    }

    [Fact]
    public async Task Publishers_preview_and_save_a_private_commit_pinned_draft()
    {
        using var handler = new ImportHandler(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", "reasoning-foundations.json")));
        using var app = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddHttpClient<PluginProvider>().ConfigurePrimaryHttpMessageHandler(() => handler)));
        using var publisher = await TestApi.Publisher(app);
        using var other = await TestApi.Publisher(app);
        using var learner = await TestApi.Account(app);
        var request = new GitHubImportRequest("owner/repo", "feature/course", "packs/course.json");
        const string route = "/api/plugins/github/import";

        Assert.Equal(HttpStatusCode.Forbidden, (await learner.PostAsJsonAsync(route + "/preview", request)).StatusCode);
        (await publisher.PutAsJsonAsync("/api/plugins/github/connection", new PluginConnectionRequest("test-token"))).EnsureSuccessStatusCode();
        var preview = await (await publisher.PostAsJsonAsync(route + "/preview", request)).Content.ReadFromJsonAsync<GitHubImportPreview>();
        Assert.NotNull(preview);
        Assert.True(preview.Validation.Success);
        Assert.Equal(ImportHandler.Commit, preview.Commit);
        Assert.NotNull(preview.Ticket);

        var save = new GitHubImportSaveRequest(preview.Ticket);
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync(route + "/draft", save)).StatusCode);
        var created = await (await publisher.PostAsJsonAsync(route + "/draft", save)).Content.ReadFromJsonAsync<DraftDto>();
        Assert.NotNull(created);
        Assert.Equal(new DraftOrigin("github", request.Repository, request.Path, preview.Commit), created.Origin);
        var repeated = await (await publisher.PostAsJsonAsync(route + "/draft", save)).Content.ReadFromJsonAsync<DraftDto>();
        Assert.Equal(created.Id, repeated?.Id);
        Assert.Equal(1, handler.RefLookups);
        Assert.Equal(2, handler.FileReads);

        var draftPath = "/api/authoring/drafts/" + created.Id;
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(draftPath)).StatusCode);
        var changed = await (await publisher.PutAsJsonAsync(draftPath, new DraftSaveRequest(
            "Edited title", created.Source, created.Revision))).Content.ReadFromJsonAsync<DraftDto>();
        Assert.Equal(created.Origin, changed?.Origin);

        handler.Source = "{}";
        var invalid = await (await publisher.PostAsJsonAsync(route + "/preview", request)).Content.ReadFromJsonAsync<GitHubImportPreview>();
        Assert.NotNull(invalid);
        Assert.False(invalid.Validation.Success);
        Assert.Null(invalid.Ticket);
    }

    [Fact]
    public async Task Connection_health_preserves_the_last_successful_check()
    {
        using var handler = new ImportHandler("");
        using var app = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddHttpClient<PluginProvider>().ConfigurePrimaryHttpMessageHandler(() => handler)));
        using var owner = await TestApi.Account(app);
        const string route = "/api/plugins/github";
        (await owner.PutAsJsonAsync(route + "/connection", new PluginConnectionRequest("test-token"))).EnsureSuccessStatusCode();
        var success = await (await owner.PostAsync(route + "/health", null)).Content.ReadFromJsonAsync<PluginHealth>();
        Assert.Equal("verified", success?.Status);
        Assert.NotNull(success?.LastVerifiedAt);

        handler.HealthStatus = HttpStatusCode.Unauthorized;
        var rejected = await (await owner.PostAsync(route + "/health", null)).Content.ReadFromJsonAsync<PluginHealth>();
        Assert.Equal("credentialRejected", rejected?.Status);
        Assert.Equal(success!.LastVerifiedAt, rejected?.LastVerifiedAt);
    }

    [Fact]
    public async Task GitHub_app_authorization_binds_pkce_to_the_account_and_browser()
    {
        const string route = "/api/plugins/github/authorization";
        const string callback = "https://learnforge.example.test/marketplace/plugins";
        using var handler = new AuthorizationHandler();
        using var provider = new ProviderHandler("github", "https://api.github.com/user/repos", "ghu_test");
        using var app = factory.WithWebHostBuilder(host =>
        {
            host.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Plugins:GitHub:ClientId"] = "test-client",
                ["Plugins:GitHub:ClientSecret"] = "test-secret",
                ["Plugins:GitHub:CallbackUrl"] = callback,
            }));
            host.ConfigureTestServices(services =>
            {
                services.AddHttpClient<GitHubAuthorization>().ConfigurePrimaryHttpMessageHandler(() => handler);
                services.AddHttpClient<PluginProvider>().ConfigurePrimaryHttpMessageHandler(() => provider);
            });
        });
        using var owner = await TestApi.Account(app);
        using var other = await TestApi.Account(app);
        var start = await (await owner.PostAsync(route + "/start", null)).Content.ReadFromJsonAsync<GitHubAuthorizationStart>();
        var authorize = new Uri(start!.Url);
        Assert.Equal("github.com", authorize.Host);
        var query = QueryHelpers.ParseQuery(authorize.Query);
        Assert.Equal(callback, query["redirect_uri"].ToString());
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        var state = query["state"].ToString();
        var request = new GitHubAuthorizationRequest("test-code", state);

        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync(route + "/complete", request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(route + "/complete", request with { State = "different" })).StatusCode);
        Assert.Null(handler.Verifier);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync(route + "/complete", request)).StatusCode);
        var challenge = WebEncoders.Base64UrlEncode(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.ASCII.GetBytes(handler.Verifier!)));
        Assert.Equal(query["code_challenge"].ToString(), challenge);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(route + "/complete", request)).StatusCode);

        var listings = await owner.GetFromJsonAsync<PluginListing[]>("/api/plugins");
        var github = Assert.Single(listings!, listing => listing.Id == "github");
        Assert.True(github.Connected);
        Assert.True(github.AppAuthorizationAvailable);
        Assert.NotNull(github.CredentialExpiresAt);
        Assert.DoesNotContain("ghu_test", await owner.GetStringAsync("/api/plugins"));
        Assert.Equal("owner/repo", Assert.Single((await owner.GetFromJsonAsync<PluginResources>("/api/plugins/github/resources"))!.Names));
    }

    private sealed class AuthorizationHandler : HttpMessageHandler
    {
        public string? Verifier { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://github.com/login/oauth/access_token", request.RequestUri!.AbsoluteUri);
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
            Assert.Equal("test-code", form["code"].ToString());
            Verifier = form["code_verifier"].ToString();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"access_token":"ghu_test","expires_in":28800}"""),
            };
        }
    }

    private sealed class ImportHandler(string source) : HttpMessageHandler
    {
        public const string Commit = "aabbccddeeff0011223344556677889900aabbcc";
        public string Source { get; set; } = source;
        public HttpStatusCode HealthStatus { get; set; } = HttpStatusCode.OK;
        public int RefLookups { get; private set; }
        public int FileReads { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("api.github.com", request.RequestUri!.Host);
            Assert.Equal("test-token", request.Headers.Authorization!.Parameter);
            if (request.RequestUri.AbsolutePath == "/user/repos")
                return Respond(HealthStatus, """[{"full_name":"owner/repo"}]""");
            if (request.RequestUri.AbsolutePath == "/repos/owner/repo/commits/feature%2Fcourse")
            {
                RefLookups++;
                return Respond(HttpStatusCode.OK, Commit);
            }
            Assert.Equal("/repos/owner/repo/contents/packs/course.json?ref=" + Commit, request.RequestUri.PathAndQuery);
            FileReads++;
            return Respond(HttpStatusCode.OK, Source);
        }

        private static Task<HttpResponseMessage> Respond(HttpStatusCode status, string body) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }

    private sealed class ProviderHandler(string id, string target, string token) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal(target, request.RequestUri!.GetLeftPart(UriPartial.Path));
            if (id == "gitlab") Assert.Equal(token, Assert.Single(request.Headers.GetValues("PRIVATE-TOKEN")));
            else Assert.Equal(token, request.Headers.Authorization!.Parameter);
            var json = id switch
            {
                "github" => """[{"full_name":"owner/repo"}]""",
                "gitlab" => """[{"path_with_namespace":"group/project"}]""",
                _ => """{"name":"tutor"}""",
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}
