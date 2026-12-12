using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;

namespace IntegrityGuard.Application.Security;

/// <summary>
/// Which scanners appear in customer-facing UI (Settings list, Re-run checkboxes).
/// </summary>
public static class SecurityScannerVisibility
{
    public static string DescribeSelection(string scannerName, bool isEnabled)
    {
        var description = scannerName.ToLowerInvariant() switch
        {
            "semgrep" => "Semgrep checks source code for security issues using analysis rules.",
            "trivy" => "Trivy checks supported dependencies for known vulnerabilities and configuration for security issues.",
            "dependency-check" => "Dependency-Check checks supported third-party dependencies for known vulnerabilities using its local vulnerability database.",
            "malicious content" => "Malicious content is a built-in offline check for planted files such as web shells, reverse shells, droppers and obfuscated loaders.",
            _ => $"{scannerName} runs additional security checks."
        };

        if (!isEnabled && string.Equals(scannerName, "Dependency-Check", StringComparison.OrdinalIgnoreCase))
            return description + " Enable Dependency-Check in Settings → Security → Use in scans to select it here.";

        return description + " Select it to include it in the next scan. This does not filter existing findings.";
    }

    public static bool IncludeInUi(ScannerStatusItem status, IntegrityGuardOptions options)
    {
        return !FindingEvidenceOrigin.IsRemovedSample(status.Name);
    }

    /// <summary>
    /// Scanners the user can select for <c>Run scanners</c> (must be installed and visible).
    /// </summary>
    public static bool CanSelectForRerun(
        ScannerStatusItem status,
        IntegrityGuardOptions options,
        ISecurityUserSettingsStore? userSettings = null)
    {
        if (!status.IsInstalled || !IncludeInUi(status, options))
        {
            return false;
        }

        if (string.Equals(status.Name, "Dependency-Check", StringComparison.OrdinalIgnoreCase)
            && userSettings is not null)
        {
            return DependencyCheckEnablement.IsEnabledForScans(options, userSettings);
        }

        if (string.Equals(status.Name, "Dependency-Check", StringComparison.OrdinalIgnoreCase))
        {
            return options.EnableDependencyCheckScanner;
        }

        return true;
    }

}
