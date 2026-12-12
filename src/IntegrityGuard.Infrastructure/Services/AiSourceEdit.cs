namespace IntegrityGuard.Infrastructure.Services;

public sealed record AiSourceEdit(string OldCode, string NewCode);
public static class AiFocusedEdits
{
    public static string Apply(string source, IReadOnlyList<AiSourceEdit> edits)
    {
        if (edits.Count is < 1 or > 16) throw new InvalidDataException("One to sixteen focused edits are required.");
        try { return ApplyExact(source, edits); }
        catch (InvalidDataException ex) when (ex.Message.StartsWith("The approved source is stale or ambiguous.", StringComparison.Ordinal))
        {
            if (TryApplyChangedLines(source, edits, out var lined)) return lined;
            throw;
        }
    }

    private static string ApplyExact(string source, IReadOnlyList<AiSourceEdit> edits)
    {
        var spans = new List<(int Start,int End,string Text)>();
        foreach(var edit in edits)
        {
            if(string.IsNullOrEmpty(edit.OldCode) || edit.OldCode==edit.NewCode) throw new InvalidDataException("An edit must identify and change existing source.");
            var start=source.IndexOf(edit.OldCode,StringComparison.Ordinal);
            if(start<0 || source.IndexOf(edit.OldCode,start+1,StringComparison.Ordinal)>=0)
                throw new InvalidDataException("The approved source is stale or ambiguous. Refresh the finding context; no fuzzy match was applied.");
            spans.Add((start,start+edit.OldCode.Length,edit.NewCode));
        }
        spans.Sort((a,b)=>a.Start.CompareTo(b.Start));
        if(spans.Zip(spans.Skip(1)).Any(pair=>pair.First.End>pair.Second.Start)) throw new InvalidDataException("Overlapping edits were rejected.");
        foreach(var span in spans.AsEnumerable().Reverse()) source=source[..span.Start]+span.Text+source[span.End..];
        return source;
    }

    /// <summary>
    /// When the excerpt is not an exact substring (line endings differ, or lines were inserted around the change),
    /// replace each changed line span that still occurs once. An ambiguous or missing span is left unmatched.
    /// </summary>
    private static bool TryApplyChangedLines(string source, IReadOnlyList<AiSourceEdit> edits, out string result)
    {
        result = source;
        var newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : source.Contains('\r') ? "\r" : "\n";
        var endsWithNewline = source.EndsWith('\n') || source.EndsWith('\r');
        var lines = ContentLines(source);
        var replacements = new List<(int Start, int Count, string[] Insert)>();
        foreach (var edit in edits)
        {
            if (string.IsNullOrEmpty(edit.OldCode) || edit.OldCode == edit.NewCode) return false;
            var oldLines = ContentLines(edit.OldCode);
            var newLines = ContentLines(edit.NewCode);
            if (oldLines.Length > 800 || newLines.Length > 800) return false;
            foreach (var hunk in LineHunks(oldLines, newLines))
            {
                if (hunk.Count == 0) return false;
                var at = FindUnique(lines, oldLines.AsSpan(hunk.Start, hunk.Count));
                if (at < 0) return false;
                replacements.Add((at, hunk.Count, hunk.Insert));
            }
        }
        if (replacements.Count == 0) return false;
        replacements.Sort((a, b) => a.Start.CompareTo(b.Start));
        if (replacements.Zip(replacements.Skip(1)).Any(pair => pair.First.Start + pair.First.Count > pair.Second.Start)) return false;
        foreach (var hunk in replacements.AsEnumerable().Reverse())
            lines = [..lines[..hunk.Start], ..hunk.Insert, ..lines[(hunk.Start + hunk.Count)..]];
        result = string.Join(newline, lines);
        if (endsWithNewline) result += newline;
        return true;
    }

    private static int FindUnique(IReadOnlyList<string> source, ReadOnlySpan<string> span)
    {
        var found = -1;
        for (var i = 0; i <= source.Count - span.Length; i++)
        {
            var same = true;
            for (var j = 0; j < span.Length; j++)
                if (!string.Equals(source[i + j], span[j], StringComparison.Ordinal)) { same = false; break; }
            if (!same) continue;
            if (found >= 0) return -1;
            found = i;
        }
        return found;
    }

    private static List<(int Start, int Count, string[] Insert)> LineHunks(string[] oldLines, string[] newLines)
    {
        var n = oldLines.Length;
        var m = newLines.Length;
        var dp = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
            for (var j = m - 1; j >= 0; j--)
                dp[i, j] = oldLines[i] == newLines[j] ? dp[i + 1, j + 1] + 1 : Math.Max(dp[i + 1, j], dp[i, j + 1]);
        var hunks = new List<(int Start, int Count, string[] Insert)>();
        var removed = new List<string>();
        var added = new List<string>();
        var start = 0;
        int oi = 0, ni = 0;
        void Flush()
        {
            if (removed.Count == 0 && added.Count == 0) return;
            hunks.Add((start, removed.Count, added.ToArray()));
            removed.Clear();
            added.Clear();
        }
        while (oi < n || ni < m)
        {
            if (oi < n && ni < m && oldLines[oi] == newLines[ni]) { Flush(); oi++; ni++; }
            else if (ni == m || (oi < n && dp[oi + 1, ni] >= dp[oi, ni + 1]))
            {
                if (removed.Count == 0 && added.Count == 0) start = oi;
                removed.Add(oldLines[oi]);
                oi++;
            }
            else
            {
                if (removed.Count == 0 && added.Count == 0) start = oi;
                added.Add(newLines[ni]);
                ni++;
            }
        }
        Flush();
        return hunks;
    }

    private static string[] ContentLines(string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal).Split('\n');
        return lines.Length > 0 && lines[^1].Length == 0 ? lines[..^1] : lines;
    }
}
