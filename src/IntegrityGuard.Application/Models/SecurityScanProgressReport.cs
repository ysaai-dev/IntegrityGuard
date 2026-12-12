namespace IntegrityGuard.Application.Models;

public enum SecurityScannerProgressState
{
    Pending,
    Running,
    Completed,
    Failed,
    Skipped
}

public enum SecurityScanProgressPhase
{
    Running,
    Completed,
    Cancelled
}

public sealed class SecurityScannerProgressEntry
{
    public required string ScannerName { get; init; }
    public SecurityScannerProgressState State { get; init; }
    public string? Detail { get; init; }
}

public sealed class SecurityScanProgressReport
{
    public required IReadOnlyList<SecurityScannerProgressEntry> Scanners { get; init; }
    public int CompletedCount { get; init; }
    public int TotalCount { get; init; }
    public SecurityScanProgressPhase Phase { get; init; } = SecurityScanProgressPhase.Running;
    public string? LogLine { get; init; }
}
