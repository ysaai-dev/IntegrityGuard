namespace IntegrityGuard.Application.Updates;

public static class ApplicationVersionComparer
{
    public static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (Version.TryParse(trimmed, out var parsed))
        {
            version = parsed;
            return true;
        }

        // Allow "1.0" by normalizing to "1.0.0"
        var parts = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is 2 or 3
            && int.TryParse(parts[0], out var major)
            && int.TryParse(parts[1], out var minor))
        {
            var build = parts.Length == 3 && int.TryParse(parts[2], out var b) ? b : 0;
            version = new Version(major, minor, build);
            return true;
        }

        return false;
    }

    public static bool IsNewer(string candidate, string baseline) =>
        TryParseVersion(candidate, out var candidateVersion)
        && TryParseVersion(baseline, out var baselineVersion)
        && candidateVersion > baselineVersion;
}
