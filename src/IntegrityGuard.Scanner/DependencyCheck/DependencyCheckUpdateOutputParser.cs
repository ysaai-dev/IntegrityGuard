using System.Text.RegularExpressions;

namespace IntegrityGuard.Scanner.DependencyCheck;

internal static partial class DependencyCheckUpdateOutputParser
{
    [GeneratedRegex(@"(?<percent>\d{1,3})\s*%", RegexOptions.CultureInvariant)]
    private static partial Regex PercentRegex();

    public static (double? Percent, string? Activity) ParseLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return (null, null);
        }

        var trimmed = line.Trim();
        if (trimmed.Length == 0)
        {
            return (null, null);
        }

        double? percent = null;
        var match = PercentRegex().Match(trimmed);
        if (match.Success && double.TryParse(match.Groups["percent"].Value, out var parsed))
        {
            percent = Math.Clamp(parsed, 0, 100);
        }

        var activity = ToFriendlyActivity(trimmed);
        return (percent, activity);
    }

    private static string? ToFriendlyActivity(string line)
    {
        if (line.Length > 160)
        {
            line = line[..160] + "…";
        }

        // Drop noisy log4j prefixes when present.
        var idx = line.IndexOf(" - ", StringComparison.Ordinal);
        if (idx >= 0 && idx < 80)
        {
            line = line[(idx + 3)..].Trim();
        }

        if (line.Length == 0)
        {
            return null;
        }

        return line;
    }
}
