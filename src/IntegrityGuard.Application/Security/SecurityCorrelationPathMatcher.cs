using IntegrityGuard.Application.Remediation;

namespace IntegrityGuard.Application.Security;

public static class SecurityCorrelationPathMatcher
{
    public static IEnumerable<string> GetCandidateRelativePaths(string findingRelativePath)
    {
        if (string.IsNullOrWhiteSpace(findingRelativePath))
        {
            yield break;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in EnumerateCandidates(findingRelativePath))
        {
            if (seen.Add(path))
            {
                yield return path;
            }
        }
    }

    private static IEnumerable<string> EnumerateCandidates(string findingRelativePath)
    {
        var normalized = DependencyManifestPaths.NormalizeRelativePath(findingRelativePath);
        if (normalized.Length > 0)
        {
            yield return normalized;
        }

        var manifest = DependencyManifestPaths.ResolveManifestRelativePath(findingRelativePath);
        if (!string.Equals(manifest, normalized, StringComparison.OrdinalIgnoreCase))
        {
            yield return manifest;
        }

        var fileName = Path.GetFileName(normalized.Replace('/', Path.DirectorySeparatorChar));
        if (!string.IsNullOrEmpty(fileName)
            && !string.Equals(fileName, normalized, StringComparison.OrdinalIgnoreCase))
        {
            yield return fileName;
        }
    }

    public static string Normalize(string relativePath) =>
        relativePath.Replace('\\', '/').Trim().TrimStart('/');
}
