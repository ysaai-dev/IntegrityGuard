using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Scanner.Models;
using IntegrityGuard.Scanner.Parsing;

namespace IntegrityGuard.Scanner.Semgrep;

public sealed class SemgrepJsonOutputParser : IScannerOutputParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string ScannerName => "Semgrep";

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput)
    {
        return Parse(rawOutput, targetRootPath: null);
    }

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput, string? targetRootPath)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            throw new InvalidDataException("Semgrep returned no JSON results. No clean scan was established.");
        }

        var root = string.IsNullOrWhiteSpace(targetRootPath)
            ? null
            : Path.GetFullPath(targetRootPath);

        var findings = new List<NormalizedFinding>();
        try
        {
            using var document = JsonDocument.Parse(rawOutput);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("results", out var results)
                || results.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException("Semgrep output did not contain a results array. No clean scan was established.");
            }

            foreach (var element in results.EnumerateArray())
            {
                if (element.Deserialize<SemgrepResultDto>(JsonOptions) is not { } result)
                {
                    throw new InvalidDataException("Semgrep returned an invalid result entry. No clean scan was established.");
                }

                var finding = MapResult(result, root, StoredResult(element));
                if (string.IsNullOrWhiteSpace(finding.RelativePath) || string.IsNullOrWhiteSpace(finding.RuleId))
                    throw new InvalidDataException("Semgrep returned a finding without a file path or rule ID. No clean scan was established.");
                findings.Add(finding);
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Semgrep result JSON could not be imported. No clean scan was established.",error);
        }

        return findings;
    }

    /// <summary>
    /// The scanner's own result (rule message, metadata, fix, location) without copies of matched source,
    /// which can contain the very secret a rule reports.
    /// </summary>
    private static string StoredResult(JsonElement element)
    {
        var node = JsonNode.Parse(element.GetRawText())!.AsObject();
        if (node["extra"] is JsonObject extra)
        {
            extra.Remove("lines");
            extra.Remove("metavars");
            extra.Remove("dataflow_trace");
        }

        return node.ToJsonString();
    }

    /// <summary>Semgrep prefixes rules from a local config file with that file's folder path; bundled rules keep their declared id.</summary>
    public static string? RuleId(string? checkId)
    {
        if (checkId is null || checkId.StartsWith(BundledRulePrefix, StringComparison.Ordinal)) return checkId;
        var bundled = checkId.LastIndexOf("." + BundledRulePrefix, StringComparison.Ordinal);
        return bundled < 0 ? checkId : checkId[(bundled + 1)..];
    }

    public const string BundledRulePrefix = "integrityguard.";

    private static NormalizedFinding MapResult(SemgrepResultDto result, string? targetRootPath, string rawJson)
    {
        var relativePath = ToRelativePath(result.Path ?? string.Empty, targetRootPath);
        var extra = result.Extra;
        var metadata = extra?.Metadata;

        var title = metadata?.ShortDescription;
        if (string.IsNullOrWhiteSpace(title))
        {
            title = RuleId(result.CheckId) ?? "Semgrep finding";
        }

        var description = extra?.Message ?? string.Empty;
        var severity = MapSeverity(extra?.Severity, metadata?.Impact);

        string? cwe = null;
        if (metadata is { } details)
            cwe = details.Cwe.ValueKind == JsonValueKind.String ? details.Cwe.GetString()
                : details.Cwe.ValueKind == JsonValueKind.Array
                    ? details.Cwe.EnumerateArray().Where(v=>v.ValueKind==JsonValueKind.String).Select(v=>v.GetString()).FirstOrDefault(v=>!string.IsNullOrWhiteSpace(v))
                    : null;

        return new NormalizedFinding
        {
            RuleId = RuleId(result.CheckId) ?? string.Empty,
            Title = title,
            Description = description,
            Severity = severity,
            RelativePath = relativePath,
            LineNumber = result.Start?.Line,
            Cwe = cwe,
            Recommendation = extra?.Fix,
            RawResultJson = rawJson
        };
    }

    internal static string ToRelativePath(string path, string? targetRootPath)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var normalized = path.Replace('/', Path.DirectorySeparatorChar);
        if (string.IsNullOrWhiteSpace(targetRootPath))
        {
            return normalized.Replace('\\', '/');
        }

        try
        {
            var fullPath = Path.IsPathRooted(normalized)
                ? Path.GetFullPath(normalized)
                : Path.GetFullPath(Path.Combine(targetRootPath, normalized));

            var root = Path.GetFullPath(targetRootPath);
            if (fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetRelativePath(root, fullPath).Replace('\\', '/');
            }

            return normalized.Replace('\\', '/');
        }
        catch
        {
            return normalized.Replace('\\', '/');
        }
    }

    internal static Severity MapSeverity(string? extraSeverity, string? metadataImpact)
    {
        var token = (extraSeverity ?? metadataImpact ?? string.Empty).Trim();
        if (token.Length == 0)
        {
            return Severity.Medium;
        }

        return token.ToUpperInvariant() switch
        {
            "CRITICAL" => Severity.Critical,
            "ERROR" => Severity.High,
            "HIGH" => Severity.High,
            "WARNING" => Severity.Medium,
            "MEDIUM" => Severity.Medium,
            "INFO" => Severity.Low,
            "INFORMATIONAL" => Severity.Informational,
            "LOW" => Severity.Low,
            _ => Severity.Medium
        };
    }

    private sealed class SemgrepResultDto
    {
        [JsonPropertyName("check_id")]
        public string? CheckId { get; set; }

        public string? Path { get; set; }
        public SemgrepPositionDto? Start { get; set; }
        public SemgrepPositionDto? End { get; set; }
        public SemgrepExtraDto? Extra { get; set; }
    }

    private sealed class SemgrepPositionDto
    {
        public int? Line { get; set; }
    }

    private sealed class SemgrepExtraDto
    {
        public string? Message { get; set; }
        public string? Lines { get; set; }
        public string? Severity { get; set; }
        public string? Fix { get; set; }
        public SemgrepMetadataDto? Metadata { get; set; }
    }

    private sealed class SemgrepMetadataDto
    {
        public string? Impact { get; set; }

        [JsonPropertyName("shortDescription")]
        public string? ShortDescription { get; set; }

        public JsonElement Cwe { get; set; }
    }
}
