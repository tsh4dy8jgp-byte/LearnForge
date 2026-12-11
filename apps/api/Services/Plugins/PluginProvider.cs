using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using LearnForge.Api.Contracts.Plugins;

namespace LearnForge.Api.Services.Plugins;

public sealed class PluginProvider(HttpClient client)
{
    public static readonly PluginListing[] Catalog =
    [
        new("github", "GitHub", "Source control", "Browse repositories and import learning packs into Content Studio.", true, false, null, null),
        new("gitlab", "GitLab", "Source control", "Browse your member projects on GitLab.com.", true, false, null, null),
        new("azure-foundry", "Azure Foundry", "AI agents", "Link and verify an existing agent in your Foundry project.", true, false, null, null),
        new("amazon-bedrock", "Amazon Bedrock", "AI agents", "Connect agents hosted on Amazon Bedrock.", false, false, null, null),
    ];

    public static PluginConnectionRequest Normalize(string id, PluginConnectionRequest connection)
    {
        if (id != "azure-foundry") return connection with { ProjectEndpoint = null, AgentName = null };
        var endpoint = connection.ProjectEndpoint?.Trim().TrimEnd('/');
        var agent = connection.AgentName?.Trim();
        if (endpoint is null || !Regex.IsMatch(endpoint,
            @"\Ahttps://[a-zA-Z0-9][a-zA-Z0-9-]{0,62}\.services\.ai\.azure\.com/api/projects/[a-zA-Z0-9_-]+\z"))
            throw new DomainError(400, "Enter a Foundry project endpoint ending in /api/projects/<project-name>.");
        if (agent is null || !Regex.IsMatch(agent, @"\A[a-zA-Z0-9_-]+\z"))
            throw new DomainError(400, "Enter an agent name using letters, numbers, hyphens, or underscores.");
        return connection with { ProjectEndpoint = endpoint, AgentName = agent };
    }

    public async Task<PluginResources> Read(string id, PluginConnectionRequest connection, CancellationToken cancellation)
    {
        var (url, nameField) = id switch
        {
            "github" => ("https://api.github.com/user/repos?per_page=30&sort=updated", "full_name"),
            "gitlab" => ("https://gitlab.com/api/v4/projects?membership=true&per_page=30&order_by=last_activity_at", "path_with_namespace"),
            "azure-foundry" => ($"{connection.ProjectEndpoint}/agents/{connection.AgentName}?api-version=v1", "name"),
            _ => throw new DomainError(404, "This plugin is unavailable."),
        };

        try
        {
            using var response = await Send(url, connection.Token, id, "application/json", cancellation);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellation));
            var root = document.RootElement;
            return id == "azure-foundry"
                ? new PluginResources([ReadName(root, nameField)])
                : new PluginResources(root.EnumerateArray().Select(item => ReadName(item, nameField)).ToArray());
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException
            || e is OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            throw new DomainError(502, "The provider returned an invalid response or could not be reached.");
        }
    }

    public async Task<DraftOrigin> ResolveGitHubFile(GitHubImportRequest input, string token, CancellationToken cancellation)
    {
        var repository = input.Repository.Trim();
        var reference = input.Ref.Trim();
        var path = input.Path.Trim();
        if (!Regex.IsMatch(repository, @"\A[a-zA-Z0-9-]+/[a-zA-Z0-9_.-]+\z") || repository.Split('/')[1] is "." or "..")
            throw new DomainError(400, "Enter a GitHub repository as owner/name.");
        if (reference.Length == 0 || reference.Split('/').Any(segment => segment is "" or "." or "..")
            || reference.Any(char.IsControl))
            throw new DomainError(400, "Enter a branch, tag, or commit.");
        if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            || path.Split('/').Any(segment => segment is "" or "." or "..")
            || path.Any(c => char.IsControl(c) || c == '\\'))
            throw new DomainError(400, "Enter a repository-relative JSON file path.");

        var url = $"https://api.github.com/repos/{repository}/commits/{Uri.EscapeDataString(reference)}";
        using var response = await Send(url, token, "github", "application/vnd.github.sha", cancellation);
        var commit = (await response.Content.ReadAsStringAsync(cancellation)).Trim();
        if (!Regex.IsMatch(commit, @"\A[0-9a-fA-F]{40}\z"))
            throw new DomainError(502, "GitHub did not return a valid commit SHA.");
        return new("github", repository, path, commit.ToLowerInvariant());
    }

    public async Task<string> ReadGitHubFile(DraftOrigin origin, string token, CancellationToken cancellation)
    {
        var path = string.Join('/', origin.Path.Split('/').Select(Uri.EscapeDataString));
        var url = $"https://api.github.com/repos/{origin.Repository}/contents/{path}?ref={origin.Commit}";
        using var response = await Send(url, token, "github", "application/vnd.github.raw+json", cancellation, stream: true);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellation);
        // ResponseHeadersRead gives this request a separate deadline for reading the bounded file body.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        var bytes = new byte[ContentEngine.MaxSourceBytes + 1];
        int length;
        try { length = await stream.ReadAtLeastAsync(bytes, bytes.Length, false, deadline.Token); }
        catch (Exception e) when (e is IOException or HttpRequestException
            || e is OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            throw new DomainError(502, "GitHub could not return the file. Try again later.");
        }
        if (length > ContentEngine.MaxSourceBytes) throw new DomainError(422, "Pack source exceeds 2 MB.");
        var offset = bytes.AsSpan(0, length).StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;
        try { return new UTF8Encoding(false, true).GetString(bytes, offset, length - offset); }
        catch (DecoderFallbackException) { throw new DomainError(422, "The pack file must use UTF-8 encoding."); }
    }

    private async Task<HttpResponseMessage> Send(string url, string token, string id, string mediaType,
        CancellationToken cancellation, bool stream = false)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("LearnForge/1.0");
        request.Headers.Accept.ParseAdd(mediaType);
        if (id == "gitlab") request.Headers.Add("PRIVATE-TOKEN", token);
        else request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request,
                stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead, cancellation);
        }
        catch (Exception e) when (e is HttpRequestException || e is OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            throw new DomainError(502, "The provider could not be reached. Try again later.");
        }
        if (response.IsSuccessStatusCode) return response;
        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests ||
                response.StatusCode == HttpStatusCode.Forbidden
                && response.Headers.TryGetValues("X-RateLimit-Remaining", out var counts) && counts.Contains("0"))
                throw new DomainError(429, "The provider rate limit was reached. Try again later.");
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new DomainError(422, "The provider rejected the credential. Reconnect with a valid token.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new DomainError(403, "The provider denied access. Check the token permissions.");
            if (response.StatusCode == HttpStatusCode.NotFound && id == "azure-foundry")
                throw new DomainError(404, "Foundry could not find that project or agent.");
            if (response.StatusCode == HttpStatusCode.NotFound && id == "github")
                throw new DomainError(404, "GitHub could not find that repository, ref, or file. Check the path and token access.");
            throw new DomainError(502, "The provider could not complete the request. Try again later.");
        }
    }

    private static string ReadName(JsonElement item, string field) =>
        item.GetProperty(field).GetString() ?? throw new JsonException();
}
