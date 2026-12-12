using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class Scan
{
    public Guid Id { get; set; }
    public Guid MonitoredTargetId { get; set; }
    public Guid? BaselineId { get; set; }
    public DateTime StartedUtc { get; set; }
    public ScanTriggerSource TriggerSource { get; set; } = ScanTriggerSource.Manual;
    public DateTime? CompletedUtc { get; set; }
    /// <summary>When security scanners last finished for this integrity scan (re-run or initial).</summary>
    public DateTime? LastSecurityScanUtc { get; set; }
    public ScanStatus Status { get; set; }
    public int AddedCount { get; set; }
    public int ModifiedCount { get; set; }
    public int DeletedCount { get; set; }
    public int RenamedCount { get; set; }
    public int PermissionChangedCount { get; set; }
    public int UnchangedCount { get; set; }
    public int VulnerabilityCount { get; set; }
    public int ErrorCount { get; set; }

    public MonitoredTarget? MonitoredTarget { get; set; }
    public Baseline? Baseline { get; set; }
    public ICollection<FileChange> FileChanges { get; set; } = [];
    public ICollection<VulnerabilityFinding> VulnerabilityFindings { get; set; } = [];
    public ICollection<ScanError> ScanErrors { get; set; } = [];
}
