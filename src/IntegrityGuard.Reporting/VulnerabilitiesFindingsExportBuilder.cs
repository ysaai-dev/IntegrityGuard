using IntegrityGuard.Application.Branding;
using System.Globalization;
using System.Text;
using IntegrityGuard.Application.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IntegrityGuard.Reporting;

public static class VulnerabilitiesFindingsExportBuilder
{
    static VulnerabilitiesFindingsExportBuilder()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] BuildPdf(
        string filterSummary,
        IReadOnlyList<ScanReportFindingRow> findings,
        DateTime generatedUtc,
        VulnerabilityFindingsPdfSummary? summary = null)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Column(column =>
                {
                    column.Item().Text("IntegrityGuard — Vulnerability findings").FontSize(16).SemiBold();
                    column.Item().Text(ProductBrand.DisplayName).FontSize(10).FontColor(Colors.Grey.Darken1);
                    column.Item().Text($"Generated {generatedUtc.ToLocalTime():f}").FontColor(Colors.Grey.Darken1);
                    if (!string.IsNullOrWhiteSpace(filterSummary))
                    {
                        column.Item().PaddingTop(4).Text(filterSummary).FontSize(10).FontColor(Colors.Grey.Darken2);
                    }
                });

                page.Content().PaddingVertical(8).Column(column =>
                {
                    if (summary is not null)
                    {
                        column.Item().Element(container => ComposeSummaryCard(container, summary));
                        column.Item().PaddingTop(10);
                    }

                    column.Item().Text($"Findings ({findings.Count})").FontSize(12).SemiBold();

                    if (findings.Count == 0)
                    {
                        column.Item().Text("No rows match the current table and scanner filters.")
                            .FontColor(Colors.Grey.Darken1);
                        return;
                    }

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(48);
                            columns.ConstantColumn(52);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Sev").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Scanner").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Rule / title").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Location").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("CVE / package").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("How to fix").SemiBold();
                        });

                        foreach (var finding in findings)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3)
                                .Text(finding.Severity);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3)
                                .Text(finding.Scanner);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3)
                                .Text($"{finding.RuleId}\n{finding.Title}");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3)
                                .Text(BuildPath(finding));
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3)
                                .Text(BuildCvePackage(finding));
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3)
                                .Text(finding.Recommendation ?? finding.Description);
                            table.Cell().ColumnSpan(6).Background(Colors.Grey.Lighten4).Padding(5).Column(review =>
                            {
                                review.Item().Text($"Review status: {finding.ReviewStatus ?? "Open"}").SemiBold();
                                review.Item().Text($"Reason: {finding.ReviewReason ?? "No review reason recorded."}");
                                review.Item().Text($"Actions taken: {finding.ActionsTaken ?? "No fix attempts or rechecks recorded for this finding."}");
                                review.Item().Text($"Latest verification: {finding.VerificationDetails}");
                            });
                        }
                    });
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    public static string BuildCsv(IReadOnlyList<VulnerabilityFindingCsvRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",",
            "Severity",
            "Scanner",
            "Target",
            "Integrity scan",
            "Rule",
            "Title",
            "Location",
            "Line",
            "CVE",
            "Package",
            "Installed version",
            "Fixed version",
            "How to fix",
            "Description",
            "Review status",
            "Review reason",
            "Actions taken",
            "Latest verification"));

        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(row.Severity),
                Csv(row.Scanner),
                Csv(row.TargetName),
                Csv(row.IntegrityScanDisplay),
                Csv(row.RuleId),
                Csv(row.Title),
                Csv(row.RelativePath),
                Csv(row.LineNumber?.ToString(CultureInfo.InvariantCulture)),
                Csv(row.Cve),
                Csv(row.PackageName),
                Csv(row.InstalledVersion),
                Csv(row.FixedVersion),
                Csv(row.HowToFix),
                Csv(row.Description),
                Csv(row.ReviewStatus),
                Csv(row.ReviewReason),
                Csv(row.ActionsTaken),
                Csv(row.LatestVerification)));
        }

        return sb.ToString();
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Keep exported text, including user-entered reasons, inert when opened in Excel.
        var trimmed = value.AsSpan().TrimStart();
        if (value[0] is '\t' or '\r' or '\n' ||
            (!trimmed.IsEmpty && trimmed[0] is '=' or '+' or '-' or '@'))
            value = "'" + value;

        var needsQuotes = value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r');
        var escaped = value.Replace("\"", "\"\"", StringComparison.Ordinal);
        return needsQuotes ? $"\"{escaped}\"" : escaped;
    }

    private static string BuildPath(ScanReportFindingRow finding) =>
        finding.LineNumber is int line ? $"{finding.RelativePath}:{line}" : finding.RelativePath;

    private static string BuildCvePackage(ScanReportFindingRow finding)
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

    private static void ComposeSummaryCard(IContainer container, VulnerabilityFindingsPdfSummary summary)
    {
        container
            .Background(Colors.Grey.Lighten4)
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(10)
            .Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text("Vulnerability Summary").FontSize(11).SemiBold();
                    row.RelativeItem().AlignRight().Text(summary.ScopeDisplay).FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                column.Item().PaddingTop(8).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.ConstantColumn(8);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    WriteSummaryMetric(table.Cell(), summary.DistinctIssuesCount.ToString(CultureInfo.InvariantCulture), "Distinct Issues", null);
                    WriteSummaryMetric(table.Cell(), summary.LatestScanCount.ToString(CultureInfo.InvariantCulture), summary.LatestScanLabel, null);
                    WriteSummaryMetric(table.Cell(), summary.ScannersSelectedCount.ToString(CultureInfo.InvariantCulture), "Scanners", null);
                    table.Cell();
                    WriteSummaryMetric(table.Cell(), summary.CriticalCount.ToString(CultureInfo.InvariantCulture), "Critical", "#DC3545");
                    WriteSummaryMetric(table.Cell(), summary.HighCount.ToString(CultureInfo.InvariantCulture), "High", "#EA7528");
                    WriteSummaryMetric(table.Cell(), summary.MediumCount.ToString(CultureInfo.InvariantCulture), "Medium", "#B98617");
                    WriteSummaryMetric(table.Cell(), summary.LowCount.ToString(CultureInfo.InvariantCulture), "Low", "#2563EB");
                });

                if (summary.InformationalCount > 0)
                {
                    column.Item().PaddingTop(4).Text(
                            $"Informational: {summary.InformationalCount.ToString(CultureInfo.InvariantCulture)}")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Darken1);
                }

                if (summary.ShowMergedNote)
                {
                    column.Item().PaddingTop(6).Text(
                            "Merged results: newest finding takes precedence for each rule, file path, and line.")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Darken1);
                }

                if (!string.IsNullOrWhiteSpace(summary.TableFilterNote))
                {
                    column.Item().PaddingTop(4).Text(summary.TableFilterNote)
                        .FontSize(8)
                        .FontColor(Colors.Grey.Darken2);
                }
            });
    }

    private static void WriteSummaryMetric(IContainer cell, string value, string label, string? valueColorHex)
    {
        cell.Padding(2).Column(column =>
        {
            var valueItem = column.Item().AlignCenter().Text(value).SemiBold().FontSize(13);
            if (!string.IsNullOrEmpty(valueColorHex))
            {
                valueItem.FontColor(valueColorHex);
            }

            column.Item().AlignCenter().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
        });
    }
}

public sealed class VulnerabilityFindingCsvRow
{
    public required string Severity { get; init; }
    public required string Scanner { get; init; }
    public required string TargetName { get; init; }
    public required string IntegrityScanDisplay { get; init; }
    public required string RuleId { get; init; }
    public required string Title { get; init; }
    public required string RelativePath { get; init; }
    public int? LineNumber { get; init; }
    public string? Cve { get; init; }
    public string? PackageName { get; init; }
    public string? InstalledVersion { get; init; }
    public string? FixedVersion { get; init; }
    public required string HowToFix { get; init; }
    public required string Description { get; init; }
    public string ReviewStatus { get; init; } = "Open";
    public string? ReviewReason { get; init; }
    public string? ActionsTaken { get; init; }
    public string? LatestVerification { get; init; }
}
