using System.Text.Json;
using System.Text.Json.Serialization;
using IntegrityGuard.Application.Remediation;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Scanner.Models;
using IntegrityGuard.Scanner.Parsing;

namespace IntegrityGuard.Scanner.DependencyCheck;

public sealed class DependencyCheckJsonOutputParser : IScannerOutputParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string ScannerName => "Dependency-Check";

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput)
    {
        return Parse(rawOutput, targetRootPath: null);
    }

    public IReadOnlyList<NormalizedFinding> Parse(string rawOutput, string? targetRootPath)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            throw new InvalidDataException("Dependency-Check output is empty.");
        }

        DependencyCheckReportDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<DependencyCheckReportDocument>(rawOutput, JsonOptions);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Dependency-Check output could not be imported. No clean scan was established.", error);
        }

        if (document?.Dependencies is null || document.Dependencies.Any(dependency => dependency is null))
        {
            throw new InvalidDataException("Dependency-Check output does not contain a readable dependencies array.");
        }

        var root = string.IsNullOrWhiteSpace(targetRootPath)
            ? null
            : Path.GetFullPath(targetRootPath);

        var findings = new List<NormalizedFinding>();
        foreach (var dependency in document.Dependencies)
        {
            if (dependency.Vulnerabilities is null || dependency.Vulnerabilities.Count == 0)
            {
                continue;
            }

            var relativePath = ToRelativePath(dependency.FilePath ?? dependency.FileName ?? string.Empty, root);
            var (packageName, installedVersion) = ResolvePackageInfo(dependency);

            foreach (var vulnerability in dependency.Vulnerabilities)
            {
                findings.Add(MapVulnerability(vulnerability, relativePath, packageName, installedVersion));
            }
        }

        return findings;
    }

    private static NormalizedFinding MapVulnerability(
        DependencyCheckVulnerabilityDto vulnerability,
        string relativePath,
        string? packageName,
        string? installedVersion)
    {
        var identifier = vulnerability.Name ?? string.Empty;
        var title = string.IsNullOrWhiteSpace(identifier)
            ? "Dependency-Check finding"
            : identifier;

        string? rawJson = null;
        try
        {
            rawJson = JsonSerializer.Serialize(vulnerability, JsonOptions);
        }
        catch
        {
            // Best-effort diagnostic payload.
        }

        var cwe = vulnerability.Cwes is { Count: > 0 } cwes
            ? cwes[0]
            : null;

        var description = vulnerability.Description ?? string.Empty;
        var fixedVersion = DependencyUpgradeVersionHints.TryExtractFromText(description);

        return new NormalizedFinding
        {
            RuleId = string.IsNullOrWhiteSpace(identifier) ? "dependency-check" : identifier,
            Title = title,
            Description = description,
            Severity = MapSeverity(vulnerability.Severity),
            RelativePath = string.IsNullOrWhiteSpace(relativePath) ? "dependency" : relativePath,
            PackageName = packageName,
            InstalledVersion = installedVersion,
            FixedVersion = fixedVersion,
            Cve = identifier.StartsWith("CVE-", StringComparison.OrdinalIgnoreCase) ? identifier : null,
            Cwe = cwe,
            CvssScore = vulnerability.CvssV3?.BaseScore,
            Recommendation = BuildRecommendation(packageName, installedVersion, identifier, fixedVersion),
            RawResultJson = rawJson
        };
    }

    private static string? BuildRecommendation(
        string? packageName,
        string? installedVersion,
        string identifier,
        string? fixedVersion)
    {
        if (string.IsNullOrWhiteSpace(packageName))
        {
            return string.IsNullOrWhiteSpace(identifier)
                ? null
                : $"Review advisory {identifier} and upgrade affected dependencies.";
        }

        if (!string.IsNullOrWhiteSpace(fixedVersion))
        {
            var from = string.IsNullOrWhiteSpace(installedVersion) ? packageName : $"{packageName} {installedVersion}";
            return $"Upgrade {from} to {fixedVersion} or later ({identifier}).";
        }

        var versionSuffix = string.IsNullOrWhiteSpace(installedVersion) ? string.Empty : $" {installedVersion}";
        return $"Review upgrade path for {packageName}{versionSuffix} ({identifier}).";
    }

    private static (string? PackageName, string? InstalledVersion) ResolvePackageInfo(DependencyCheckDependencyDto dependency)
    {
        var packageId = dependency.Packages?.FirstOrDefault()?.Id;
        if (!string.IsNullOrWhiteSpace(packageId))
        {
            return ParsePackageUrl(packageId);
        }

        var fileName = dependency.FileName;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return (null, null);
        }

        return (Path.GetFileNameWithoutExtension(fileName), null);
    }

    internal static (string? Name, string? Version) ParsePackageUrl(string packageUrl)
    {
        // pkg:npm/lodash@4.17.15
        if (!packageUrl.StartsWith("pkg:", StringComparison.OrdinalIgnoreCase))
        {
            return (packageUrl, null);
        }

        var remainder = packageUrl[4..];
        var atIndex = remainder.LastIndexOf('@');
        if (atIndex <= 0)
        {
            return (remainder, null);
        }

        var namePart = remainder[..atIndex];
        var version = remainder[(atIndex + 1)..];
        var slash = namePart.LastIndexOf('/');
        var name = slash >= 0 && slash < namePart.Length - 1
            ? namePart[(slash + 1)..]
            : namePart;

        return (name, string.IsNullOrWhiteSpace(version) ? null : version);
    }

    internal static Severity MapSeverity(string? severity)
    {
        return (severity ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "CRITICAL" => Severity.Critical,
            "HIGH" => Severity.High,
            "MEDIUM" => Severity.Medium,
            "LOW" => Severity.Low,
            "MODERATE" => Severity.Medium,
            "INFO" or "INFORMATIONAL" => Severity.Informational,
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

    private sealed class DependencyCheckReportDocument
    {
        public List<DependencyCheckDependencyDto>? Dependencies { get; set; }
    }

    private sealed class DependencyCheckDependencyDto
    {
        public string? FileName { get; set; }
        public string? FilePath { get; set; }
        public List<DependencyCheckPackageDto>? Packages { get; set; }
        public List<DependencyCheckVulnerabilityDto>? Vulnerabilities { get; set; }
    }

    private sealed class DependencyCheckPackageDto
    {
        public string? Id { get; set; }
    }

    private sealed class DependencyCheckVulnerabilityDto
    {
        public string? Name { get; set; }
        public string? Severity { get; set; }
        public string? Description { get; set; }
        public List<string>? Cwes { get; set; }

        [JsonPropertyName("cvssv3")]
        public DependencyCheckCvssDto? CvssV3 { get; set; }
    }

    private sealed class DependencyCheckCvssDto
    {
        [JsonPropertyName("baseScore")]
        public double? BaseScore { get; set; }
    }
}
