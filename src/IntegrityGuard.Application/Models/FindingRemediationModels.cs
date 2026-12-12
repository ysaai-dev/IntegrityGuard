namespace IntegrityGuard.Application.Models;

public enum FindingRemediationKind
{
    None = 0,
    SemgrepAutofix = 1,
    DependencyVersionBump = 2
}

public sealed class FindingRemediationPlan
{
    public Guid FindingId { get; init; }
    public FindingRemediationKind Kind { get; init; }
    public bool CanApply { get; init; }
    public required string Summary { get; init; }
    public required string TargetRootPath { get; init; }
    public required string RelativePath { get; init; }
    public string? PackageName { get; init; }
    public string? InstalledVersion { get; init; }
    public string? FixedVersion { get; init; }
    public string? Scanner { get; init; }
    public string? RuleId { get; init; }
}

public sealed class FindingRemediationResult
{
    public Guid HistoryEntryId { get; set; }
    public bool Success { get; init; }
    public bool AutofixLeftFileUnchanged { get; init; }
    public bool BlockedBeforeApply { get; init; }
    public required string Message { get; init; }
    public string? BackupDirectory { get; init; }
    public IReadOnlyList<string> ModifiedRelativePaths { get; init; } = [];
}
