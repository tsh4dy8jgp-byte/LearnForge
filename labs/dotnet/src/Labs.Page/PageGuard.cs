using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace Labs.Page;

/// <summary>
/// Keeps other web pages away from the kit. A page on the internet can send requests to this computer, so being local is not enough:
/// - Host must be this server, which stops a foreign name that points to 127.0.0.1.
/// - Origin, when it is sent, must be this page. Every request that changes something must send it.
/// - Everything below /api needs the token of this session, which only the person who started the kit has.
/// </summary>
public sealed class PageGuard(string token)
{
    public const string TokenHeader = "X-Lab-Token";

    public static string NewToken() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    /// <summary>The reason to refuse a request, or null.</summary>
    public (int Status, string Reason)? Refuse(HttpRequest request)
    {
        var port = request.HttpContext.Connection.LocalPort;
        string[] hosts = [$"127.0.0.1:{port}", $"localhost:{port}"];
        if (request.Headers.Host.Count != 1 || !hosts.Contains(request.Headers.Host[0], StringComparer.OrdinalIgnoreCase)) return (421, "This is not the address of the lab kit.");

        var origin = request.Headers.Origin;
        if (origin.Count > 0 && (origin.Count > 1 || origin[0] != $"http://{request.Headers.Host[0]}")) return (403, "Another page sent this request.");
        if (origin.Count == 0 && !HttpMethods.IsGet(request.Method)) return (403, "The request does not say which page sent it.");

        if (request.Path.StartsWithSegments("/api") &&
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(request.Headers[TokenHeader].ToString()), Encoding.UTF8.GetBytes(token)))
            return (401, "Open the address that lab serve printed. An address from an earlier start no longer works.");
        return null;
    }
}
