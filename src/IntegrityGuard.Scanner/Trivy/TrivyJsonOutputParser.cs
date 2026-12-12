using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using IntegrityGuard.Application.Recommendations;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Scanner.Models;
using IntegrityGuard.Scanner.Parsing;

namespace IntegrityGuard.Scanner.Trivy;

public sealed class TrivyJsonOutputParser : IScannerOutputParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string ScannerName => "Trivy";

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput)
    {
        return Parse(rawOutput, targetRootPath: null);
    }

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput, string? targetRootPath)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            throw new InvalidDataException("Trivy output is empty or does not contain a Results array.");
        }

        var root = string.IsNullOrWhiteSpace(targetRootPath)
            ? null
            : Path.GetFullPath(targetRootPath);

        var findings = new List<NormalizedFinding>();
        try
        {
            using var document = JsonDocument.Parse(rawOutput);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("Trivy output is not a report object.");

            if (!TryGetArray(document.RootElement, "Results", out var results))
            {
                // Trivy omits Results entirely for an empty filesystem report.
                // Require its report envelope so arbitrary JSON cannot establish a clean scan.
                var report = document.RootElement;
                if (!report.EnumerateObject().Any(property => property.Name.Equals("Results", StringComparison.OrdinalIgnoreCase))
                    && report.TryGetProperty("SchemaVersion", out var schema) && schema.ValueKind == JsonValueKind.Number && schema.TryGetInt32(out var version) && version == 2
                    && report.TryGetProperty("ArtifactType", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "filesystem"
                    && report.TryGetProperty("ArtifactName", out var name) && name.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(name.GetString()))
                    return [];
                throw new InvalidDataException("Trivy output does not contain a readable Results array or an empty filesystem report.");
            }

            foreach (var result in results.EnumerateArray())
            {
                if (result.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException("Trivy output contains an unreadable result.");

                var target = result.ValueKind == JsonValueKind.Object
                    && result.TryGetProperty("Target", out var t) && t.ValueKind == JsonValueKind.String
                    ? t.GetString() ?? string.Empty
                    : string.Empty;
                var relativePath = ToRelativePath(target, root);

                foreach (var element in Items(result, "Vulnerabilities"))
                {
                    if (element.Deserialize<TrivyVulnerabilityDto>(JsonOptions) is { } vulnerability)
                    {
                        findings.Add(MapVulnerability(vulnerability, relativePath, element.GetRawText()));
                    }
                }

                var secrets = Items(result, "Secrets").ToArray();
                var misconfigurations = Items(result, "Misconfigurations").ToArray();
                if (string.IsNullOrWhiteSpace(relativePath) && (secrets.Length > 0 || misconfigurations.Length > 0))
                    throw new InvalidDataException("Trivy source findings have no file target. No clean scan was established.");

                foreach (var element in secrets)
                {
                    if (element.Deserialize<TrivySecretDto>(JsonOptions) is { } secret)
                    {
                        findings.Add(MapSecret(secret, relativePath, StoredResult(element, "Match", "Code")));
                    }
                }

                foreach (var element in misconfigurations)
                {
                    if (element.Deserialize<TrivyMisconfigurationDto>(JsonOptions) is { } misconfiguration
                        && !string.Equals(misconfiguration.Status, "PASS", StringComparison.OrdinalIgnoreCase))
                    {
                        findings.Add(MapMisconfiguration(misconfiguration, relativePath, StoredResult(element, "Code")));
                    }
                }
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Trivy output could not be imported. No clean scan was established.", error);
        }

        return findings;
    }

    private static bool TryGetArray(JsonElement element, string name, out JsonElement array)
    {
        array = default;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.Array)
            {
                array = property.Value;
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<JsonElement> Items(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
            return [];
        if (value.ValueKind != JsonValueKind.Array || value.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.Object))
            throw new InvalidDataException($"Trivy output contains an unreadable {name} collection.");
        return value.EnumerateArray();
    }

    /// <summary>The scanner's own result without copies of matched source, which can contain the reported secret.</summary>
    private static string StoredResult(JsonElement element, params string[] sourceProperties)
    {
        var node = JsonNode.Parse(element.GetRawText())!.AsObject();
        foreach (var name in sourceProperties)
        {
            node.Remove(name);
        }

        if (node["CauseMetadata"] is JsonObject cause)
        {
            cause.Remove("Code");
        }

        return node.ToJsonString();
    }

    private static NormalizedFinding MapSecret(TrivySecretDto secret, string relativePath, string rawJson)
    {
        var title = string.IsNullOrWhiteSpace(secret.Title) ? "Secret in source" : secret.Title;
        return new NormalizedFinding
        {
            RuleId = string.IsNullOrWhiteSpace(secret.RuleId) ? "trivy.secret" : secret.RuleId,
            Title = title,
            Description = string.IsNullOrWhiteSpace(secret.Category)
                ? $"Trivy detected a hard-coded secret: {title}."
                : $"Trivy detected a hard-coded {secret.Category} secret: {title}.",
            Severity = MapSeverity(secret.Severity),
            RelativePath = relativePath,
            LineNumber = secret.StartLine > 0 ? secret.StartLine : null,
            Cwe = "CWE-798",
            Recommendation = VulnerabilityGuidance.For("CWE-798")!.Guidance,
            RawResultJson = rawJson
        };
    }

    private static NormalizedFinding MapMisconfiguration(TrivyMisconfigurationDto misconfiguration, string relativePath, string rawJson)
    {
        var id = misconfiguration.Id ?? misconfiguration.AvdId ?? "trivy.misconfiguration";
        return new NormalizedFinding
        {
            RuleId = id,
            Title = string.IsNullOrWhiteSpace(misconfiguration.Title) ? id : misconfiguration.Title,
            Description = string.Join(" ", new[] { misconfiguration.Description, misconfiguration.Message }
                .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct()),
            Severity = MapSeverity(misconfiguration.Severity),
            RelativePath = relativePath,
            LineNumber = misconfiguration.CauseMetadata?.StartLine is > 0 ? misconfiguration.CauseMetadata.StartLine : null,
            Recommendation = misconfiguration.Resolution,
            RawResultJson = rawJson
        };
    }

    private static NormalizedFinding MapVulnerability(TrivyVulnerabilityDto vulnerability, string relativePath, string rawJson)
    {
        var cveId = vulnerability.VulnerabilityId ?? string.Empty;
        var title = vulnerability.Title;
        if (string.IsNullOrWhiteSpace(title))
        {
            title = string.IsNullOrWhiteSpace(cveId)
                ? $"{vulnerability.PkgName} vulnerability"
                : cveId;
        }

        return new NormalizedFinding
        {
            RuleId = string.IsNullOrWhiteSpace(cveId) ? vulnerability.PkgId ?? vulnerability.PkgName ?? "trivy" : cveId,
            Title = title,
            Description = vulnerability.Description ?? string.Empty,
            Severity = MapSeverity(vulnerability.Severity),
            RelativePath = string.IsNullOrWhiteSpace(relativePath) ? "package.json" : relativePath,
            PackageName = vulnerability.PkgName,
            InstalledVersion = vulnerability.InstalledVersion,
            FixedVersion = vulnerability.FixedVersion,
            Cve = cveId.StartsWith("CVE-", StringComparison.OrdinalIgnoreCase) ? cveId : null,
            Cwe = vulnerability.CweIds?.FirstOrDefault(),
            Recommendation = BuildRecommendation(vulnerability),
            RawResultJson = rawJson
        };
    }

    private static string? BuildRecommendation(TrivyVulnerabilityDto vulnerability)
    {
        if (string.IsNullOrWhiteSpace(vulnerability.PkgName))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(vulnerability.FixedVersion))
        {
            return $"Review upgrade path for {vulnerability.PkgName} {vulnerability.InstalledVersion}.";
        }

        return $"Upgrade {vulnerability.PkgName} from {vulnerability.InstalledVersion} to {vulnerability.FixedVersion} or later.";
    }

    internal static Severity MapSeverity(string? severity)
    {
        return (severity ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "CRITICAL" => Severity.Critical,
            "HIGH" => Severity.High,
            "MEDIUM" => Severity.Medium,
            "LOW" => Severity.Low,
            "UNKNOWN" => Severity.Informational,
            _ => Severity.Medium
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

            return Path.GetFileName(normalized).Replace('\\', '/');
        }
        catch
        {
            return normalized.Replace('\\', '/');
        }
    }

    private sealed class TrivyVulnerabilityDto
    {
        public string? VulnerabilityId { get; set; }
        public string? PkgId { get; set; }
        public string? PkgName { get; set; }
        public string? InstalledVersion { get; set; }
        public string? FixedVersion { get; set; }
        public string? Severity { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public List<string>? CweIds { get; set; }
    }

    private sealed class TrivySecretDto
    {
        [JsonPropertyName("RuleID")]
        public string? RuleId { get; set; }
        public string? Category { get; set; }
        public string? Severity { get; set; }
        public string? Title { get; set; }
        public int StartLine { get; set; }
    }

    private sealed class TrivyMisconfigurationDto
    {
        [JsonPropertyName("ID")]
        public string? Id { get; set; }
        [JsonPropertyName("AVDID")]
        public string? AvdId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Message { get; set; }
        public string? Resolution { get; set; }
        public string? Severity { get; set; }
        public string? Status { get; set; }
        public TrivyCauseDto? CauseMetadata { get; set; }
    }

    private sealed class TrivyCauseDto
    {
        public int? StartLine { get; set; }
    }
}
