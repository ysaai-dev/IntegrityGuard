using System.Net;
using System.Text;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Reporting;

public static class ScanHtmlReportBuilder
{
    public static string Build(ScanReportData data, DateTime generatedUtc)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"utf-8\" />");
        sb.AppendLine($"  <meta name=\"integrityguard-scan-id\" content=\"{data.ScanId}\" />");
        sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
        sb.AppendLine($"  <title>IntegrityGuard by YSAAI Report — {Encode(data.TargetName)}</title>");
        sb.AppendLine("  <style>");
        sb.AppendLine(Css);
        sb.AppendLine("body { max-width: 1200px; margin: auto; } .decision-grid { display:grid; grid-template-columns:2fr 1fr; gap:24px; background:#f8fafc; padding:16px; border-radius:8px; } h4 { margin:12px 0 6px; } .finding p { overflow-wrap:anywhere; } @media(max-width:700px) { .decision-grid { grid-template-columns:1fr; } }");
        sb.AppendLine("td, th { overflow-wrap: anywhere; } article { border-top: 1px solid #e2e8f0; padding-top: 12px; } .card { overflow-x: auto; }");
        sb.AppendLine("  </style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine("  <header class=\"header\">");
        sb.AppendLine("    <h1>IntegrityGuard Scan Report</h1><p class=\"subtitle\">by YSAAI</p>");
        sb.AppendLine($"    <p class=\"subtitle\">Generated {Encode(generatedUtc.ToLocalTime().ToString("f"))}</p>");
        sb.AppendLine("  </header>");

        sb.AppendLine("  <section class=\"card\">");
        sb.AppendLine("    <h2>Scan summary</h2>");
        sb.AppendLine("    <dl class=\"meta\">");
        AppendMeta(sb, "Monitored folder", data.TargetName);
        AppendMeta(sb, "Root path", data.TargetRootPath);
        AppendMeta(sb, "Scan started", data.ScanStartedUtc.ToLocalTime().ToString("f"));
        AppendMeta(sb, "Scan completed", data.ScanCompletedUtc?.ToLocalTime().ToString("f") ?? "—");
        AppendMeta(sb, "Status", data.ScanStatus);
        AppendMeta(sb, "Baseline ID", data.BaselineId?.ToString() ?? "Not applicable — security-only scan");
        AppendMeta(sb, "Scan ID", data.ScanId.ToString());
        sb.AppendLine("    </dl>");
        sb.AppendLine("    <div class=\"stats\">");
        AppendStat(sb, "Added", data.AddedCount, "added");
        AppendStat(sb, "Modified", data.ModifiedCount, "modified");
        AppendStat(sb, "Deleted", data.DeletedCount, "deleted");
        AppendStat(sb, "Renamed", data.RenamedCount, "renamed");
        AppendStat(sb, "Permissions", data.PermissionChangedCount, "permissions");
        AppendStat(sb, "Unchanged", data.UnchangedCount, "unchanged");
        AppendStat(sb, "Errors", data.ErrorCount, "errors");
        AppendStat(sb, "Findings", data.VulnerabilityCount, "findings");
        sb.AppendLine("    </div>");
        sb.AppendLine("  </section>");

        sb.AppendLine("  <p class=\"subtitle\">Findings describe the selected scan's saved security results. Review decisions and latest verification are evaluated when this report is generated. Accepted risk and false positive are review decisions, not fixes. A successful fix attempt is not independent verification.</p>");
        sb.AppendLine("  <section class=\"card\">");
        sb.AppendLine($"    <h2>Security findings ({data.Findings.Count})</h2>");
        if (data.Findings.Count == 0)
        {
            sb.AppendLine("    <p class=\"empty\">No vulnerability findings recorded for this scan. Install and enable scanners in Settings (Semgrep, Trivy, Dependency-Check).</p>");
        }
        else
        {
            foreach (var finding in data.Findings)
            {
                sb.AppendLine($"<article class=\"finding\"><h3><span class=\"badge badge-{SeverityBadgeClass(finding.Severity)}\">{Encode(finding.Severity)}</span> {Encode(finding.Title)}</h3>");
                sb.AppendLine($"<p><strong>Scanner:</strong> {Encode(finding.Scanner)} · <strong>Rule:</strong> {Encode(finding.RuleId)}</p>");
                sb.AppendLine($"<p><strong>Path:</strong> {Encode(finding.RelativePath)} · <strong>Line:</strong> {finding.LineNumber?.ToString() ?? "—"} · <strong>Package / CVE:</strong> {Encode(BuildPackageCveCell(finding))}</p>");
                sb.AppendLine($"<h4>How to fix (recommendation)</h4><p style=\"white-space:pre-line\">{Encode(BuildHowToFixCell(finding))}</p>");
                sb.AppendLine($"<div class=\"decision-grid\"><div><h4>Review decision and notes</h4><p style=\"white-space:pre-line\">{Encode(finding.ReviewDetails)}</p></div><div><h4>Latest verification</h4><p>{Encode(finding.VerificationDetails)}</p></div></div></article>");
            }
        }

        sb.AppendLine("  </section>");

        sb.AppendLine("  <section class=\"card\">");
        sb.AppendLine($"    <h2>File changes ({data.Changes.Count})</h2>");
        if (data.Changes.Count == 0)
        {
            sb.AppendLine("    <p class=\"empty\">No file changes recorded for this scan.</p>");
        }
        else
        {
            sb.AppendLine("    <table>");
            sb.AppendLine("      <thead><tr><th>Type</th><th>Path</th><th>Previous path</th><th>Baseline hash</th><th>Current hash</th><th>Size</th></tr></thead>");
            sb.AppendLine("      <tbody>");
            foreach (var change in data.Changes)
            {
                sb.AppendLine("        <tr>");
                sb.AppendLine($"          <td><span class=\"badge badge-{BadgeClass(change.ChangeType)}\">{Encode(change.ChangeType)}</span></td>");
                sb.AppendLine($"          <td class=\"path\">{Encode(change.RelativePath)}</td>");
                sb.AppendLine($"          <td class=\"path\">{Encode(change.PreviousRelativePath ?? "—")}</td>");
                sb.AppendLine($"          <td class=\"mono\">{Encode(ShortHash(change.BaselineHash))}</td>");
                sb.AppendLine($"          <td class=\"mono\">{Encode(ShortHash(change.CurrentHash))}</td>");
                sb.AppendLine($"          <td>{Encode(change.SizeSummary ?? "—")}</td>");
                sb.AppendLine("        </tr>");
            }

            sb.AppendLine("      </tbody>");
            sb.AppendLine("    </table>");
        }

        sb.AppendLine("  </section>");
        AppendActivities(sb, "Applied fix attempts", data.FixAttempts);
        AppendActivities(sb, "Verification history", data.VerificationHistory);
        sb.AppendLine("  <footer class=\"footer\">IntegrityGuard by YSAAI — File Integrity Monitoring • Vulnerability Scanning • Guided Remediation</footer>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        return sb.ToString();
    }

    private static void AppendActivities(StringBuilder sb, string title, IReadOnlyList<ScanReportActivityRow> rows)
    {
        sb.AppendLine($"<section class=\"card\"><h2>{Encode(title)} ({rows.Count})</h2>");
        if (rows.Count == 0) sb.AppendLine("<p>No records for this scan.</p>");
        foreach (var row in rows)
            sb.AppendLine($"<article><h3>{Encode(row.Subject)}</h3><p>{Encode(row.RecordedUtc.ToLocalTime().ToString("g"))} · {Encode(row.Actor)}</p><p><strong>{Encode(row.Outcome)}</strong></p><p>{Encode(row.Details)}</p></article>");
        sb.AppendLine("</section>");
    }

    private static void AppendMeta(StringBuilder sb, string label, string value)
    {
        sb.AppendLine($"      <dt>{Encode(label)}</dt><dd>{Encode(value)}</dd>");
    }

    private static void AppendStat(StringBuilder sb, string label, int count, string cssClass)
    {
        sb.AppendLine($"      <div class=\"stat stat-{cssClass}\"><span class=\"stat-value\">{count}</span><span class=\"stat-label\">{Encode(label)}</span></div>");
    }

    private static string SeverityBadgeClass(string severity) =>
        severity.ToUpperInvariant() switch
        {
            "CRITICAL" => "deleted",
            "HIGH" => "modified",
            "MEDIUM" => "permissions",
            "LOW" => "renamed",
            _ => "neutral"
        };

    private static string BadgeClass(string changeType) =>
        changeType.ToUpperInvariant() switch
        {
            "ADDED" => "added",
            "MODIFIED" => "modified",
            "DELETED" => "deleted",
            "RENAMED" => "renamed",
            "PERMISSIONCHANGED" or "PERMISSION CHANGED" or "PERMISSIONS" => "permissions",
            _ => "neutral"
        };

    private static string ShortHash(string? hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
        {
            return "—";
        }

        return hash.Length <= 16 ? hash : hash[..16] + "…";
    }

    private static string BuildPackageCveCell(ScanReportFindingRow finding)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(finding.PackageName))
        {
            parts.Add(finding.PackageName);
        }

        if (!string.IsNullOrWhiteSpace(finding.Cve))
        {
            parts.Add(finding.Cve);
        }

        return parts.Count == 0 ? "—" : string.Join(" · ", parts);
    }

    private static string BuildHowToFixCell(ScanReportFindingRow finding)
    {
        if (!string.IsNullOrWhiteSpace(finding.Recommendation))
        {
            return finding.Recommendation;
        }

        if (!string.IsNullOrWhiteSpace(finding.Description))
        {
            return finding.Description;
        }

        return "—";
    }

    private static string Encode(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    private const string Css = """
        body { font-family: Segoe UI, system-ui, sans-serif; background: #f8fafc; color: #0f172a; margin: 0; padding: 24px; line-height: 1.5; }
        .header { margin-bottom: 24px; }
        .header h1 { margin: 0 0 8px; font-size: 1.75rem; }
        .subtitle { margin: 0; color: #64748b; }
        .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 20px 24px; margin-bottom: 20px; }
        .card h2 { margin: 0 0 16px; font-size: 1.125rem; }
        .meta { display: grid; grid-template-columns: 160px 1fr; gap: 8px 16px; margin: 0 0 20px; }
        .meta dt { color: #64748b; margin: 0; }
        .meta dd { margin: 0; word-break: break-all; }
        .stats { display: flex; flex-wrap: wrap; gap: 12px; }
        .stat { min-width: 88px; padding: 12px; border-radius: 8px; background: #f1f5f9; text-align: center; }
        .stat-value { display: block; font-size: 1.5rem; font-weight: 600; }
        .stat-label { font-size: 0.75rem; color: #64748b; text-transform: uppercase; letter-spacing: 0.04em; }
        .stat-added { background: #dcfce7; }
        .stat-modified { background: #fef3c7; }
        .stat-deleted { background: #fee2e2; }
        .stat-findings { background: #fce7f3; }
        table { width: 100%; border-collapse: collapse; font-size: 0.875rem; }
        th, td { border-bottom: 1px solid #e2e8f0; padding: 8px 10px; text-align: left; vertical-align: top; }
        th { background: #f8fafc; color: #64748b; font-weight: 600; }
        .path { word-break: break-all; max-width: 280px; }
        .mono { font-family: Consolas, monospace; font-size: 0.8rem; color: #475569; }
        .badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 0.7rem; font-weight: 600; }
        .badge-added { background: #bbf7d0; color: #166534; }
        .badge-modified { background: #fde68a; color: #92400e; }
        .badge-deleted { background: #fecaca; color: #991b1b; }
        .badge-renamed { background: #ddd6fe; color: #5b21b6; }
        .badge-permissions { background: #e0e7ff; color: #3730a3; }
        .badge-neutral { background: #e2e8f0; color: #475569; }
        .empty { color: #64748b; margin: 0; }
        .footer { text-align: center; color: #94a3b8; font-size: 0.875rem; margin-top: 32px; }
        """;
}
