namespace IntegrityGuard.Application.Models;

public sealed class FtpProfileListItem
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Host { get; init; }
    public int Port { get; init; }
    public required string Username { get; init; }
    public bool UsePassive { get; init; }
    public bool UseFtps { get; init; }
    public int LinkedSiteCount { get; init; }
}

public sealed class FtpProfileDetails
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Host { get; init; }
    public int Port { get; init; }
    public required string Username { get; init; }
    public bool HasStoredPassword { get; init; }
    public string AgentCredentialBinding { get; init; } = "";
    public bool UsePassive { get; init; }
    public bool UseFtps { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class SaveFtpProfileRequest
{
    public Guid? Id { get; init; }
    public required string Name { get; init; }
    public required string Host { get; init; }
    public int Port { get; init; } = 21;
    public required string Username { get; init; }
    public string? Password { get; init; }
    public bool UsePassive { get; init; } = true;
    public bool UseFtps { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class GitHubProfileListItem
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string RepositoryUrl { get; init; }
    public required string Branch { get; init; }
    public int LinkedSiteCount { get; init; }
}

public sealed class GitHubProfileDetails
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string RepositoryUrl { get; init; }
    public bool IsPrivate { get; init; }
    public bool HasAccessToken { get; init; }
    public required string Branch { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class SaveGitHubProfileRequest
{
    public Guid? Id { get; init; }
    public required string Name { get; init; }
    public required string RepositoryUrl { get; init; }
    public bool IsPrivate { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public string? AccessToken { get; init; }
    public required string Branch { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class MonitoredTargetSourceLinks
{
    public Guid MonitoredTargetId { get; init; }
    public Guid? FtpProfileId { get; init; }
    public string? FtpRemoteRootPath { get; init; }
    public Guid? GitHubProfileId { get; init; }
    public string? FtpProfileName { get; init; }
    public string? GitHubProfileName { get; init; }
}

public sealed class UpdateMonitoredTargetSourceLinksRequest
{
    public Guid MonitoredTargetId { get; init; }
    public Guid? FtpProfileId { get; init; }
    public string? FtpRemoteRootPath { get; init; }
    public Guid? GitHubProfileId { get; init; }
}

public sealed class ResolvedFtpSiteContext
{
    public Guid? ProfileId { get; init; }
    public required string ProfileName { get; init; }
    public required FtpConnectionSettings Connection { get; init; }
    public string? RemoteRootPath { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class ResolvedGitHubSiteContext
{
    public Guid? ProfileId { get; init; }
    public required string ProfileName { get; init; }
    public required string RepositoryUrl { get; init; }
    public required string Branch { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}
