using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public sealed class DashboardSummary
{
    public int MonitoredFolderCount { get; init; }
    public DateTime? LastScanUtc { get; init; }
    public int ChangedFileCount { get; init; }
    public int CriticalFindingCount { get; init; }
    public int HighFindingCount { get; init; }
    public DateTime? ActiveBaselineUtc { get; init; }
    public IReadOnlyList<DashboardTargetSummary> TargetSummaries { get; init; } = [];
    public IReadOnlyList<RecentActivityItem> RecentActivity { get; init; } = [];
}

public sealed class DashboardTargetSummary
{
    public Guid MonitoredTargetId { get; init; }
    public required string TargetName { get; init; }
    public string RootPath { get; init; } = string.Empty;
    public bool IsEnabled { get; init; } = true;
    public bool HasActiveBaseline { get; init; }
    public string LatestAttemptDisplay { get; init; } = "No scan attempts";
    public string SetupStatus => !IsEnabled ? "Disabled"
        : !HasActiveBaseline ? "Create a baseline"
        : LastScanUtc is null ? "Run first integrity scan" : "First scan completed";
    public DateTime? LastScanUtc { get; init; }
    public int ChangedFileCount { get; init; }
    public int CriticalFindingCount { get; init; }
    public int HighFindingCount { get; init; }
}

public sealed class RecentActivityItem
{
    public required string TargetName { get; init; }
    public required string FilePath { get; init; }
    public FileChangeType ChangeType { get; init; }
    public DateTime TimestampUtc { get; init; }
}
