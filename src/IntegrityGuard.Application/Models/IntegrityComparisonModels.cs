using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public sealed class IntegrityComparisonEntry
{
    public FileChangeType ChangeType { get; init; }
    public required string RelativePath { get; init; }
    public string? PreviousRelativePath { get; init; }
    public string? BaselineHash { get; init; }
    public string? CurrentHash { get; init; }
    public long? BaselineSize { get; init; }
    public long? CurrentSize { get; init; }
    public DateTime? BaselineModifiedUtc { get; init; }
    public DateTime? CurrentModifiedUtc { get; init; }
}

public sealed class IntegrityComparisonSummary
{
    public int AddedCount { get; init; }
    public int ModifiedCount { get; init; }
    public int DeletedCount { get; init; }
    public int RenamedCount { get; init; }
    public int PermissionChangedCount { get; init; }
    public int UnchangedCount { get; init; }
    public required IReadOnlyList<IntegrityComparisonEntry> Entries { get; init; }
}

public sealed class ScanListItem
{
    public Guid Id { get; init; }
    public Guid MonitoredTargetId { get; init; }
    public Guid? BaselineId { get; init; }
    public required string TargetName { get; init; }
    public DateTime StartedUtc { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public ScanStatus Status { get; init; }
    public int AddedCount { get; init; }
    public int ModifiedCount { get; init; }
    public int DeletedCount { get; init; }
    public int RenamedCount { get; init; }
    public int PermissionChangedCount { get; init; }
    public int UnchangedCount { get; init; }
    public int ErrorCount { get; init; }
    public ScanTriggerSource TriggerSource { get; init; }
    public ScanSecurityCoverage SecurityCoverage { get; set; } = new();
    public string IntegrityDetails { get; set; } = string.Empty;
}

public sealed class FileChangeListItem
{
    public bool IsReviewed { get; init; }
    public Guid Id { get; init; }
    public FileChangeType ChangeType { get; init; }
    public required string RelativePath { get; init; }
    public string? PreviousRelativePath { get; init; }
    public string? BaselineHash { get; init; }
    public string? CurrentHash { get; init; }
    public long? BaselineSize { get; init; }
    public long? CurrentSize { get; init; }
}
