using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Recommendations;

namespace IntegrityGuard.Application.Remediation;

/// <summary>Scanner-reported details and vulnerability-type guidance attached to an AI repair request.</summary>
public static class FindingScannerDetails
{
    public static IReadOnlyList<AiFindingField> Fields(
        string? cwe, string ruleId, string title, string description, string? packageName, ScannerEvidence evidence)
    {
        var fields = new List<AiFindingField>();
        var cwes = VulnerabilityGuidance.CweIds(cwe).Concat(evidence.Cwes.SelectMany(VulnerabilityGuidance.CweIds)).Distinct().ToArray();
        var guidance = string.IsNullOrWhiteSpace(packageName)
            ? VulnerabilityGuidance.ForFinding(string.Join(" ", cwes), evidence.Message ?? description, ruleId, title, evidence.VulnerabilityClass)
            : null;

        if (guidance is not null)
        {
            fields.Add(new("Vulnerability type", guidance.TypeDisplay));
            fields.Add(new("Fix guidance", guidance.Guidance));
        }
        else if (cwes.Length > 0)
        {
            fields.Add(new("Vulnerability type", string.Join(", ", cwes)));
        }

        if (!string.IsNullOrWhiteSpace(evidence.Message)
            && !string.Equals(evidence.Message.Trim(), description.Trim(), StringComparison.Ordinal))
        {
            fields.Add(new("Scanner message", evidence.Message.Trim()));
        }

        if (evidence.FlaggedLines is { } lines) fields.Add(new("Flagged lines", lines));
        if ((evidence.SuggestedFix ?? evidence.Resolution) is { } fix) fields.Add(new("Scanner suggested fix", fix));
        if (evidence.References.Count > 0) fields.Add(new("References", string.Join("\n", evidence.References)));
        return fields;
    }
}
