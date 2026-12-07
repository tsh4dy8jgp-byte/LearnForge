using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace LearnForge.Api.Services.Plugins;

public sealed class GitHubAuthorization(HttpClient client, IConfiguration config, IDataProtectionProvider keys)
{
    private string? ClientId => config["Plugins:GitHub:ClientId"];
    private string? ClientSecret => config["Plugins:GitHub:ClientSecret"];
    private string? Callback => config["Plugins:GitHub:CallbackUrl"];

    public bool Enabled => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
        && Uri.TryCreate(Callback, UriKind.Absolute, out var url)
        && (url.Scheme == "https" || url.Scheme == "http" && url.IsLoopback)
        && url.AbsolutePath == "/marketplace/plugins" && url.Query.Length == 0
        && url.Fragment.Length == 0 && url.UserInfo.Length == 0;

    public (string Url, string State) Start(string userId)
    {
        EnsureEnabled();
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Protector(userId).Protect(verifier, TimeSpan.FromMinutes(10));
        var url = QueryHelpers.AddQueryString("https://github.com/login/oauth/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = ClientId,
            ["redirect_uri"] = Callback,
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["scope"] = "offline_access",
        });
        return (url, state);
    }

    public async Task<(string Token, int ExpiresIn)> Complete(string userId, string code, string state, CancellationToken cancellation)
    {
        EnsureEnabled();
        string verifier;
        try { verifier = Protector(userId).Unprotect(state); }
        catch (CryptographicException) { throw new DomainError(400, "GitHub authorization expired. Start the connection again."); }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token");
        request.Headers.Accept.ParseAdd("application/json");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = ClientId!,
            ["client_secret"] = ClientSecret!,
            ["redirect_uri"] = Callback!,
            ["code"] = code,
            ["code_verifier"] = verifier,
        });
        try
        {
            using var response = await client.SendAsync(request, cancellation);
            if (!response.IsSuccessStatusCode)
                throw new DomainError(502, "GitHub authorization is temporarily unavailable.");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellation));
            var result = json.RootElement;
            if (!result.TryGetProperty("access_token", out var tokenElement) || tokenElement.ValueKind != JsonValueKind.String
                || tokenElement.GetString() is not { } token || !token.StartsWith("ghu_", StringComparison.Ordinal)
                || !result.TryGetProperty("expires_in", out var expires) || expires.ValueKind != JsonValueKind.Number
                || !expires.TryGetInt32(out var seconds) || seconds is <= 0 or > 86400)
                throw new DomainError(422, "GitHub did not grant an expiring app credential. Start the connection again.");
            return (token, seconds);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or InvalidOperationException
            || e is OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            throw new DomainError(502, "GitHub authorization is temporarily unavailable.");
        }
    }

    private ITimeLimitedDataProtector Protector(string userId) =>
        keys.CreateProtector("LearnForge.GitHubAuthorization", userId).ToTimeLimitedDataProtector();

    private void EnsureEnabled()
    {
        if (!Enabled) throw new DomainError(404, "GitHub App authorization is unavailable on this site.");
    }
}
