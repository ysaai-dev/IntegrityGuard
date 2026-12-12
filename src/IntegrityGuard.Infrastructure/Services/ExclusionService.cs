using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class ExclusionService : IExclusionService
{
    private static readonly string[] DefaultExclusions =
    [
        ".git",
        "node_modules",
        "bin",
        "obj",
        "logs",
        "temp",
        "*.log",
        "*.tmp",
        "*.cache"
    ];

    public IReadOnlyList<string> GetDefaultExclusions() => DefaultExclusions;

    public bool IsExcluded(string relativePath, IReadOnlyList<string> patterns)
    {
        var normalized = relativePath.Replace('\\', '/');

        foreach (var pattern in patterns)
        {
            if (MatchesPattern(normalized, pattern))
            {
                return true;
            }
        }

        return false;
    }

    public bool MatchesPattern(string relativePath, string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        var normalizedPath = relativePath.Replace('\\', '/').TrimStart('/');
        var normalizedPattern = pattern.Replace('\\', '/').TrimStart('/');

        if (normalizedPattern.StartsWith('*'))
        {
            var suffix = normalizedPattern[1..];
            return normalizedPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(normalizedPath).EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
        }

        if (normalizedPath.Equals(normalizedPattern, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalizedPath.StartsWith(normalizedPattern + "/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Any(s => s.Equals(normalizedPattern, StringComparison.OrdinalIgnoreCase));
    }
}
