using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Services;

public static class DiffAnchorBuilder
{
    public static IReadOnlyList<int> BuildChangeAnchors(IReadOnlyList<FileDiffLine> lines)
    {
        var anchors = new List<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].LineType == FileDiffLineType.Unchanged)
            {
                continue;
            }

            if (i == 0 || lines[i - 1].LineType == FileDiffLineType.Unchanged)
            {
                anchors.Add(i);
            }
        }

        return anchors;
    }
}
