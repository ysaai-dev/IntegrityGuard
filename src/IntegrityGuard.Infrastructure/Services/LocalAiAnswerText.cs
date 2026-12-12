using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public static class LocalAiAnswerText
{
    public static string FormatForDisplay(string text)
    {
        // Formatting prose must never rewrite operators, indentation or numbered
        // literals inside generated code. Fences are retained for copying.
        var parts = Regex.Split(text.Replace("\r\n", "\n"), @"(```[^\n]*\n.*?```)", RegexOptions.Singleline);
        return string.Concat(parts.Select((part, index) => index % 2 == 1 ? part : FormatProse(part))).Trim();
    }

    private static string FormatProse(string text)
    {
        text = text.Replace("\r\n", "\n");
        text = Regex.Replace(text, @"\*\*(.+?)\*\*", "$1");
        text = Regex.Replace(text, @"`([^`\n]+)`", "$1");
        text = Regex.Replace(text, @"(?m)^#{1,6}\s+", "");
        // Reflow model-generated inline lists without splitting decimals or version numbers.
        text = Regex.Replace(text, @"[ \t]+(?=\d{1,2}[.)][ \t]+)", "\n");
        text = Regex.Replace(text, @"\n{2,}(?=\d{1,2}[.)][ \t]+|[-•][ \t]+)", "\n");
        text = Regex.Replace(text, @"\n{3,}", "\n\n");
        // Long plain-prose answers also need paragraph spacing in the plain-text
        // answer view. Preserve list items and keep fenced code out of this path.
        return string.Join("\n", text.Split('\n').Select(line =>
        {
            if (line.Length <= 360 || Regex.IsMatch(line, @"^\s*(?:\d+[.)]|[-•])\s")) return line;
            var sentences = Regex.Split(line, @"(?<=[.!?])[ \t]+(?=[A-Z])");
            var paragraphs = new List<string>();
            var paragraph = new List<string>();
            var length = 0;
            foreach (var sentence in sentences)
            {
                paragraph.Add(sentence);
                length += sentence.Length;
                if (length < 240) continue;
                paragraphs.Add(string.Join(" ", paragraph));
                paragraph.Clear();
                length = 0;
            }
            if (paragraph.Count > 0) paragraphs.Add(string.Join(" ", paragraph));
            return string.Join("\n\n", paragraphs);
        }));
    }

    public static AiAnswerUpdate WithValidatedReferences(string answer, IReadOnlyList<AiDocumentationSource> sources)
    {
        var references = Regex.Matches(answer, @"\[[DFS][0-9]+\]").Select(x => x.Value.Trim('[', ']')).ToHashSet();
        if (references.Count > 0 && references.All(reference => sources.Any(s => s.Reference == reference)))
            return new(answer, true, sources);

        // A warning alone still lets an unsupported generated claim look authoritative.
        // Show the original retrieved help instead, clearly identified as documentation.
        var source = sources.FirstOrDefault();
        return new(source == null ? "No supporting product documentation was found. Try a more specific product question."
            : $"{(source.Reference == "F1" ? "Approved finding snapshot" : source.Reference == "S1" ? "Approved scan/change snapshot" : "Product documentation")} [{source.Reference}]\n\n{source.Text}", true, sources,
            "The model did not provide valid source references. Showing product documentation instead.");
    }

    public static string ParseResponse(string content, int maximumAnswerLength = 2400, bool preserveCodeLiterals = false)
    {
        try
        {
            using var json = JsonDocument.Parse(content);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Any(p => p.Name is not ("answer" or "sourceIds")) ||
                root.EnumerateObject().Select(p => p.Name).Distinct().Count() != root.EnumerateObject().Count() ||
                !root.TryGetProperty("answer", out var answer) || answer.ValueKind != JsonValueKind.String)
                throw new JsonException();
            var text = preserveCodeLiterals ? answer.GetString()! : FinalOnly(answer.GetString()!);
            if (text.Length == 0 || text.Length > Math.Min(maximumAnswerLength, AiCodeSuggestionPolicy.AnswerLimit)) throw new JsonException();
            if (root.TryGetProperty("sourceIds", out var sourceIds))
            {
                if (sourceIds.ValueKind != JsonValueKind.Array || sourceIds.GetArrayLength() is < 1 or > 3)
                    throw new JsonException();
                var ids = new List<string>();
                foreach (var id in sourceIds.EnumerateArray())
                {
                    if (id.ValueKind != JsonValueKind.String || !Regex.IsMatch(id.GetString()!, @"\A[DFS][0-9]+\z"))
                        throw new JsonException();
                    ids.Add($"[{id.GetString()}]");
                }
                // Citation IDs are structured separately. Remove a model-written
                // trailing source footer before appending the validated display form.
                text = Regex.Replace(text, @"(?:\r?\n)+[ \t]*Sources?:[ \t]*(?:\[?[DFS][0-9]+\]?[ ,;]*)+[ \t]*\z", "", RegexOptions.IgnoreCase).TrimEnd();
                text += "\n\nSources: " + string.Join(" ", ids.Distinct());
            }
            return text;
        }
        catch (JsonException)
        {
            throw new InvalidDataException("The local model did not return a valid final answer. Retry or select another model in Settings → Ask yAI.");
        }
    }

    public static string FinalOnly(string content)
    {
        // A closing tag without an opening tag occurs with some model templates.
        var end = content.LastIndexOf("</think>", StringComparison.OrdinalIgnoreCase);
        if (end >= 0) content = content[(end + "</think>".Length)..];
        var start = content.IndexOf("<think>", StringComparison.OrdinalIgnoreCase);
        if (start >= 0) content = content[..start];
        return content.Trim();
    }
}
