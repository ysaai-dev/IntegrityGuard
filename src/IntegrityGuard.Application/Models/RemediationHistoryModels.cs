using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public sealed class RemediationHistoryListItem
{
    public Guid Id { get; init; }
    public DateTime AppliedUtc { get; init; }
    public required string AppliedBy { get; init; }
    public required string TargetName { get; init; }
    public string? TargetRootPath { get; init; }
    public required string Scanner { get; init; }
    public required string RuleId { get; init; }
    public required string RelativePath { get; init; }
    public int? LineNumber { get; init; }
    public required string RemediationKind { get; init; }
    public bool Success { get; init; }
    public required string Message { get; init; }
    public string? BackupDirectory { get; init; }
    public FixRecheckOutcome? RecheckOutcome { get; init; }

    public string AppliedDisplay => AppliedUtc.ToLocalTime().ToString("g");
    public string LocationDisplay => LineNumber is int line ? $"{RelativePath}:{line}" : RelativePath;

    public bool CanOpenFile =>
        !string.IsNullOrWhiteSpace(TargetRootPath) && !string.IsNullOrWhiteSpace(RelativePath);
    public bool CanViewChange => Success && RemediationKind == nameof(FindingRemediationKind.SemgrepAutofix)
        && !string.IsNullOrWhiteSpace(BackupDirectory) && !string.IsNullOrWhiteSpace(RelativePath);
    public string OutcomeDisplay => Success ? (RemediationKind == "Manual fix verification" ? "Verified" : "Succeeded") : "Failed";
    public string? RecheckDisplay => RecheckOutcome is { } outcome ? DescribeRecheck(outcome)
        : RemediationKind == "Manual fix verification" && Success ? DescribeRecheck(FixRecheckOutcome.FindingNotDetected)
        : Success ? "No result recorded" : null;

    public static string DescribeRecheck(FixRecheckOutcome outcome) => outcome switch
    {
        FixRecheckOutcome.ScannerDidNotRun => "Reporting scanner did not run",
        FixRecheckOutcome.ScannerFailed => "Reporting scanner failed",
        FixRecheckOutcome.Cancelled => "Recheck was cancelled",
        FixRecheckOutcome.StillDetected => "Selected finding is still detected",
        FixRecheckOutcome.FindingNotDetected => "Selected finding was not detected in a successful recheck",
        _ => "Could not confirm the selected finding's status"
    };
}
