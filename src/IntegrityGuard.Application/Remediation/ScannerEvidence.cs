using System.Text.Json;

namespace IntegrityGuard.Application.Remediation;

/// <summary>Fix-relevant details from a stored scanner result (Semgrep, Trivy and similar layouts).</summary>
public sealed record ScannerEvidence(
    string? Message,
    int? StartLine,
    int? EndLine,
    IReadOnlyList<string> Cwes,
    string? VulnerabilityClass,
    string? SuggestedFix,
    string? Resolution,
    IReadOnlyList<string> References)
{
    public static readonly ScannerEvidence Empty = new(null, null, null, [], null, null, null, []);

    public string? FlaggedLines => StartLine is int start
        ? EndLine is int end && end > start ? $"{start}-{end}" : start.ToString()
        : null;

    public static ScannerEvidence FromRawResult(string? rawResultJson)
    {
        if (string.IsNullOrWhiteSpace(rawResultJson)) return Empty;
        try
        {
            using var document = JsonDocument.Parse(rawResultJson);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return Empty;
            var extra = Get(root, "extra");
            var metadata = Get(extra, "metadata");
            var cause = Get(root, "CauseMetadata");

            var fixRegex = Get(extra, "fix_regex");
            var suggestedFix = Text(Get(extra, "fix"));
            if (suggestedFix is null && Text(Get(fixRegex, "regex")) is { } regex)
                suggestedFix = $"Replace matches of the regular expression {regex} with: {Text(Get(fixRegex, "replacement")) ?? ""}";

            return new ScannerEvidence(
                Message: Text(Get(extra, "message")) ?? Text(Get(root, "Message")),
                StartLine: Int(Get(Get(root, "start"), "line")) ?? Int(Get(root, "StartLine")) ?? Int(Get(cause, "StartLine")),
                EndLine: Int(Get(Get(root, "end"), "line")) ?? Int(Get(root, "EndLine")) ?? Int(Get(cause, "EndLine")),
                Cwes: Strings(Get(metadata, "cwe")).Concat(Strings(Get(root, "CweIDs"))).Distinct().ToArray(),
                VulnerabilityClass: Join(Strings(Get(metadata, "vulnerability_class")).Concat(Strings(Get(root, "Category")))),
                SuggestedFix: suggestedFix,
                Resolution: Text(Get(root, "Resolution")),
                References: Strings(Get(metadata, "references")).Concat(Strings(Get(root, "References")))
                    .Concat(Strings(Get(root, "PrimaryURL"))).Where(r => r.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    .Distinct().Take(3).ToArray());
        }
        catch (JsonException) { return Empty; }
    }

    private static JsonElement Get(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var property in element.EnumerateObject())
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    return property.Value;
        return default;
    }

    private static string? Text(JsonElement element) =>
        element.ValueKind == JsonValueKind.String && element.GetString() is { } value && value.Trim().Length > 0 ? value : null;

    private static int? Int(JsonElement element) =>
        element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var value) && value > 0 ? value : null;

    private static IEnumerable<string> Strings(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String when Text(element) is { } value => [value.Trim()],
        JsonValueKind.Array => element.EnumerateArray().Select(Text).Where(v => v is not null).Select(v => v!.Trim()),
        _ => []
    };

    private static string? Join(IEnumerable<string> values)
    {
        var joined = string.Join(", ", values.Distinct(StringComparer.OrdinalIgnoreCase));
        return joined.Length == 0 ? null : joined;
    }
}
