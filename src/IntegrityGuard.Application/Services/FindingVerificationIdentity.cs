using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Enums;
namespace IntegrityGuard.Application.Services;
public static class FindingVerificationIdentity
{
    public const string Prefix = "FindingVerification:";
    public static string Key(string root, string scanner, string rule, string path, string? cve, string? package) => Prefix +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new[] {root.ToUpperInvariant(), scanner.ToUpperInvariant(), rule, path.Replace('\\','/').ToUpperInvariant(), cve ?? "", package ?? ""}))));

    public static async Task<FixRecheckOutcome> AssessRescanAsync(IVulnerabilityFindingService findings,
        SecurityScanRerunResult result, string reportingScanner, string originalKey, CancellationToken cancellationToken)
    {
        var run = result.ScannerRuns.FirstOrDefault(item => item.ScannerName.Equals(reportingScanner, StringComparison.OrdinalIgnoreCase));
        if (run is not { Ran: true }) return FixRecheckOutcome.ScannerDidNotRun;
        if (!run.Success) return FixRecheckOutcome.ScannerFailed;

        var current = await findings.GetFindingsAsync(result.ScanId, cancellationToken: cancellationToken);
        return current.Any(f => Key(f.TargetRootPath, f.Scanner, f.RuleId, f.RelativePath, f.Cve, f.PackageName) == originalKey)
            ? FixRecheckOutcome.StillDetected : FixRecheckOutcome.FindingNotDetected;
    }
}
