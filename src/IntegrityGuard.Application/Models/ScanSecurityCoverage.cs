namespace IntegrityGuard.Application.Models;

public sealed class ScanSecurityCoverage
{
    public string State { get; init; } = "Unknown";
    public IReadOnlyList<ScannerRunSummary> Scanners { get; init; } = [];
    public string Summary => State switch
    {
        "NotRequested" => "No security scanners requested",
        "Running" => "Security scan started — completion not recorded",
        "Failed" => "Security scan failed — coverage incomplete",
        "Cancelled" => "Security scan cancelled — coverage incomplete",
        "Recorded" when Scanners.Count > 0 && Scanners.All(s => s.Ran && s.Success)
            => $"{Scanners.Count} security scanner(s) completed",
        "Recorded" => "Security coverage incomplete — scanner(s) failed or skipped",
        _ => "Security coverage unknown — no saved outcome"
    };
    public string Details => string.Join(Environment.NewLine, Scanners.Select(s =>
        $"{s.ScannerName}: {(s.Ran && s.Success ? $"completed, {s.FindingCount} finding(s)" : s.Ran ? "failed" : "not run")}"
        + (string.IsNullOrWhiteSpace(s.Message) ? "" : $" — {s.Message}")));
}
