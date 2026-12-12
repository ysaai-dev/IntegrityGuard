using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed class DashboardTargetSummaryViewModel
{
    public DashboardTargetSummaryViewModel(DashboardTargetSummary summary)
    {
        MonitoredTargetId = summary.MonitoredTargetId;
        TargetName = summary.TargetName;
        RootPath = summary.RootPath;
        LatestAttemptDisplay = summary.LatestAttemptDisplay;
        SetupStatus = summary.SetupStatus;
        HasActiveBaseline = summary.HasActiveBaseline;
        IsEnabled = summary.IsEnabled;
        LastScanUtc = summary.LastScanUtc;
        ChangedFileCount = summary.ChangedFileCount;
        CriticalFindingCount = summary.CriticalFindingCount;
        HighFindingCount = summary.HighFindingCount;
    }

    public Guid MonitoredTargetId { get; }
    public string TargetName { get; }
    public string RootPath { get; }
    public string LatestAttemptDisplay { get; }
    public string SetupStatus { get; }
    public bool HasActiveBaseline { get; }
    public bool IsEnabled { get; }
    public DateTime? LastScanUtc { get; }
    public int ChangedFileCount { get; }
    public int CriticalFindingCount { get; }
    public int HighFindingCount { get; }

    public string LastScanDisplay => LastScanUtc?.ToLocalTime().ToString("g") ?? "Never scanned";
}
