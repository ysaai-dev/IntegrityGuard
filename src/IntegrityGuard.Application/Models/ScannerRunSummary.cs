namespace IntegrityGuard.Application.Models;

public sealed class ScannerRunSummary
{
    public required string ScannerName { get; init; }
    public bool Ran { get; init; }
    public bool Success { get; init; }
    public int FindingCount { get; init; }
    public string? Message { get; init; }
}
