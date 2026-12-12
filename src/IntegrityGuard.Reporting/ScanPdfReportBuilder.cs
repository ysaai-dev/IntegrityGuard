using IntegrityGuard.Application.Branding;
using IntegrityGuard.Application.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IntegrityGuard.Reporting;

public static class ScanPdfReportBuilder
{
    static ScanPdfReportBuilder()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Build(ScanReportData data, DateTime generatedUtc)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(column =>
                {
                    column.Item().Text("IntegrityGuard Scan Report").FontSize(18).SemiBold();
                    column.Item().Text(ProductBrand.DisplayName).FontSize(10).FontColor(Colors.Grey.Darken1);
                    column.Item().Text($"Generated {generatedUtc.ToLocalTime():f}").FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingVertical(12).Column(column =>
                {
                    column.Spacing(8);
                    column.Item().Text("Scan summary").FontSize(14).SemiBold();
                    column.Item().Element(c => SummaryTable(c, data));

                    column.Item().PaddingTop(8).Text("Change counts").FontSize(12).SemiBold();
                    column.Item().Text(
                        $"Added {data.AddedCount} · Modified {data.ModifiedCount} · Deleted {data.DeletedCount} · " +
                        $"Renamed {data.RenamedCount} · Permissions {data.PermissionChangedCount} · " +
                        $"Unchanged {data.UnchangedCount} · Errors {data.ErrorCount} · Findings {data.VulnerabilityCount}");

                    column.Item().Text("Findings are saved scan results. Review decisions and latest verification are evaluated at report generation. Accepted risk and false positive are not fixes; fix-attempt success is not independent verification.").FontSize(9).FontColor(Colors.Grey.Darken1);
                    column.Item().PaddingTop(12).Text($"Security findings ({data.Findings.Count})").FontSize(14).SemiBold();

                    if (data.Findings.Count == 0)
                    {
                        column.Item().Text("No vulnerability findings recorded for this scan.")
                            .FontColor(Colors.Grey.Darken1);
                    }
                    else
                    {
                        foreach (var finding in data.Findings)
                        {
                            column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(detail =>
                            {
                                detail.Spacing(5);
                                detail.Item().Text($"{finding.Severity} · {finding.Scanner} · {finding.Title}").SemiBold();
                                detail.Item().Text($"Rule: {finding.RuleId} · Path: {BuildFindingPath(finding)}").FontSize(9);
                                detail.Item().Text(BuildFindingSummary(finding));
                            });
                        }
                    }

                    AppendActivities(column, "Applied fix attempts", data.FixAttempts);
                    AppendActivities(column, "Verification history", data.VerificationHistory);
                    column.Item().EnsureSpace(110).PaddingTop(12).Text($"File changes ({data.Changes.Count})").FontSize(14).SemiBold();

                    if (data.Changes.Count == 0)
                    {
                        column.Item().Text("No file changes recorded for this scan.").FontColor(Colors.Grey.Darken1);
                    }
                    else
                    {
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(56);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Type").SemiBold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Path").SemiBold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Details").SemiBold();
                            });

                            foreach (var change in data.Changes)
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4)
                                    .Text(change.ChangeType);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4)
                                    .Text(change.RelativePath);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4)
                                    .Text(BuildChangeDetails(change));
                            }
                        });
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("IntegrityGuard · Scan ");
                    text.Span(data.ScanId.ToString()).FontSize(8);
                    text.Span(" · Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void AppendActivities(ColumnDescriptor column, string title, IReadOnlyList<ScanReportActivityRow> rows)
    {
        column.Item().EnsureSpace(140).PaddingTop(12).Text($"{title} ({rows.Count})").FontSize(14).SemiBold();
        if (rows.Count == 0) column.Item().Text("No records for this scan.").FontColor(Colors.Grey.Darken1);
        foreach (var row in rows)
        {
            column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(activity =>
            {
                activity.Item().Text(row.Subject).SemiBold();
                activity.Item().Text($"{row.RecordedUtc.ToLocalTime():g} · {row.Actor}").FontSize(9);
                activity.Item().Text(row.Outcome);
                if (!string.IsNullOrWhiteSpace(row.Details)) activity.Item().Text(row.Details).FontSize(9);
            });
        }
    }

    private static void SummaryTable(IContainer container, ScanReportData data)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(110);
                columns.RelativeColumn();
            });

            AddRow(table, "Monitored folder", data.TargetName);
            AddRow(table, "Root path", data.TargetRootPath);
            AddRow(table, "Scan started", data.ScanStartedUtc.ToLocalTime().ToString("f"));
            AddRow(table, "Scan completed", data.ScanCompletedUtc?.ToLocalTime().ToString("f") ?? "—");
            AddRow(table, "Status", data.ScanStatus);
            AddRow(table, "Baseline ID", data.BaselineId?.ToString() ?? "Not applicable — security-only scan");
        });
    }

    private static void AddRow(TableDescriptor table, string label, string value)
    {
        table.Cell().PaddingVertical(2).Text(label).FontColor(Colors.Grey.Darken1);
        table.Cell().PaddingVertical(2).Text(value);
    }

    private static string BuildFindingPath(ScanReportFindingRow finding)
    {
        return finding.LineNumber is int line
            ? $"{finding.RelativePath}:{line}"
            : finding.RelativePath;
    }

    private static string BuildFindingSummary(ScanReportFindingRow finding)
    {
        var lines = new List<string> { $"{finding.RuleId}: {finding.Title}" };
        var fix = !string.IsNullOrWhiteSpace(finding.Recommendation)
            ? finding.Recommendation
            : finding.Description;
        if (!string.IsNullOrWhiteSpace(fix))
        {
            lines.Add($"Fix: {fix}");
        }

        if (!string.IsNullOrWhiteSpace(finding.PackageName) || !string.IsNullOrWhiteSpace(finding.Cve))
        {
            var pkg = string.Join(" · ", new[] { finding.PackageName, finding.Cve }.Where(s => !string.IsNullOrWhiteSpace(s)));
            lines.Add(pkg);
        }

        lines.Add("Review decision and notes: " + finding.ReviewDetails);
        lines.Add("Latest verification: " + finding.VerificationDetails);
        return string.Join("\n", lines);
    }

    private static string BuildChangeDetails(ScanReportChangeRow change)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(change.PreviousRelativePath))
        {
            parts.Add($"From: {change.PreviousRelativePath}");
        }

        if (!string.IsNullOrWhiteSpace(change.SizeSummary))
        {
            parts.Add(change.SizeSummary);
        }

        if (!string.IsNullOrWhiteSpace(change.CurrentHash))
        {
            parts.Add($"Hash: {ShortHash(change.CurrentHash)}");
        }

        return parts.Count == 0 ? "—" : string.Join(" · ", parts);
    }

    private static string ShortHash(string? hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
        {
            return "—";
        }

        return hash.Length <= 16 ? hash : hash[..16] + "…";
    }
}
