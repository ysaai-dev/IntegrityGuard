using System.Text.Json;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;

namespace IntegrityGuard.Infrastructure.Services;

internal static class FileDiffEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static (IReadOnlyList<FileDiffLine> Lines, IReadOnlyList<int> Anchors) ComputeTextDiff(string baselineText, string currentText)
    {
        var diffModel = InlineDiffBuilder.Diff(baselineText, currentText, ignoreWhiteSpace: false, ignoreCase: false);
        var lines = MapLines(diffModel.Lines);
        return (lines, DiffAnchorBuilder.BuildChangeAnchors(lines));
    }

    public static string? SerializeLines(IReadOnlyList<FileDiffLine> lines)
    {
        if (lines.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(lines, JsonOptions);
    }

    public static IReadOnlyList<FileDiffLine> DeserializeLines(string json)
    {
        return JsonSerializer.Deserialize<List<FileDiffLine>>(json, JsonOptions) ?? [];
    }

    private static IReadOnlyList<FileDiffLine> MapLines(IEnumerable<DiffPiece> pieces)
    {
        var oldLine = 1;
        var newLine = 1;
        var result = new List<FileDiffLine>();

        foreach (var piece in pieces)
        {
            var lineType = piece.Type switch
            {
                ChangeType.Inserted => FileDiffLineType.Inserted,
                ChangeType.Deleted => FileDiffLineType.Deleted,
                ChangeType.Modified => FileDiffLineType.Modified,
                _ => FileDiffLineType.Unchanged
            };

            int? oldNum = null;
            int? newNum = null;

            switch (lineType)
            {
                case FileDiffLineType.Inserted:
                    newNum = newLine++;
                    break;
                case FileDiffLineType.Deleted:
                    oldNum = oldLine++;
                    break;
                case FileDiffLineType.Modified:
                    oldNum = oldLine++;
                    newNum = newLine++;
                    break;
                default:
                    oldNum = oldLine++;
                    newNum = newLine++;
                    break;
            }

            var text = piece.Text;
            if (text.EndsWith('\n'))
            {
                text = text[..^1];
                if (text.EndsWith('\r'))
                {
                    text = text[..^1];
                }
            }

            result.Add(new FileDiffLine
            {
                OldLineNumber = oldNum,
                NewLineNumber = newNum,
                LineType = lineType,
                Text = text
            });
        }

        return result;
    }
}
