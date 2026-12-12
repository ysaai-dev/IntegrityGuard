using System.Text.Json;
using System.Text.Json.Serialization;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Scanner.Models;

namespace IntegrityGuard.Scanner.Parsing;

/// <summary>
/// Parses the normalized findings JSON envelope used in fixture tests and internal scanner interchange.
/// External tool adapters (Semgrep, Trivy, etc.) map tool output into this shape before persistence.
/// </summary>
public sealed class NormalizedFindingsJsonParser : IScannerOutputParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string ScannerName => "NormalizedJson";

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            return [];
        }

        var document = JsonSerializer.Deserialize<NormalizedFindingsDocument>(rawOutput, JsonOptions);
        if (document?.Findings is null || document.Findings.Count == 0)
        {
            return [];
        }

        return document.Findings
            .Select(MapFinding)
            .Where(f => !string.IsNullOrWhiteSpace(f.RelativePath))
            .ToList();
    }

    private static NormalizedFinding MapFinding(NormalizedFindingDto dto)
    {
        return new NormalizedFinding
        {
            RuleId = dto.RuleId ?? string.Empty,
            Title = dto.Title ?? string.Empty,
            Description = dto.Description ?? string.Empty,
            Severity = dto.Severity ?? Severity.Informational,
            RelativePath = dto.RelativePath ?? string.Empty,
            LineNumber = dto.LineNumber,
            PackageName = dto.PackageName,
            InstalledVersion = dto.InstalledVersion,
            FixedVersion = dto.FixedVersion,
            Cve = dto.Cve,
            Cwe = dto.Cwe,
            CvssScore = dto.CvssScore,
            Recommendation = dto.Recommendation,
            RawResultJson = dto.RawResultJson
        };
    }

    private sealed class NormalizedFindingsDocument
    {
        public List<NormalizedFindingDto>? Findings { get; set; }
    }

    private sealed class NormalizedFindingDto
    {
        public string? RuleId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public Severity? Severity { get; set; }
        public string? RelativePath { get; set; }
        public int? LineNumber { get; set; }
        public string? PackageName { get; set; }
        public string? InstalledVersion { get; set; }
        public string? FixedVersion { get; set; }
        public string? Cve { get; set; }
        public string? Cwe { get; set; }
        public double? CvssScore { get; set; }
        public string? Recommendation { get; set; }
        public string? RawResultJson { get; set; }
    }
}
