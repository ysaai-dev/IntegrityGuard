using System.Text.RegularExpressions;

namespace IntegrityGuard.Application.Security;

/// <summary>
/// Findings whose rule describes planted code (web shells, backdoors, droppers, obfuscated loaders). Such a file
/// has no legitimate behavior to preserve, so it is contained (quarantined or restored) rather than edited.
/// </summary>
public static partial class MaliciousCodeIndicator
{
    public const string HandlingField = "Handling";

    public const string HandlingText =
        "Likely malicious file: the whole file is suspect. Contain it (quarantine it, or restore the baseline version) instead of editing lines, investigate how it was added, and rotate credentials it could reach.";

    /// <summary>Only scanner-defined identifiers are used; free-text descriptions often mention these words in passing.
    /// Demo manual fixtures (demo.manual.*) are intentional vulnerable samples, not planted malware.</summary>
    public static bool IsLikelyMalicious(string? ruleId, string? title, string? vulnerabilityClass = null)
    {
        if (!string.IsNullOrWhiteSpace(ruleId) && ruleId.StartsWith("demo.manual.", StringComparison.OrdinalIgnoreCase))
            return false;
        return Pattern().IsMatch(string.Join(" ", ruleId, title, vulnerabilityClass));
    }

    [GeneratedRegex(@"backdoor|web.?shell|malware|malicious|trojan|reverse.?shell|bind.?shell|dropper|(?<!de)obfuscat|crypto.?miner|coin.?miner|command.?and.?control|\bc2.?(server|beacon|channel)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
