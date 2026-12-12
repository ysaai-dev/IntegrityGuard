using IntegrityGuard.Application.Options;

namespace IntegrityGuard.Scanner.DependencyCheck;

internal static class DependencyCheckDataDirectoryProbe
{
    /// <summary>Typical fully populated NVD cache order-of-magnitude (used for rough % only).</summary>
    internal const long EstimatedCompleteBytes = 520_000_000L;

    public static IReadOnlyList<string> GetCandidateDataRoots(IntegrityGuardOptions options)
    {
        var roots = new List<string>();

        if (!string.IsNullOrWhiteSpace(options.DependencyCheckDataDirectory))
        {
            roots.Add(Path.GetFullPath(options.DependencyCheckDataDirectory.Trim()));
        }

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            roots.Add(Path.Combine(userProfile, ".m2", "repository", "org", "owasp", "dependency-check-data"));
            roots.Add(Path.Combine(userProfile, "dependency-check-data"));
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            roots.Add(Path.Combine(localAppData, "dependency-check", "data"));
            roots.Add(Path.Combine(localAppData, "IntegrityGuard", "DependencyCheckData"));
        }

        return roots
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static long MeasureLargestCandidateBytes(IntegrityGuardOptions options)
    {
        long max = 0;
        foreach (var root in GetCandidateDataRoots(options))
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            try
            {
                max = Math.Max(max, MeasureDirectoryBytes(root));
            }
            catch
            {
                // Ignore locked or transient paths.
            }
        }

        return max;
    }

    public static double? EstimatePercentFromBytes(long bytes)
    {
        if (bytes <= 0)
        {
            return null;
        }

        var ratio = bytes / (double)EstimatedCompleteBytes;
        if (ratio >= 1)
        {
            return 95;
        }

        return Math.Clamp(ratio * 100, 1, 95);
    }

    private static long MeasureDirectoryBytes(string root)
    {
        long total = 0;
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            try
            {
                total += new FileInfo(file).Length;
            }
            catch
            {
                // Skip locked files.
            }
        }

        return total;
    }
}
