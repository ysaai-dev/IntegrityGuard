using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed class ScanSummaryViewModel
{
    public ScanSummaryViewModel(ScanListItem item)
    {
        Id = item.Id;
        MonitoredTargetId = item.MonitoredTargetId;
        BaselineId = item.BaselineId;
        TargetName = item.TargetName;
        StartedUtc = item.StartedUtc;
        CompletedUtc = item.CompletedUtc;
        Status = item.Status;
        AddedCount = item.AddedCount;
        ModifiedCount = item.ModifiedCount;
        DeletedCount = item.DeletedCount;
        RenamedCount = item.RenamedCount;
        PermissionChangedCount = item.PermissionChangedCount;
        UnchangedCount = item.UnchangedCount;
        ErrorCount = item.ErrorCount;
        TriggerSource = item.TriggerSource;
        SecurityCoverage = item.SecurityCoverage;
        IntegrityDetails = item.IntegrityDetails;
    }

    public Guid Id { get; }
    public Guid MonitoredTargetId { get; }
    public Guid? BaselineId { get; }
    public string TargetName { get; }
    public DateTime StartedUtc { get; }
    public DateTime? CompletedUtc { get; }
    public ScanStatus Status { get; }
    public int AddedCount { get; }
    public int ModifiedCount { get; }
    public int DeletedCount { get; }
    public int RenamedCount { get; }
    public int PermissionChangedCount { get; }
    public int UnchangedCount { get; }
    public int ErrorCount { get; }
    public ScanTriggerSource TriggerSource { get; }
    public ScanSecurityCoverage SecurityCoverage { get; }
    public string IntegrityDetails { get; }
    public string CoverageDisplay => SecurityCoverage.Summary;
    public string CoverageDetails => SecurityCoverage.Details;

    public string StartedDisplay => StartedUtc.ToLocalTime().ToString("g");
    public string TriggerDisplay => ScanTriggerSourceDisplay.Get(TriggerSource);
    public string StatusDisplay => Status == ScanStatus.Completed && ErrorCount > 0 ? "Partial results" : Status.ToString();

    public int ActionableChangeCount =>
        AddedCount + ModifiedCount + DeletedCount + RenamedCount + PermissionChangedCount + ErrorCount;

    public bool ShowUnchangedOnlyBadge => Status == ScanStatus.Completed && ActionableChangeCount == 0 && UnchangedCount > 0;

    public bool ShowNoChangesLabel => Status == ScanStatus.Completed && ActionableChangeCount == 0 && UnchangedCount == 0;

    public string ChangesSummary => (Status == ScanStatus.Completed && ErrorCount == 0 ? "" : $"{StatusDisplay} — counts are incomplete. ") + DescribeChanges(
        AddedCount,
        ModifiedCount,
        DeletedCount,
        RenamedCount,
        PermissionChangedCount,
        UnchangedCount,
        ErrorCount);

    public static string DescribeChanges(
        int added,
        int modified,
        int deleted,
        int renamed,
        int permissionChanged,
        int unchanged,
        int errors)
    {
        var parts = new List<string>();
        if (added > 0)
        {
            parts.Add($"{added} added");
        }

        if (modified > 0)
        {
            parts.Add($"{modified} modified");
        }

        if (deleted > 0)
        {
            parts.Add($"{deleted} deleted");
        }

        if (renamed > 0)
        {
            parts.Add($"{renamed} renamed");
        }

        if (permissionChanged > 0)
        {
            parts.Add($"{permissionChanged} permissions");
        }

        if (errors > 0)
        {
            parts.Add($"{errors} errors");
        }

        if (parts.Count == 0 && unchanged > 0)
        {
            return $"{unchanged} unchanged";
        }

        if (parts.Count == 0)
        {
            return "No changes";
        }

        if (unchanged > 0)
        {
            parts.Add($"{unchanged} unchanged");
        }

        return string.Join(", ", parts);
    }
}
