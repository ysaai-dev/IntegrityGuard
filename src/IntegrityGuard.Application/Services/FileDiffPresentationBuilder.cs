using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Services;

public static class FileDiffPresentationBuilder
{
    public static IReadOnlyList<FileDiffLine> BuildCurrentFilePreview(string currentText)
    {
        var lines = SplitLines(currentText);
        var result = new List<FileDiffLine>(lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            result.Add(new FileDiffLine
            {
                NewLineNumber = i + 1,
                LineType = FileDiffLineType.Unchanged,
                Text = lines[i]
            });
        }

        return result;
    }

    public static IReadOnlyList<FileDiffLine> BuildAddedFileLines(string currentText)
    {
        var lines = SplitLines(currentText);
        if (lines.Length == 0)
        {
            return
            [
                new FileDiffLine
                {
                    NewLineNumber = 1,
                    LineType = FileDiffLineType.Inserted,
                    Text = "(empty file)"
                }
            ];
        }

        var result = new List<FileDiffLine>(lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            result.Add(new FileDiffLine
            {
                NewLineNumber = i + 1,
                LineType = FileDiffLineType.Inserted,
                Text = lines[i]
            });
        }

        return result;
    }

    public static IReadOnlyList<FileDiffLine> BuildDeletedFileLines(string baselineText)
    {
        var lines = SplitLines(baselineText);
        if (lines.Length == 0)
        {
            return
            [
                new FileDiffLine
                {
                    OldLineNumber = 1,
                    LineType = FileDiffLineType.Deleted,
                    Text = "(empty file)"
                }
            ];
        }

        var result = new List<FileDiffLine>(lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            result.Add(new FileDiffLine
            {
                OldLineNumber = i + 1,
                LineType = FileDiffLineType.Deleted,
                Text = lines[i]
            });
        }

        return result;
    }

    private static string[] SplitLines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        return text.Replace("\r\n", "\n").Split('\n');
    }
}
