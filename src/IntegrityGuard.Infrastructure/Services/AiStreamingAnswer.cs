using System.Text;
using System.Text.Json;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Extract only the root answer string from incomplete structured JSON.</summary>
public static class AiStreamingAnswer
{
    public static string Preview(string content, int limit, string propertyName = "answer", int maximumDepth = 1)
    {
        try
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var reader = new Utf8JsonReader(bytes, isFinalBlock: false, state: default);
            while (reader.Read())
            {
                if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth < 1 || reader.CurrentDepth > maximumDepth || !reader.ValueTextEquals(propertyName)) continue;
                var start = (int)reader.BytesConsumed;
                while (start < bytes.Length && char.IsWhiteSpace((char)bytes[start])) start++;
                if (start >= bytes.Length || bytes[start] != '"') return "";
                var end = ++start;
                while (end < bytes.Length)
                {
                    if (bytes[end] == '"') break;
                    if (bytes[end] == '\\')
                    {
                        if (end + 1 >= bytes.Length) break;
                        var size = bytes[end + 1] == 'u' ? 6 : 2;
                        if (end + size > bytes.Length) break;
                        end += size;
                    }
                    else end++;
                }
                var raw = "\"" + Encoding.UTF8.GetString(bytes.AsSpan(start, end - start)) + "\"";
                var value = JsonSerializer.Deserialize<string>(raw) ?? "";
                if (value.Length > limit) value = value[..limit];
                if (propertyName is "replacementCode" or "newCode") return value; // Code literals are data; private reasoning is a separate stream field.
                // Never stream a tagged thinking section. Partial tags are withheld.
                var tag = value.IndexOf("<think", StringComparison.OrdinalIgnoreCase);
                if (tag >= 0) value = value[..tag];
                for (var size = 1; size < 7 && size <= value.Length; size++)
                    if ("<think>".StartsWith(value[^size..], StringComparison.OrdinalIgnoreCase))
                    { value = value[..^size]; break; }
                return value;
            }
        }
        catch (JsonException) { }
        return "";
    }
}
