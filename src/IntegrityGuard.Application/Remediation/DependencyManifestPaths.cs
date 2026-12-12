namespace IntegrityGuard.Application.Remediation;

public static class DependencyManifestPaths
{
    private static readonly HashSet<string> BumpManifestFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "package.json",
        "requirements.txt",
        "composer.json"
    };

    private static readonly Dictionary<string, string> LockToManifest = new(StringComparer.OrdinalIgnoreCase)
    {
        ["package-lock.json"] = "package.json",
        ["npm-shrinkwrap.json"] = "package.json",
        ["composer.lock"] = "composer.json",
        ["poetry.lock"] = "pyproject.toml",
        ["Pipfile.lock"] = "Pipfile"
    };

    public static bool IsDependencyScanner(string? scanner) =>
        string.Equals(scanner, "Trivy", StringComparison.OrdinalIgnoreCase)
        || string.Equals(scanner, "Dependency-Check", StringComparison.OrdinalIgnoreCase);

    public static string NormalizeRelativePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return string.Empty;
        }

        var normalized = relativePath.Replace('\\', '/').Trim();
        var queryIndex = normalized.IndexOf('?', StringComparison.Ordinal);
        if (queryIndex >= 0)
        {
            normalized = normalized[..queryIndex];
        }

        return normalized;
    }

    /// <summary>
    /// Maps lockfile or virtual Dependency-Check paths to the manifest we can edit (package.json, etc.).
    /// </summary>
    public static string ResolveManifestRelativePath(string relativePath)
    {
        var normalized = NormalizeRelativePath(relativePath);
        if (normalized.Length == 0)
        {
            return relativePath;
        }

        var fileName = Path.GetFileName(normalized);
        if (BumpManifestFileNames.Contains(fileName))
        {
            return normalized;
        }

        if (LockToManifest.TryGetValue(fileName, out var manifestName))
        {
            var directory = Path.GetDirectoryName(normalized)?.Replace('\\', '/');
            return string.IsNullOrEmpty(directory) ? manifestName : $"{directory}/{manifestName}";
        }

        return normalized;
    }

    public static bool IsEditableManifest(string relativePath)
    {
        var manifest = ResolveManifestRelativePath(relativePath);
        var fileName = Path.GetFileName(manifest.Replace('/', Path.DirectorySeparatorChar));
        return BumpManifestFileNames.Contains(fileName);
    }

    /// <summary>
    /// Resolves Dependency-Check virtual paths (e.g. <c>package-lock.json?lodash</c>) to a file that exists on disk for preview/open.
    /// </summary>
    public static string ResolvePhysicalContentRelativePath(string relativePath, string targetRootPath)
    {
        var normalized = NormalizeRelativePath(relativePath);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return relativePath;
        }

        var root = Path.GetFullPath(targetRootPath);
        foreach (var candidate in EnumerateContentPathCandidates(normalized))
        {
            var full = Path.Combine(root, candidate.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(full))
            {
                return candidate;
            }
        }

        return normalized;
    }

    private static IEnumerable<string> EnumerateContentPathCandidates(string normalizedRelativePath)
    {
        yield return normalizedRelativePath;

        var fileName = Path.GetFileName(normalizedRelativePath);
        if (LockToManifest.TryGetValue(fileName, out var manifestName))
        {
            var directory = Path.GetDirectoryName(normalizedRelativePath)?.Replace('\\', '/');
            yield return string.IsNullOrEmpty(directory) ? manifestName : $"{directory}/{manifestName}";
        }

        var manifest = ResolveManifestRelativePath(normalizedRelativePath);
        if (!string.Equals(manifest, normalizedRelativePath, StringComparison.OrdinalIgnoreCase))
        {
            yield return manifest;
        }
    }
}
