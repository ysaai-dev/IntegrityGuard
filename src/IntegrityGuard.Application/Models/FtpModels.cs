namespace IntegrityGuard.Application.Models;

public sealed class FtpConnectionSettings
{
    public required string Host { get; init; }
    public int Port { get; init; } = 21;
    public required string Username { get; init; }
    public required string Password { get; init; }
    public bool UsePassive { get; init; } = true;
    public bool UseFtps { get; init; }
}

public sealed class FtpRemoteEntry
{
    public required string Name { get; init; }
    public required string FullPath { get; init; }
    public bool IsDirectory { get; init; }
    public long Size { get; init; }
}

public sealed class FtpDownloadRequest
{
    public required FtpConnectionSettings Connection { get; init; }
    public required string RemoteRootPath { get; init; }
    public required string LocalRootPath { get; init; }
    public IReadOnlyList<string> DownloadExclusions { get; init; } = [];
}

public sealed class FtpDownloadProgress
{
    public int FilesDiscovered { get; init; }
    public int FilesCompleted { get; init; }
    public int FilesSkipped { get; init; }
    public string? CurrentRelativePath { get; init; }
}

public sealed class FtpDownloadResult
{
    public int FilesDownloaded { get; init; }
    public int FilesSkipped { get; init; }
    public required string LocalRootPath { get; init; }
}

/// <summary>
/// When set, the FTP dialog downloads into an existing monitored folder instead of registering a new one.
/// </summary>
public sealed class FtpSyncToMonitoredTargetOptions
{
    public required Guid MonitoredTargetId { get; init; }
    public required string TargetDisplayName { get; init; }
    public required string LocalRootPath { get; init; }
}
