using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Remediation;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Recommendations;

public static class RemediationRecommendationEngine
{
    private static readonly HashSet<string> SemgrepFixExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".php", ".js", ".jsx", ".ts", ".tsx", ".py", ".java", ".go", ".rb", ".cs", ".html", ".vue"
    };

    public static RemediationRecommendation Evaluate(RemediationRecommendationRequest request)
    {
        var priority = MapPriority(request.Severity);
        var steps = new List<string>();
        var automation = FindingRemediationKind.None;
        var summary = BuildSummary(request, ref priority);

        if (request.HasCorrelatedFileChange && !string.IsNullOrWhiteSpace(request.CorrelatedChangeSummary))
        {
            steps.Add(
                $"Review the correlated integrity change ({request.CorrelatedChangeSummary}) on Scan results or Restore before closing this finding.");
        }

        if (request.RuleId.Equals("trivy.eicar", StringComparison.OrdinalIgnoreCase))
        {
            summary = "Antivirus test file: confirm this EICAR sample is intentional.";
            steps.Add("EICAR is a harmless antivirus test signature, not evidence of a working infection. Antivirus tools may still block or quarantine the test file.");
            steps.Add("Keep test signatures out of production deployments. Remove the intentional test file when the check is finished, then scan again.");
            steps.Add("Do not infer credential theft or require credential rotation from this test signature alone. Investigate separately if other real malware evidence exists.");
        }
        else if (string.IsNullOrWhiteSpace(request.PackageName)
            && IntegrityGuard.Application.Security.MaliciousCodeIndicator.IsLikelyMalicious(request.RuleId, request.Title))
        {
            summary = $"Likely malicious file: contain {request.RelativePath} instead of editing it.";
            priority = Max(priority, RemediationRecommendationPriority.High);
            steps.Add("Do not patch the flagged line: the whole file is suspect. In Vulnerabilities, select the finding and choose Contain malicious file to quarantine it, or to revert it to the baseline version if it was modified.");
            steps.Add("Investigate how it was added: review other changes from the same scan, upload folders and deployment accounts.");
            steps.Add("Rotate credentials and keys the site uses, because planted code may have read them.");
        }
        else if (TryBuildDependencySteps(request, out var dependencySummary, out var dependencyAutomation))
        {
            summary = dependencySummary;
            automation = dependencyAutomation;
            steps.AddRange(BuildDependencyStepList(request));
        }
        else
        {
            if (VulnerabilityGuidance.ForFinding(request.Cwe, request.Description, request.RuleId, request.Title) is { } guidance)
            {
                var advice = guidance.Cwe == "CWE-798" && Path.GetExtension(request.RelativePath).Equals(".tf", StringComparison.OrdinalIgnoreCase)
                    ? "Replace the literal with a Terraform input variable supplied through an approved secret source, such as TF_VAR_<name> in the execution environment. Mark the variable sensitive, but remember that sensitive values can still be stored in state and plan files; restrict access to those files and use an encrypted state backend. Use ephemeral values or write-only resource arguments only when the Terraform and provider versions and resource support them. Rotate a real exposed credential. Do not merely clear a required resource password or assume application environment-read APIs work in Terraform."
                    : guidance.Guidance;
                steps.Add($"Fix guidance ({guidance.TypeDisplay}): {advice}");
            }

            if (TryBuildSemgrepSteps(request, out var semgrepSummary, out var semgrepAutomation))
            {
                summary = semgrepSummary;
                automation = semgrepAutomation;
                steps.AddRange(BuildSemgrepStepList(request));
            }
            else
            {
                steps.AddRange(BuildGenericSteps(request));
            }
        }

        if (!string.IsNullOrWhiteSpace(request.ScannerRecommendation)
            && !string.Equals(request.ScannerRecommendation.Trim(), summary, StringComparison.OrdinalIgnoreCase))
        {
            steps.Add($"Scanner guidance: {request.ScannerRecommendation.Trim()}");
        }

        steps.Add("Re-run the relevant security scanners for this folder and review their completion and coverage before treating the issue as resolved.");

        var formatted = FormatRecommendationText(priority, summary, steps);

        return new RemediationRecommendation
        {
            Priority = priority,
            SuggestedAutomation = automation,
            Summary = summary,
            Steps = steps,
            FormattedText = formatted
        };
    }

    /// <summary>
    /// Scanner-supplied guidance from a stored recommendation. Engine-formatted text keeps it only as the
    /// "Scanner guidance:" step, so re-evaluating formatted text must recover that step instead of dropping it.
    /// </summary>
    public static string? ScannerGuidance(string? recommendation)
    {
        if (string.IsNullOrWhiteSpace(recommendation)) return null;
        if (!IsFormatted(recommendation)) return recommendation;
        var match = System.Text.RegularExpressions.Regex.Match(recommendation,
            @"^[ \t]*[0-9]+\.[ \t]+Scanner guidance:[ \t]*(?<text>.*?)(?=\r?\n[ \t]*[0-9]+\.[ \t]|\s*\z)",
            System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.Singleline);
        return match.Success && !string.IsNullOrWhiteSpace(match.Groups["text"].Value) ? match.Groups["text"].Value.Trim() : null;
    }

    public static bool IsFormatted(string? text) =>
        !string.IsNullOrWhiteSpace(text)
        && text.TrimStart().StartsWith("[", StringComparison.Ordinal)
        && text.Contains("Recommended actions:", StringComparison.Ordinal);

    private static RemediationRecommendationPriority MapPriority(Severity severity) => severity switch
    {
        Severity.Critical => RemediationRecommendationPriority.Critical,
        Severity.High => RemediationRecommendationPriority.High,
        Severity.Medium => RemediationRecommendationPriority.Medium,
        _ => RemediationRecommendationPriority.Low
    };

    private static string BuildSummary(
        RemediationRecommendationRequest request,
        ref RemediationRecommendationPriority priority)
    {
        if (!string.IsNullOrWhiteSpace(request.Cve))
        {
            priority = Max(priority, RemediationRecommendationPriority.High);
            return $"Address {request.Cve} ({request.Title}).";
        }

        return request.Title;
    }

    private static bool TryBuildDependencySteps(
        RemediationRecommendationRequest request,
        out string summary,
        out FindingRemediationKind automation)
    {
        summary = string.Empty;
        automation = FindingRemediationKind.None;

        if (!DependencyManifestPaths.IsDependencyScanner(request.ScannerName)
            || string.IsNullOrWhiteSpace(request.PackageName))
        {
            return false;
        }

        var fixedVersion = ResolveFixedVersion(request);
        var manifest = DependencyManifestPaths.ResolveManifestRelativePath(request.RelativePath);
        var isEditableManifest = DependencyManifestPaths.IsEditableManifest(request.RelativePath);

        if (isEditableManifest && !string.IsNullOrWhiteSpace(fixedVersion))
        {
            automation = FindingRemediationKind.DependencyVersionBump;
            var from = string.IsNullOrWhiteSpace(request.InstalledVersion)
                ? request.PackageName
                : $"{request.PackageName} {request.InstalledVersion}";
            summary = $"Upgrade {from} to {fixedVersion} or later in {manifest}.";
            return true;
        }

        if (!string.IsNullOrWhiteSpace(fixedVersion))
        {
            summary =
                $"Upgrade {request.PackageName} to {fixedVersion} or later (manifest: {manifest}).";
            return true;
        }

        summary = $"Review dependency {request.PackageName} in {manifest} and apply vendor guidance.";
        return true;
    }

    private static IReadOnlyList<string> BuildDependencyStepList(RemediationRecommendationRequest request)
    {
        var manifest = DependencyManifestPaths.ResolveManifestRelativePath(request.RelativePath);
        var fixedVersion = ResolveFixedVersion(request);
        var steps = new List<string>();

        steps.Add("Confirm the package identity, affected version range and patched releases in the current vendor advisory. A recorded fixed version is scanner evidence, not a claim that the release is still supported or that every newer version is compatible. Choose a supported patched release compatible with the project; do not downgrade an already newer dependency.");
        if (!string.IsNullOrWhiteSpace(fixedVersion))
        {
            steps.Add($"Set {request.PackageName} to version {fixedVersion} or newer in {manifest}.");
            steps.Add("Update lockfiles (for example package-lock.json or composer.lock) and reinstall dependencies.");
            if (DependencyManifestPaths.IsEditableManifest(request.RelativePath))
            {
                steps.Add("Use Apply fix on Vulnerabilities when available to update the manifest automatically.");
            }
        }
        else
        {
            steps.Add($"Inspect {manifest} and transitive dependencies for {request.PackageName}.");
        }

        return steps;
    }

    private static bool TryBuildSemgrepSteps(
        RemediationRecommendationRequest request,
        out string summary,
        out FindingRemediationKind automation)
    {
        summary = string.Empty;
        automation = FindingRemediationKind.None;

        if (!string.Equals(request.ScannerName, "Semgrep", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (DependencyManifestPaths.IsEditableManifest(request.RelativePath))
        {
            return false;
        }

        var ext = Path.GetExtension(request.RelativePath);
        if (request.SemgrepHasFix != true || !SemgrepFixExtensions.Contains(ext))
        {
            summary = $"Review Semgrep rule {request.RuleId} in {request.RelativePath}.";
            return true;
        }

        automation = FindingRemediationKind.SemgrepAutofix;
        var location = request.LineNumber is int line
            ? $"{request.RelativePath}:{line}"
            : request.RelativePath;
        summary = $"Fix Semgrep finding {request.RuleId} in {location}.";
        return true;
    }

    private static IReadOnlyList<string> BuildSemgrepStepList(RemediationRecommendationRequest request)
    {
        var steps = new List<string>
        {
            $"Open {request.RelativePath} and remediate rule {request.RuleId}.",
        };

        if (request.SemgrepHasFix == true && SemgrepFixExtensions.Contains(Path.GetExtension(request.RelativePath)))
        {
            steps.Add("Use Apply fix to run Semgrep autofix when the rule supports it.");
        }

        return steps;
    }

    private static IReadOnlyList<string> BuildGenericSteps(RemediationRecommendationRequest request)
    {
        var steps = new List<string>();

        if (request.Severity is Severity.Critical or Severity.High)
        {
            steps.Add("Treat as high priority: remediate before production deployment.");
        }

        if (!string.IsNullOrWhiteSpace(request.Description)
            && !string.Equals(request.Description, request.Title, StringComparison.Ordinal))
        {
            steps.Add($"Review finding details: {request.Description.Trim()}");
        }
        else
        {
            steps.Add($"Review affected path: {request.RelativePath}.");
        }

        return steps;
    }

    private static string? ResolveFixedVersion(RemediationRecommendationRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.FixedVersion))
        {
            return request.FixedVersion.Trim();
        }

        return DependencyUpgradeVersionHints.TryExtractFromText(request.Description)
            ?? DependencyUpgradeVersionHints.TryExtractFromText(request.ScannerRecommendation);
    }

    private static string FormatRecommendationText(
        RemediationRecommendationPriority priority,
        string summary,
        IReadOnlyList<string> steps)
    {
        var lines = new List<string>
        {
            $"[{priority}] {summary}",
            string.Empty,
            "Recommended actions:"
        };

        for (var i = 0; i < steps.Count; i++)
        {
            lines.Add($"{i + 1}. {steps[i]}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static RemediationRecommendationPriority Max(
        RemediationRecommendationPriority a,
        RemediationRecommendationPriority b) =>
        (RemediationRecommendationPriority)Math.Max((int)a, (int)b);
}

