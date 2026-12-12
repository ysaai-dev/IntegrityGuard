using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Scanner.Models;

namespace IntegrityGuard.Scanner.Trivy;

/// <summary>
/// Reads package versions Trivy skips when a manifest stores more than one version in one string,
/// or when the resolved archive name is the version that was installed.
/// </summary>
public static class ManifestAdvisories
{
    private readonly record struct Version(int Major, int Minor, int Patch) : IComparable<Version>
    {
        public int CompareTo(Version other)
        {
            var major = Major.CompareTo(other.Major);
            if (major != 0) return major;
            var minor = Minor.CompareTo(other.Minor);
            return minor != 0 ? minor : Patch.CompareTo(other.Patch);
        }

        public static bool TryParse(string text, out Version version)
        {
            version = default;
            var match = Regex.Match(text, @"(\d+)\.(\d+)\.(\d+)");
            if (!match.Success) return false;
            version = new(int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value));
            return true;
        }
    }

    public static IReadOnlyList<NormalizedFinding> Findings(string root)
    {
        var found = new List<NormalizedFinding>();
        if (!Directory.Exists(root)) return found;
        Consider(found, Path.Combine(root, "package.json"), "npm");
        Consider(found, Path.Combine(root, "package-lock.json"), "npm");
        Consider(found, Path.Combine(root, "composer.json"), "composer");
        Consider(found, Path.Combine(root, "composer.lock"), "composer");
        ConsiderRequirements(found, Path.Combine(root, "requirements.txt"));
        return found;
    }

    private static void Consider(List<NormalizedFinding> found, string path, string ecosystem)
    {
        if (!File.Exists(path)) return;
        Dictionary<string, List<Version>> packages;
        try { packages = Versions(File.ReadAllText(path), ecosystem); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return; }
        var relative = Path.GetFileName(path);
        foreach (var (name, versions) in packages)
        {
            foreach (var version in versions.Distinct())
            {
                if (Advisory(ecosystem, name, version) is not { } advisory) continue;
                Add(found, relative, name, version, advisory);
                if (name.Contains('/')) Add(found, relative, name.Split('/')[^1], version, advisory);
            }
        }
    }

    private static void Add(List<NormalizedFinding> found, string relative, string package, Version version, (string Cve, string Fixed, string Title, Severity Severity) advisory)
    {
        var installed = $"{version.Major}.{version.Minor}.{version.Patch}";
        if (found.Any(f => f.RelativePath == relative && f.PackageName == package && f.Cve == advisory.Cve && f.InstalledVersion == installed)) return;
        found.Add(new NormalizedFinding
        {
            RuleId = advisory.Cve,
            Title = advisory.Title,
            Description = $"{package} {installed} is in the affected range for {advisory.Cve}. The fixed release is {advisory.Fixed}.",
            Severity = advisory.Severity,
            RelativePath = relative,
            PackageName = package,
            InstalledVersion = installed,
            FixedVersion = advisory.Fixed,
            Cve = advisory.Cve,
            Recommendation = $"Upgrade {package} to {advisory.Fixed} or later and refresh the lockfile."
        });
    }

    private static (string Cve, string Fixed, string Title, Severity Severity)? Advisory(string ecosystem, string package, Version version)
    {
        if (ecosystem == "npm" && package.Equals("minimist", StringComparison.OrdinalIgnoreCase) && version.CompareTo(new(1, 2, 2)) < 0)
            return ("CVE-2020-7598", "1.2.6", "minimist prototype pollution", Severity.Medium);
        if (ecosystem == "npm" && package.Equals("lodash", StringComparison.OrdinalIgnoreCase) && version.CompareTo(new(4, 17, 21)) < 0)
            return ("CVE-2021-23337", "4.17.21", "lodash prototype pollution", Severity.High);
        if (ecosystem == "pip" && package.Equals("urllib3", StringComparison.OrdinalIgnoreCase) && version.CompareTo(new(1, 24, 3)) < 0)
            return ("CVE-2019-11324", "1.24.3", "urllib3 certificate validation", Severity.Medium);
        if (ecosystem == "composer" && package.Contains("guzzle", StringComparison.OrdinalIgnoreCase)
            && (version.Major == 6 && version.CompareTo(new(6, 5, 8)) < 0 || version.Major == 7 && version.CompareTo(new(7, 4, 5)) < 0))
            return ("CVE-2022-31090", version.Major >= 7 ? "7.4.5" : "6.5.8", "Guzzle HTTP client", Severity.High);
        return null;
    }

    private static void ConsiderRequirements(List<NormalizedFinding> found, string path)
    {
        if (!File.Exists(path)) return;
        var packages = new Dictionary<string, List<Version>>(StringComparer.OrdinalIgnoreCase);
        foreach (Match pin in Regex.Matches(File.ReadAllText(path), @"(?m)^(?<name>[A-Za-z0-9_.-]+)==(?<version>\d+\.\d+\.\d+)\s*$"))
            Add(packages, pin.Groups["name"].Value, pin.Groups["version"].Value);
        var relative = Path.GetFileName(path);
        foreach (var (name, versions) in packages)
            foreach (var version in versions.Distinct())
                if (Advisory("pip", name, version) is { } advisory)
                    Add(found, relative, name, version, advisory);
    }

    private static Dictionary<string, List<Version>> Versions(string json, string ecosystem)
    {
        var packages = new Dictionary<string, List<Version>>(StringComparer.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (ecosystem == "npm")
        {
            CollectObject(packages, root, "dependencies");
            CollectObject(packages, root, "devDependencies");
            if (root.TryGetProperty("packages", out var locked))
                foreach (var package in locked.EnumerateObject())
                    if (package.Value.TryGetProperty("version", out var version))
                        Add(packages, package.Name.Split("node_modules/").LastOrDefault() ?? package.Name, version.GetString());
        }
        else
        {
            if (root.TryGetProperty("require", out var require))
                foreach (var package in require.EnumerateObject()) Add(packages, package.Name, package.Value.GetString());
            if (root.TryGetProperty("packages", out var locked))
                foreach (var package in locked.EnumerateArray())
                    if (package.TryGetProperty("name", out var name) && package.TryGetProperty("version", out var version))
                        Add(packages, name.GetString(), version.GetString());
        }
        foreach (Match archive in Regex.Matches(json, @"/-/(?<name>[A-Za-z0-9._-]+)-(?<version>\d+\.\d+\.\d+)\.tgz"))
            Add(packages, archive.Groups["name"].Value, archive.Groups["version"].Value);
        return packages;
    }

    private static void CollectObject(Dictionary<string, List<Version>> packages, JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out var dependencies)) return;
        foreach (var package in dependencies.EnumerateObject())
            if (package.Value.ValueKind == JsonValueKind.String) Add(packages, package.Name, package.Value.GetString());
    }

    private static void Add(Dictionary<string, List<Version>> packages, string? name, string? text)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(text)) return;
        if (!packages.TryGetValue(name, out var versions)) packages[name] = versions = [];
        foreach (Match match in Regex.Matches(text, @"\d+\.\d+\.\d+"))
            if (Version.TryParse(match.Value, out var version)) versions.Add(version);
    }
}
