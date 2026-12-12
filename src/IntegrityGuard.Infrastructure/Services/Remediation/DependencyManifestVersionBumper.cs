using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services.Remediation;

public static partial class DependencyManifestVersionBumper
{
    public static bool TryBump(string manifestRelativePath, string packageName, string fixedVersion, string fileContent, out string newContent, out string? error)
    {
        newContent = fileContent;
        error = null;
        var fileName = Path.GetFileName(manifestRelativePath.Replace('/', Path.DirectorySeparatorChar));

        var check=DependencyUpgradeSafety.Check(manifestRelativePath,packageName,fixedVersion,fileContent);
        if(!check.Allowed || !check.NeedsUpgrade)
        { error=check.Message; return false; }
        try
        {
            return fileName.ToLowerInvariant() switch
            {
                "package.json" => TryBumpPackageJson(packageName, fixedVersion, fileContent, out newContent, out error),
                "package-lock.json" => TryBumpPackageLockJson(packageName, fixedVersion, fileContent, out newContent, out error),
                "requirements.txt" => TryBumpRequirementsTxt(packageName, fixedVersion, fileContent, out newContent, out error),
                "composer.json" => TryBumpComposerJson(packageName, fixedVersion, fileContent, out newContent, out error),
                "composer.lock" => TryBumpComposerLockJson(packageName, fixedVersion, fileContent, out newContent, out error),
                _ => Fail($"Unsupported manifest '{fileName}'.", out newContent, out error)
            };
        }
        catch (Exception ex)
        {
            return Fail(ex.Message, out newContent, out error);
        }
    }

    private static bool TryBumpPackageJson(string packageName, string fixedVersion, string content, out string newContent, out string? error)
    {
        var node = JsonNode.Parse(content) as JsonObject;
        if (node is null)
        {
            return Fail("Invalid package.json.", out newContent, out error);
        }

        var updated = false;
        updated |= TrySetDependencyVersion(node, "dependencies", packageName, fixedVersion);
        updated |= TrySetDependencyVersion(node, "devDependencies", packageName, fixedVersion);

        if (!updated)
        {
            return Fail($"Package '{packageName}' was not found in package.json.", out newContent, out error);
        }

        newContent = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
        error = null;
        return true;
    }

    private static bool TrySetDependencyVersion(JsonObject root, string sectionName, string packageName, string fixedVersion)
    {
        if (root[sectionName] is not JsonObject section)
        {
            return false;
        }

        if (section[packageName] is null)
        {
            return false;
        }

        section[packageName] = fixedVersion;
        return true;
    }

    private static bool TryBumpRequirementsTxt(string packageName, string fixedVersion, string content, out string newContent, out string? error)
    {
        var lines = content.Split('\n');
        var pattern = RequirementsLineRegex();
        var updated = false;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            var match = pattern.Match(trimmed);
            if (!match.Success)
            {
                continue;
            }

            if (!string.Equals(match.Groups["name"].Value, packageName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var versionStart = line.IndexOf(trimmed, StringComparison.Ordinal) + match.Groups["ver"].Index;
            var originalLine = lines[i];
            lines[i] = originalLine[..versionStart] + fixedVersion + originalLine[(versionStart + match.Groups["ver"].Length)..];
            updated = true;
            break;
        }

        if (!updated)
        {
            return Fail($"Package '{packageName}' was not found in requirements.txt.", out newContent, out error);
        }

        newContent = string.Join('\n', lines);
        if (!newContent.EndsWith('\n'))
        {
            newContent += Environment.NewLine;
        }

        error = null;
        return true;
    }

    private static bool TryBumpPackageLockJson(
        string packageName,
        string fixedVersion,
        string content,
        out string newContent,
        out string? error)
    {
        var node = JsonNode.Parse(content) as JsonObject;
        if (node is null)
        {
            return Fail("Invalid package-lock.json.", out newContent, out error);
        }

        var updated = false;

        if (node["packages"] is JsonObject packages)
        {
            if (packages[""] is JsonObject rootPkg
                && rootPkg["dependencies"] is JsonObject rootDeps
                && rootDeps[packageName] is not null)
            {
                rootDeps[packageName] = fixedVersion;
                updated = true;
            }

            foreach (var entry in packages.ToList())
            {
                if (!entry.Key.EndsWith("/" + packageName, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(entry.Key, $"node_modules/{packageName}", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (entry.Value is JsonObject pkgObj && pkgObj["version"] is not null)
                {
                    pkgObj["version"] = fixedVersion;
                    updated = true;
                }
            }
        }

        if (node["dependencies"] is JsonObject dependencies && dependencies[packageName] is JsonObject depEntry)
        {
            depEntry["version"] = fixedVersion;
            updated = true;
        }

        if (!updated)
        {
            return Fail($"Package '{packageName}' was not found in package-lock.json.", out newContent, out error);
        }

        newContent = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
        error = null;
        return true;
    }

    private static bool TryBumpComposerLockJson(
        string packageName,
        string fixedVersion,
        string content,
        out string newContent,
        out string? error)
    {
        var node = JsonNode.Parse(content) as JsonObject;
        if (node is null)
        {
            return Fail("Invalid composer.lock.", out newContent, out error);
        }

        var updated = false;
        updated |= TryBumpComposerLockPackageList(node["packages"], packageName, fixedVersion);
        updated |= TryBumpComposerLockPackageList(node["packages-dev"], packageName, fixedVersion);

        if (!updated)
        {
            return Fail($"Package '{packageName}' was not found in composer.lock.", out newContent, out error);
        }

        newContent = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
        error = null;
        return true;
    }

    private static bool TryBumpComposerLockPackageList(JsonNode? listNode, string packageName, string fixedVersion)
    {
        if (listNode is not JsonArray list)
        {
            return false;
        }

        var updated = false;
        foreach (var entry in list)
        {
            if (entry is not JsonObject pkg)
            {
                continue;
            }

            if (!string.Equals(pkg["name"]?.GetValue<string>(), packageName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            pkg["version"] = fixedVersion;
            updated = true;
        }

        return updated;
    }

    private static bool TryBumpComposerJson(string packageName, string fixedVersion, string content, out string newContent, out string? error)
    {
        var node = JsonNode.Parse(content) as JsonObject;
        if (node?["require"] is not JsonObject require)
        {
            return Fail("composer.json has no require section.", out newContent, out error);
        }

        var key = require.Select(p => p.Key).FirstOrDefault(k =>
            string.Equals(k, packageName, StringComparison.OrdinalIgnoreCase));

        if (key is null)
        {
            return Fail($"Package '{packageName}' was not found in composer.json.", out newContent, out error);
        }

        require[key] = fixedVersion;
        newContent = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
        error = null;
        return true;
    }

    private static bool Fail(string message, out string newContent, out string? error)
    {
        newContent = string.Empty;
        error = message;
        return false;
    }

    [GeneratedRegex(@"^(?<name>[A-Za-z0-9_\-\.]+)\s*==\s*(?<ver>[^\s#]+)", RegexOptions.CultureInvariant)]
    private static partial Regex RequirementsLineRegex();
}
