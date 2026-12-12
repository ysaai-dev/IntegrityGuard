namespace IntegrityGuard.Domain.Entities;

public class FindingRemediationHistoryEntry
{
    public Guid Id { get; set; }
    public DateTime AppliedUtc { get; set; }
    public required string AppliedBy { get; set; }
    public Guid? FindingId { get; set; }
    public Guid ScanId { get; set; }
    public required string TargetName { get; set; }
    public string? TargetRootPath { get; set; }
    public required string Scanner { get; set; }
    public required string RuleId { get; set; }
    public required string RelativePath { get; set; }
    public int? LineNumber { get; set; }
    public required string RemediationKind { get; set; }
    public bool Success { get; set; }
    public required string Message { get; set; }
    public string? BackupDirectory { get; set; }
    public Enums.FixRecheckOutcome? RecheckOutcome { get; set; }
}
