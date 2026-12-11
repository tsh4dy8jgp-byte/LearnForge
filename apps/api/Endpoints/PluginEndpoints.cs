using System.Security.Claims;
using System.Security.Cryptography;
using LearnForge.Api.Contracts.Plugins;
using LearnForge.Api.Services.Plugins;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Endpoints;

public static class PluginEndpoints
{
    private sealed record StoredConnection(string Token, string? ProjectEndpoint, string? AgentName,
        DateTimeOffset? LastVerifiedAt = null, DateTimeOffset? ExpiresAt = null)
    {
        public PluginConnectionRequest Request() => new(Token, ProjectEndpoint, AgentName);
    }

    private sealed record ImportTicket(string DraftId, DraftOrigin Origin);

    private const string GitHubStateCookie = "learnforge-github-state";
    private const string LoginProvider = "LearnForge.Plugins";

    public static void MapPlugins(this IEndpointRouteBuilder app)
    {
        var plugins = app.MapGroup("/api/plugins").RequireAuthorization();
        plugins.MapGet("", async (ClaimsPrincipal principal, UserManager<User> users, IDataProtectionProvider keys, GitHubAuthorization github) =>
        {
            var user = await GetUser(principal, users);
            var listings = new List<PluginListing>();
            foreach (var listing in PluginProvider.Catalog)
            {
                var connection = listing.Available ? await Load(users, user, keys, listing.Id) : null;
                listings.Add(listing with
                {
                    Connected = connection is not null,
                    ProjectEndpoint = connection?.ProjectEndpoint,
                    AgentName = connection?.AgentName,
                    LastVerifiedAt = connection?.LastVerifiedAt,
                    AppAuthorizationAvailable = listing.Id == "github" && github.Enabled,
                    CredentialExpiresAt = connection?.ExpiresAt,
                });
            }
            return listings.ToArray();
        });

        plugins.MapPost("/github/authorization/start", async (HttpContext http, UserManager<User> users, GitHubAuthorization github) =>
        {
            var user = await GetUser(http.User, users);
            var (url, state) = github.Start(user.Id);
            var cookie = GitHubCookieOptions(http);
            cookie.MaxAge = TimeSpan.FromMinutes(10);
            http.Response.Cookies.Append(GitHubStateCookie, state, cookie);
            return new GitHubAuthorizationStart(url);
        });

        plugins.MapPost("/github/authorization/complete", async (GitHubAuthorizationRequest request, HttpContext http,
            UserManager<User> users, IDataProtectionProvider keys, GitHubAuthorization github, PluginProvider provider,
            TimeProvider clock, CancellationToken cancellation) =>
        {
            var user = await GetUser(http.User, users);
            if (!http.Request.Cookies.TryGetValue(GitHubStateCookie, out var state) || state != request.State)
                throw new DomainError(400, "GitHub authorization could not be verified. Start the connection again.");
            http.Response.Cookies.Delete(GitHubStateCookie, GitHubCookieOptions(http));
            var (token, expiresIn) = await github.Complete(user.Id, request.Code, state, cancellation);
            var expiresAt = clock.GetUtcNow().AddSeconds(expiresIn);
            await provider.Read("github", new PluginConnectionRequest(token), cancellation);
            await Save(users, user, keys, "github", new StoredConnection(token, null, null, clock.GetUtcNow(), expiresAt));
            return TypedResults.NoContent();
        });

        plugins.MapPut("/{id}/connection", async (string id, PluginConnectionRequest request, ClaimsPrincipal principal,
            UserManager<User> users, IDataProtectionProvider keys, PluginProvider provider, TimeProvider clock, CancellationToken cancellation) =>
        {
            EnsureAvailable(id);
            var user = await GetUser(principal, users);
            var connection = PluginProvider.Normalize(id, request);
            await provider.Read(id, connection, cancellation);
            await Save(users, user, keys, id,
                new StoredConnection(connection.Token, connection.ProjectEndpoint, connection.AgentName, clock.GetUtcNow()));
            return TypedResults.NoContent();
        });

        plugins.MapGet("/{id}/resources", async (string id, ClaimsPrincipal principal, UserManager<User> users,
            IDataProtectionProvider keys, PluginProvider provider, CancellationToken cancellation) =>
        {
            EnsureAvailable(id);
            var user = await GetUser(principal, users);
            var connection = await Load(users, user, keys, id)
                ?? throw new DomainError(409, "Connect this plugin first.");
            return await provider.Read(id, connection.Request(), cancellation);
        });

        plugins.MapPost("/{id}/health", async (string id, ClaimsPrincipal principal, UserManager<User> users,
            IDataProtectionProvider keys, PluginProvider provider, TimeProvider clock, CancellationToken cancellation) =>
        {
            EnsureAvailable(id);
            var user = await GetUser(principal, users);
            var connection = await Load(users, user, keys, id)
                ?? throw new DomainError(409, "Connect this plugin first.");
            try { await provider.Read(id, connection.Request(), cancellation); }
            catch (DomainError error)
            {
                var status = error.Status switch
                {
                    422 => "credentialRejected",
                    403 or 404 => "accessDenied",
                    429 => "rateLimited",
                    _ => "unavailable",
                };
                return new PluginHealth(status, connection.LastVerifiedAt);
            }
            var updated = connection with { LastVerifiedAt = clock.GetUtcNow() };
            await Save(users, user, keys, id, updated);
            return new PluginHealth("verified", updated.LastVerifiedAt);
        });

        var imports = plugins.MapGroup("/github/import").RequireAuthorization(policy => policy.RequireRole("Publisher"));
        imports.MapPost("/preview", async (GitHubImportRequest request, ClaimsPrincipal principal,
            UserManager<User> users, IDataProtectionProvider keys, PluginProvider provider, CancellationToken cancellation) =>
        {
            var user = await GetUser(principal, users);
            var connection = await Load(users, user, keys, "github") ?? throw new DomainError(409, "Connect GitHub first.");
            var origin = await provider.ResolveGitHubFile(request, connection.Token, cancellation);
            var source = await provider.ReadGitHubFile(origin, connection.Token, cancellation);
            var result = ContentEngine.Compile(source);
            var ticket = result.Success ? ImportProtector(keys, user).Protect(
                Json.Write(new ImportTicket(Guid.NewGuid().ToString("N"), origin)), TimeSpan.FromMinutes(20)) : null;
            return new GitHubImportPreview(ticket, origin.Commit, result.Pack?.Title, AuthoringEndpoints.Validation(result));
        });

        imports.MapPost("/draft", async (GitHubImportSaveRequest request, ClaimsPrincipal principal, UserManager<User> users,
            IDataProtectionProvider keys, PluginProvider provider, AppDb db, TimeProvider clock, CancellationToken cancellation) =>
        {
            var user = await GetUser(principal, users);
            ImportTicket ticket;
            try { ticket = Json.Read<ImportTicket>(ImportProtector(keys, user).Unprotect(request.Ticket)); }
            catch (CryptographicException) { throw new DomainError(400, "This import preview is invalid or expired. Preview the file again."); }

            var existing = await db.Drafts.SingleOrDefaultAsync(
                draft => draft.Id == ticket.DraftId && draft.OwnerId == user.Id, cancellation);
            if (existing is not null) return DraftDto.From(existing);

            var connection = await Load(users, user, keys, "github") ?? throw new DomainError(409, "Connect GitHub first.");
            var source = await provider.ReadGitHubFile(ticket.Origin, connection.Token, cancellation);
            var result = ContentEngine.Compile(source);
            if (!result.Success) throw new DomainError(422, "The source could not be validated. Preview the file again.");
            var title = result.Pack!.Title.Trim();
            var draft = new AuthoringDraft
            {
                Id = ticket.DraftId, OwnerId = user.Id, Title = title[..Math.Min(title.Length, 120)], Source = source,
                OriginJson = Json.Write(ticket.Origin), UpdatedAt = clock.GetUtcNow().UtcDateTime,
            };
            db.Drafts.Add(draft);
            await db.SaveChangesAsync(cancellation);
            return DraftDto.From(draft);
        });

        plugins.MapDelete("/{id}/connection", async (string id, ClaimsPrincipal principal, UserManager<User> users) =>
        {
            EnsureAvailable(id);
            var user = await GetUser(principal, users);
            EnsureSaved(await users.RemoveAuthenticationTokenAsync(user, LoginProvider, id));
            return TypedResults.NoContent();
        });
    }

