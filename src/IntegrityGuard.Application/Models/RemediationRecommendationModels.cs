using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public enum RemediationRecommendationPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public sealed class RemediationRecommendationRequest
{
    public required string ScannerName { get; init; }

    public required string RuleId { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }

    public Severity Severity { get; init; }

    public required string RelativePath { get; init; }

    public int? LineNumber { get; init; }

    public string? PackageName { get; init; }

    public string? InstalledVersion { get; init; }

    public string? FixedVersion { get; init; }

    public string? Cve { get; init; }

    public string? Cwe { get; init; }

    public string? ScannerRecommendation { get; init; }

    public bool? SemgrepHasFix { get; init; }

    public bool HasCorrelatedFileChange { get; init; }

    public string? CorrelatedChangeSummary { get; init; }
}

public sealed class RemediationRecommendation
{
    public RemediationRecommendationPriority Priority { get; init; }

    public FindingRemediationKind SuggestedAutomation { get; init; }

    public required string Summary { get; init; }

    public IReadOnlyList<string> Steps { get; init; } = [];

    /// <summary>Text persisted on <see cref="Domain.Entities.VulnerabilityFinding.Recommendation"/>.</summary>
    public required string FormattedText { get; init; }
}

