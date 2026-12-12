using System.Text.Json;

namespace IntegrityGuard.Application.Remediation;

public static class SemgrepFixAvailability
{
    public static bool? FromRawResult(string? rawResultJson)
    {
        if (string.IsNullOrWhiteSpace(rawResultJson)) return null;
        try
        {
            using var document = JsonDocument.Parse(rawResultJson);
            if (!TryGetProperty(document.RootElement, "extra", out var extra)
                || extra.ValueKind != JsonValueKind.Object) return null;
            // An empty replacement is a valid fix that deletes the matched code.
            return TryGetProperty(extra, "fix", out var fix) && fix.ValueKind == JsonValueKind.String;
        }
        catch (JsonException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var property in element.EnumerateObject())
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
        value = default;
        return false;
    }
}
