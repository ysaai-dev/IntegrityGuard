namespace IntegrityGuard.Domain.Entities;

public class MonitoredTarget
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RootPath { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// When true, the Windows Agent includes this folder in scheduled scan batches.
    /// Manual scans in the Desktop app are unaffected.
    /// </summary>
    public bool IncludeInScheduledScans { get; set; } = true;

    public bool StoreBaselineCopies { get; set; } = true;
    public DateTime CreatedUtc { get; set; }
    public DateTime? LastBaselineUtc { get; set; }
    public DateTime? LastScanUtc { get; set; }

    public Guid? FtpProfileId { get; set; }
    public FtpConnectionProfile? FtpProfile { get; set; }
    public string? FtpRemoteRootPath { get; set; }

    public Guid? GitHubProfileId { get; set; }
    public GitHubSourceProfile? GitHubProfile { get; set; }

    public ICollection<Baseline> Baselines { get; set; } = [];
    public ICollection<Scan> Scans { get; set; } = [];
    public ICollection<ExclusionPattern> ExclusionPatterns { get; set; } = [];
    public ICollection<RestoreOperation> RestoreOperations { get; set; } = [];
}
