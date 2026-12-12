using System.Text;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Bounded, read-only excerpt of the selected finding's local file; no model-directed paths.</summary>
public static class FindingCodeExcerpt
{
    public sealed record Snapshot(string Excerpt,string Fingerprint);
    public static string Read(string root,string relativePath,int? lineNumber)=>ReadSnapshot(root,relativePath,lineNumber).Excerpt;
    public static Snapshot ReadSnapshot(string root, string relativePath, int? lineNumber)
    {
        root = Path.GetFullPath(root);
        if (Path.IsPathRooted(relativePath) || relativePath.Contains(':')) throw new IOException("Only a relative finding path is supported.");
        var full = Path.GetFullPath(Path.Combine(root, relativePath));
        var relative = Path.GetRelativePath(root, full);
        if (relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar) || Path.IsPathRooted(relative))
            throw new IOException("The finding file must be inside its monitored folder.");
        var name = Path.GetFileName(full).ToLowerInvariant();
        if (name.StartsWith(".env") || name.Contains("secret") || name.Contains("credential") ||
            new[] { ".pem", ".key", ".pfx", ".p12", ".iglicense" }.Contains(Path.GetExtension(name)))
            throw new IOException("This file may contain credentials or keys and cannot be attached as code.");
        void CheckLinks()
        {
            for (var part = full; part != null; part = Path.GetDirectoryName(part))
                if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked files and folders are not supported for code excerpts.");
        }
        CheckLinks();
        using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > 262144) throw new IOException("The file is too large for a code excerpt (limit 256 KB).");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        CheckLinks();
        if (bytes.Contains((byte)0)) throw new IOException("Only UTF-8 text source files are supported; binary or UTF-16 files are excluded.");
        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF'); }
        catch (DecoderFallbackException) { throw new IOException("The file is not valid UTF-8 text."); }
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var target = lineNumber ?? 1;
        var staleLine = target < 1 || target > lines.Length;
        var focus = Math.Clamp(target, 1, lines.Length);
        var first = Math.Max(0, Math.Min(focus - 16, lines.Length - 40));
        var last = Math.Min(lines.Length, first + 40);
        var result = new StringBuilder($"Read-only snapshot of current disk content; not verified against the scan. File type: {Path.GetExtension(full)}. Line numbers refer to the file.\n");
        if (staleLine)
            result.AppendLine($"[Recorded line {target} is outdated or invalid: current file has {lines.Length} line(s). Showing a bounded fallback excerpt, not a verified finding location. Verify against a fresh scan.]");
        for (var i = first; i < last; i++)
        {
            var line = $"{i + 1}: {lines[i]}\n";
            if (result.Length + line.Length > 2900) { result.Append("[Excerpt shortened; remaining code omitted]"); break; }
            result.Append(line);
        }
        if (first > 0 || last < lines.Length)
        {
            var note = $"\n[Additional code omitted outside the requested lines {first + 1}-{last} of {lines.Length}; review the full file.]\n";
            result.Append(result.Length + note.Length <= 3000 ? note : "\n[Additional code omitted; review the full file.]");
        }
        return new(result.ToString(),Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
    }
}
