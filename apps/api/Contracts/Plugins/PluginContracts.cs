using System.ComponentModel.DataAnnotations;

namespace LearnForge.Api.Contracts.Plugins;

public sealed record PluginListing(string Id, string Name, string Category, string Description, bool Available,
    bool Connected, string? ProjectEndpoint, string? AgentName, DateTimeOffset? LastVerifiedAt = null, bool AppAuthorizationAvailable = false,
    DateTimeOffset? CredentialExpiresAt = null);

public sealed record PluginConnectionRequest(
    [Required, StringLength(16384), RegularExpression(@"^[A-Za-z0-9._~+/=-]+$")] string Token,
    [StringLength(300)] string? ProjectEndpoint = null,
    [StringLength(128)] string? AgentName = null);

public sealed record PluginResources(string[] Names);

public sealed record PluginHealth(string Status, DateTimeOffset? LastVerifiedAt);

public sealed record GitHubImportRequest(
    [Required, StringLength(150)] string Repository,
    [Required, StringLength(255)] string Ref,
    [Required, StringLength(512)] string Path);

public sealed record GitHubImportPreview(string? Ticket, string Commit, string? Title, ValidationResponseDto Validation);

public sealed record GitHubImportSaveRequest([Required, StringLength(4096)] string Ticket);

public sealed record GitHubAuthorizationStart(string Url);

public sealed record GitHubAuthorizationRequest(
    [Required, StringLength(256)] string Code,
    [Required, StringLength(1024)] string State);