    private static CookieOptions GitHubCookieOptions(HttpContext http) => new()
    {
        Path = "/api/plugins/github/authorization",
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Secure = http.Request.IsHttps || !http.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()
            && !http.RequestServices.GetRequiredService<IWebHostEnvironment>().IsEnvironment("Testing"),
    };

    private static async Task<User> GetUser(ClaimsPrincipal principal, UserManager<User> users) =>
        await users.GetUserAsync(principal) ?? throw new DomainError(401, "Sign in again to manage plugins.");

    private static void EnsureAvailable(string id)
    {
        if (!PluginProvider.Catalog.Any(plugin => plugin.Id == id && plugin.Available))
            throw new DomainError(404, "This plugin is unavailable.");
    }

    private static void EnsureSaved(IdentityResult result)
    {
        if (!result.Succeeded) throw new DomainError(409, "The connection could not be updated. Refresh and retry.");
    }

    private static IDataProtector Protector(IDataProtectionProvider keys, User user, string id) =>
        keys.CreateProtector(LoginProvider, user.Id, id);

    private static ITimeLimitedDataProtector ImportProtector(IDataProtectionProvider keys, User user) =>
        keys.CreateProtector(LoginProvider, user.Id, "github-import").ToTimeLimitedDataProtector();

    private static async Task Save(UserManager<User> users, User user, IDataProtectionProvider keys, string id, StoredConnection connection)
    {
        var encrypted = Protector(keys, user, id).Protect(Json.Write(connection));
        EnsureSaved(await users.SetAuthenticationTokenAsync(user, LoginProvider, id, encrypted));
    }

    private static async Task<StoredConnection?> Load(UserManager<User> users, User user,
        IDataProtectionProvider keys, string id)
    {
        var encrypted = await users.GetAuthenticationTokenAsync(user, LoginProvider, id);
        if (encrypted is null) return null;
        try { return Json.Read<StoredConnection>(Protector(keys, user, id).Unprotect(encrypted)); }
        catch (CryptographicException) { return null; }
    }
}
