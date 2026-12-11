namespace LearnForge.Api.Contracts.Content;

public sealed record DraftOrigin(string Provider, string Repository, string Path, string Commit);
