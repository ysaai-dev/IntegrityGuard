namespace IntegrityGuard.Application.Models;

public sealed class GitHubImportRequest
{
    public bool IsPrivate { get; init; }
    public Guid? CredentialProfileId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public string? AccessToken { get; init; }
    public required string RepositoryUrl { get; init; }
    public string Branch { get; init; } = "main";
    public required string LocalRootPath { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class GitHubImportProgress
{
    public string? Status { get; init; }
    public int FilesCopied { get; init; }
}

public sealed class GitHubImportResult
{
    public required string LocalRootPath { get; init; }
    public required string Owner { get; init; }
    public required string Repository { get; init; }
    public required string Branch { get; init; }
    public string? CommitSha { get; init; }
    public int FilesCopied { get; init; }
}
