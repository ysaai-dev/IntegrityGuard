using System.Text.Json;
using System.Text.Json.Serialization;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Reporting;

public static class ScanFindingsAttachmentBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string BuildJson(ScanReportData data, DateTime generatedUtc)
    {
        var payload = new FindingsAttachmentDocument
        {
            ScanId = data.ScanId,
            TargetName = data.TargetName,
            TargetRootPath = data.TargetRootPath,
            GeneratedUtc = generatedUtc,
            VulnerabilityCount = data.VulnerabilityCount,
            FixAttempts = data.FixAttempts,
            VerificationHistory = data.VerificationHistory,
            Findings = data.Findings.Select(f => new FindingAttachmentRow
            {
                Scanner = f.Scanner,
                Severity = f.Severity,
                RuleId = f.RuleId,
                Title = f.Title,
                RelativePath = f.RelativePath,
                LineNumber = f.LineNumber,
                Cve = f.Cve,
                PackageName = f.PackageName,
                Recommendation = f.Recommendation,
                ReviewDetails = f.ReviewDetails,
                VerificationDetails = f.VerificationDetails
            }).ToList()
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private sealed class FindingsAttachmentDocument
    {
        public Guid ScanId { get; set; }
        public string TargetName { get; set; } = string.Empty;
        public string TargetRootPath { get; set; } = string.Empty;
        public DateTime GeneratedUtc { get; set; }
        public int VulnerabilityCount { get; set; }
        public IReadOnlyList<ScanReportActivityRow> FixAttempts { get; set; } = [];
        public IReadOnlyList<ScanReportActivityRow> VerificationHistory { get; set; } = [];
        public List<FindingAttachmentRow> Findings { get; set; } = [];
    }

    private sealed class FindingAttachmentRow
    {
        public string Scanner { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string RuleId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public int? LineNumber { get; set; }
        public string? Cve { get; set; }
        public string? PackageName { get; set; }
        public string? Recommendation { get; set; }
        public string ReviewDetails { get; set; } = "";
        public string VerificationDetails { get; set; } = "";
    }
}
