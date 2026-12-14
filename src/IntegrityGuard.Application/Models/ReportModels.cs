namespace IntegrityGuard.Application.Models;

public sealed class ScanReportFindingRow
{
    public required string Scanner { get; init; }
    public required string Severity { get; init; }
    public required string RuleId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string RelativePath { get; init; }
    public int? LineNumber { get; init; }
    public string? Cve { get; init; }
    public string? PackageName { get; init; }
    public string? Recommendation { get; init; }
    public string ReviewDetails { get; init; } = "No review decision recorded.";
    public string VerificationDetails { get; init; } = "No verification recorded.";
    public string? ReviewStatus { get; init; }
    public string? ReviewReason { get; init; }
    public string? ActionsTaken { get; init; }
}

/// <summary>Metrics block for Vulnerabilities page PDF export (matches on-screen summary card).</summary>
public sealed class VulnerabilityFindingsPdfSummary
{
    public required string ScopeDisplay { get; init; }
    public int DistinctIssuesCount { get; init; }
    public int LatestScanCount { get; init; }
    public required string LatestScanLabel { get; init; }
    public int ScannersSelectedCount { get; init; }
    public int CriticalCount { get; init; }
    public int HighCount { get; init; }
    public int MediumCount { get; init; }
    public int LowCount { get; init; }
    public int InformationalCount { get; init; }
    public bool ShowMergedNote { get; init; }
    public string? TableFilterNote { get; init; }
}

public sealed class ScanReportChangeRow
{
    public required string ChangeType { get; init; }
    public required string RelativePath { get; init; }
    public string? PreviousRelativePath { get; init; }
    public string? BaselineHash { get; init; }
    public string? CurrentHash { get; init; }
    public string? SizeSummary { get; init; }
}

public sealed class ScanReportActivityRow
{
    public DateTime RecordedUtc { get; init; }
    public string Actor { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Outcome { get; init; } = "";
    public string Details { get; init; } = "";
}

public sealed class ScanReportData
{
    public IReadOnlyList<ScanReportActivityRow> FixAttempts { get; init; } = [];
    public IReadOnlyList<ScanReportActivityRow> VerificationHistory { get; init; } = [];
    public Guid ScanId { get; init; }
    public required string TargetName { get; init; }
    public required string TargetRootPath { get; init; }
    public Guid? BaselineId { get; init; }
    public DateTime ScanStartedUtc { get; init; }
    public DateTime? ScanCompletedUtc { get; init; }
    public required string ScanStatus { get; init; }
    public int AddedCount { get; init; }
    public int ModifiedCount { get; init; }
    public int DeletedCount { get; init; }
    public int RenamedCount { get; init; }
    public int PermissionChangedCount { get; init; }
    public int UnchangedCount { get; init; }
    public int ErrorCount { get; init; }
    public int VulnerabilityCount { get; init; }
    public required IReadOnlyList<ScanReportChangeRow> Changes { get; init; }
    public required IReadOnlyList<ScanReportFindingRow> Findings { get; init; }
}

public enum ReportExportFormat
{
    Html = 0,
    Pdf = 1
}

public sealed class GeneratedReportResult
{
    public required string FilePath { get; init; }
    public Guid ScanId { get; init; }
    public DateTime GeneratedUtc { get; init; }
    public ReportExportFormat Format { get; init; }
    public IReadOnlyList<string> AttachmentPaths { get; init; } = [];
}

public sealed class SavedReportListItem
{
    public required string FilePath { get; init; }
    public Guid ScanId { get; init; }
    public Guid? MonitoredTargetId { get; init; }
    public required string TargetName { get; init; }
    public DateTime ScanStartedUtc { get; init; }
    public DateTime GeneratedUtc { get; init; }
    public long FileSizeBytes { get; init; }
    public ReportExportFormat Format { get; init; }
}
