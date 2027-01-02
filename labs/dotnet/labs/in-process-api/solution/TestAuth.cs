using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Test-only authentication handler that reads X-Test-User (and optional X-Test-Role).
/// Missing/blank X-Test-User returns NoResult so protected endpoints respond 401.
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Scheme = "Test";
    public const string UserHeader = "X-Test-User";
    public const string RoleHeader = "X-Test-Role";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // lab:begin Step 3: authenticate requests from X-Test-User and optional X-Test-Role headers.
        if (!Request.Headers.TryGetValue(UserHeader, out var users) || string.IsNullOrWhiteSpace(users.ToString()))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim> { new(ClaimTypes.Name, users.ToString()) };
        if (Request.Headers.TryGetValue(RoleHeader, out var roles) && !string.IsNullOrWhiteSpace(roles.ToString()))
            claims.Add(new Claim(ClaimTypes.Role, roles.ToString()));

        var identity = new ClaimsIdentity(claims, Scheme);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
        // lab:end
    }
}
