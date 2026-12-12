using IntegrityGuard.Application.Branding;
using System.Text;
using IntegrityGuard.Application.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IntegrityGuard.Reporting;

public static class RemediationHistoryExportBuilder
{
    static RemediationHistoryExportBuilder()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] BuildPdf(IReadOnlyList<RemediationHistoryListItem> items, DateTime generatedUtc)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(8));

                page.Header().Column(column =>
                {
                    column.Item().Text("IntegrityGuard — Applied fix history").FontSize(16).SemiBold();
                    column.Item().Text(ProductBrand.DisplayName).FontSize(10).FontColor(Colors.Grey.Darken1);
                    column.Item().Text($"Generated {generatedUtc.ToLocalTime():f}").FontColor(Colors.Grey.Darken1);
                    column.Item().PaddingTop(4).Text($"{items.Count} fix attempt(s)").FontSize(10).FontColor(Colors.Grey.Darken2);
                });

                page.Content().PaddingVertical(8).Column(column =>
                {
                    if (items.Count == 0)
                    {
                        column.Item().Text("No fix attempts recorded yet.").FontColor(Colors.Grey.Darken1);
                        return;
                    }

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(72);
                            columns.ConstantColumn(52);
                            columns.RelativeColumn(1.2f);
                            columns.ConstantColumn(52);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1f);
                            columns.RelativeColumn(2.5f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("When").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Result").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Target").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Scanner").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Location").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Rule").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Kind").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Message").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text("Applied by").SemiBold();
                        });

                        foreach (var item in items)
                        {
                            BodyCell(table, item.AppliedDisplay);
                            ResultCell(table, item);
                            BodyCell(table, item.TargetName);
                            BodyCell(table, item.Scanner);
                            BodyCell(table, item.LocationDisplay);
                            BodyCell(table, item.RuleId);
                            BodyCell(table, item.RemediationKind);
                            BodyCell(table, item.RecheckDisplay is { } recheck ? item.Message + "\nRecheck: " + recheck : item.Message);
                            BodyCell(table, item.AppliedBy);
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

    public static string BuildCsv(IReadOnlyList<RemediationHistoryListItem> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",",
            "When",
            "Result",
            "Target",
            "Scanner",
            "Location",
            "Rule",
            "Kind",
            "Message",
            "Backup directory",
            "Applied by",
            "Recheck"));

        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                Csv(item.AppliedDisplay),
                Csv(item.OutcomeDisplay),
                Csv(item.TargetName),
                Csv(item.Scanner),
                Csv(item.LocationDisplay),
                Csv(item.RuleId),
                Csv(item.RemediationKind),
                Csv(item.Message),
                Csv(item.BackupDirectory),
                Csv(item.AppliedBy),
                Csv(item.RecheckDisplay)));
        }

        return sb.ToString();
    }

    private static void BodyCell(TableDescriptor table, string? text) =>
        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(text ?? string.Empty);

    private static void ResultCell(TableDescriptor table, RemediationHistoryListItem item)
    {
        var cell = table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3);
        var text = cell.Text(item.OutcomeDisplay).SemiBold();
        text.FontColor(item.Success ? "#059669" : "#DC2626");
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var needsQuotes = value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r');
        var escaped = value.Replace("\"", "\"\"", StringComparison.Ordinal);
        return needsQuotes ? $"\"{escaped}\"" : escaped;
    }
}
