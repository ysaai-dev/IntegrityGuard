using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Scanner.Models;

public sealed class SecurityScanContext
{
    public required Guid ScanId { get; init; }
    public required string TargetRootPath { get; init; }
}

public sealed class SecurityScanResult
{
    public required string ScannerName { get; init; }
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<NormalizedFinding> Findings { get; init; } = [];
    public string? RawOutput { get; init; }
}

public sealed class NormalizedFinding
{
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
    public double? CvssScore { get; init; }
    public string? Recommendation { get; init; }
    public string? RawResultJson { get; init; }
}

public sealed class ScannerAvailability
{
    public required string Name { get; init; }
    public bool IsInstalled { get; init; }
    public string? Version { get; init; }
    public string? ExecutablePath { get; init; }
    public string? StatusMessage { get; init; }
}
