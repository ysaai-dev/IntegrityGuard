using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Recommendations;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>
/// Clears secret values in ini, env and similar config text on this computer.
/// The returned proposal and answer contain the key names only, never the values.
/// Files that can be attached as code stay on the JSON secret recipe instead.
/// </summary>
public static class ConfigSecretValues
{
    public sealed record Result(string Code, IReadOnlyList<string> Keys);
    public sealed record LocalRepair(string Answer, string Original, string Proposed, string Fingerprint, AiCodeProposalReview Review);

    private static readonly Regex Assignment = new(
        @"^(?<head>[ \t]*(?:export[ \t]+)?(?<key>[A-Za-z_][A-Za-z0-9_.-]*)[ \t]*[=:][ \t]*)(?<value>\S.*?)\s*$",
        RegexOptions.CultureInvariant);
    private static readonly Regex SecretKey = new(
        @"api[_-]?key|secret|passw(?:or)?d|\bpwd\b|(?<![A-Za-z])token(?![A-Za-z])|private[_-]?key|access[_-]?key|connection(?:[_-]?(?:string|uri))?\z|credential",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex DescriptiveKey = new(
        @"(?:url|uri|endpoint|path|file|name|type|header|expir\w*|length|policy|timeout|port|host|username|user)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex SecretValue = new(
        @"Password\s*=|AKIA[0-9A-Z]{16}|\bsk_(?:live|test)_|-----BEGIN |ghp_[A-Za-z0-9]{20,}",
        RegexOptions.CultureInvariant);
    private static readonly Regex Placeholder = new(
        @"^\${[^}]+\}$|^%[A-Za-z0-9_]+%$|^\$[A-Za-z_][A-Za-z0-9_]*$",
        RegexOptions.CultureInvariant);
    private static readonly string[] BlockedExtensions = [".pem", ".key", ".pfx", ".p12", ".iglicense"];
    private static readonly string[] ConfigExtensions = [".ini", ".env", ".cfg", ".conf", ".properties", ".yml", ".yaml", ".toml", ".json"];

    public static Result? Redact(string code)
    {
        var lines = code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var keys = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (!TryClear(lines[i], out var cleared, out var key)) continue;
            lines[i] = cleared;
            keys.Add(key);
        }
        if (keys.Count == 0) return null;
        return new(string.Join("\n", lines), keys);
    }

    /// <summary>A reviewed proposal for a credential config file. Null when the file is not one of those, or it has no literal secret value.</summary>
    public static LocalRepair? TryRepair(string root, string relative)
    {
        var read = TryRead(root, relative);
        if (read is not { } file) return null;
        var removed = Redact(file.Text);
        if (removed is null) return null;
        var language = AiReviewedFixes.LanguageFor(Path.GetExtension(relative));
        var excerpt = file.Text;
        var validation = AiProposalValidation.Assess(removed.Code, excerpt, language, "hard-coded secret credential");
        if (validation.RejectionReason != null) return null;
        var names = string.Join(", ", removed.Keys);
        var explanation = VulnerabilityGuidance.ClearedSecretExplanation(names) + " Other settings are unchanged. This is a reviewed common-pattern proposal, not a model-generated or scanner-verified fix. The secret values were not sent to the model.";
        var assumptions = new[]
        {
            "The application overrides these keys at runtime (for example, environment variables or a secret store layered over this file). If it only reads this file, add that configuration source before applying.",
            "The removed values were exposed: rotate them. They also remain in backups and version-control history."
        };
        var tests = new[]
        {
            "Supply the values through the environment or secret store on a test copy; confirm the application starts and uses them.",
            "Run with the values missing; confirm the application fails clearly instead of using an empty secret.",
            "Confirm the file no longer contains the old values, then use Verify fix."
        };
        var answer = "Reviewed common-pattern proposal · local model not used. [F1]\n\n" + explanation
            + "\n\nReplace the approved excerpt with:\n```" + language + "\n" + removed.Code.TrimEnd('\r', '\n') + "\n```\n\nAssumptions and limits:\n"
            + string.Join("\n", assumptions.Select(s => "- " + s)) + "\n\nTests to run on a copy:\n"
            + string.Join("\n", tests.Select(s => "- " + s))
            + "\n\nNo code was applied or project-tested. Review the diff, test the change, then use Verify fix. Scanner absence is not proof of overall security.";
        var review = new AiCodeProposalReview(excerpt, removed.Code, [], "Review the same approved excerpt and its intended behavior; do not assume a generated alternative is safer.")
        { ValidationSummary = validation.Summary, ValidationChecks = validation.Checks };
        return new(answer, excerpt, removed.Code, file.Fingerprint, review);
    }

    public static (string Text, string Fingerprint)? TryRead(string root, string relative)
    {
        if (!IsBlockedConfig(relative)) return null;
        root = Path.GetFullPath(root);
        if (Path.IsPathRooted(relative) || relative.Contains(':')) return null;
        var full = Path.GetFullPath(Path.Combine(root, relative));
        var relativeToRoot = Path.GetRelativePath(root, full);
        if (relativeToRoot == ".." || relativeToRoot.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relativeToRoot))
            return null;
        if (!File.Exists(full)) return null;
        for (var part = full; part != null; part = Path.GetDirectoryName(part))
            if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) return null;
        using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length is 0 or > 262144) return null;
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        if (bytes.Contains((byte)0)) return null;
        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF'); }
        catch (DecoderFallbackException) { return null; }
        return (text, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    private static bool IsBlockedConfig(string relative)
    {
        var name = Path.GetFileName(relative).ToLowerInvariant();
        var extension = Path.GetExtension(name);
        var blocked = name.StartsWith(".env", StringComparison.Ordinal) || name.Contains("secret", StringComparison.Ordinal)
            || name.Contains("credential", StringComparison.Ordinal) || BlockedExtensions.Contains(extension);
        var config = name.StartsWith(".env", StringComparison.Ordinal) || ConfigExtensions.Contains(extension);
        return blocked && config;
    }

    private static bool TryClear(string line, out string cleared, out string key)
    {
        cleared = line;
        key = "";
        if (line.TrimStart().StartsWith('#') || line.TrimStart().StartsWith(';')) return false;
        var match = Assignment.Match(line);
        if (!match.Success) return false;
        var value = match.Groups["value"].Value.Trim();
        var quote = value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0] ? value[0].ToString() : "";
        var inner = quote.Length == 0 ? value : value[1..^1];
        if (inner.Length == 0 || Placeholder.IsMatch(inner)) return false;
        key = match.Groups["key"].Value;
        if (!IsSecretKey(key) && !SecretValue.IsMatch(inner)) return false;
        cleared = match.Groups["head"].Value + (quote.Length == 0 ? "" : quote + quote);
        return true;
    }

    private static bool IsSecretKey(string key) =>
        !(DescriptiveKey.IsMatch(key) && !Regex.IsMatch(key, @"secret|password|credential|access[_-]?key", RegexOptions.IgnoreCase))
        && SecretKey.IsMatch(key);
}
