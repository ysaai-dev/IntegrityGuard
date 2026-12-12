using System.Text.RegularExpressions;

namespace IntegrityGuard.Application.Remediation;

public static partial class DependencyUpgradeVersionHints
{
    public static string? TryExtractFromText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        foreach (var pattern in VersionPatterns())
        {
            var match = pattern.Match(text);
            if (match.Success)
            {
                return match.Groups["ver"].Value.Trim();
            }
        }

        return null;
    }

    private static IEnumerable<Regex> VersionPatterns()
    {
        yield return UpgradeToVersionRegex();
        yield return UpgradeToShortRegex();
        yield return PriorToVersionRegex();
        yield return FixedInVersionRegex();
        yield return PatchedInVersionRegex();
    }

    [GeneratedRegex(
        @"upgrade\s+to\s+version\s+(?<ver>\d+\.\d+\.\d+(?:[-+][\w\.]+)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UpgradeToVersionRegex();

    [GeneratedRegex(
        @"upgrade\s+to\s+(?<ver>\d+\.\d+\.\d+(?:[-+][\w\.]+)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UpgradeToShortRegex();

    [GeneratedRegex(
        @"prior\s+to\s+(?<ver>\d+\.\d+\.\d+(?:[-+][\w\.]+)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PriorToVersionRegex();

    [GeneratedRegex(
        @"fixed\s+in\s+(?:version\s+)?(?<ver>\d+\.\d+\.\d+(?:[-+][\w\.]+)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FixedInVersionRegex();

    [GeneratedRegex(
        @"patched\s+in\s+(?:version\s+)?(?<ver>\d+\.\d+\.\d+(?:[-+][\w\.]+)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PatchedInVersionRegex();
}
