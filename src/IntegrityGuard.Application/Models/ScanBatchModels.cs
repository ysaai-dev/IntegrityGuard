namespace IntegrityGuard.Application.Models;

public enum ScanBatchOverallStatus
{
    NoEligibleTargets = 0,
    Success = 1,
    PartialFailure = 2,
    AllFailed = 3
}

public sealed class ScanBatchTargetResult
{
    public required Guid MonitoredTargetId { get; init; }
    public required string TargetName { get; init; }
    public bool Succeeded { get; init; }
    public Guid? ScanId { get; init; }
    public int IntegrityChangeCount { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class ScanBatchCompletedSummary
{
    public required Guid BatchId { get; init; }
    public required DateTime StartedUtc { get; init; }
    public required DateTime CompletedUtc { get; init; }
    public required int TargetsEligible { get; init; }
    public required int TargetsScanned { get; init; }
    public required int TargetsFailed { get; init; }
    public required int TotalIntegrityChanges { get; init; }
    public required ScanBatchOverallStatus Status { get; init; }
    public required IReadOnlyList<ScanBatchTargetResult> TargetResults { get; init; }
}
