using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;

namespace IntegrityGuard.Infrastructure.Services.Remediation;

public static class RemediationChangePreview
{
    private const string PreviewSuffix = ".integrityguard-fix-preview.txt";
    private const int MaxInputBytes = 256 * 1024;
    private const int MaxInputLines = 4000;
    private const int MaxLines = 16;
    private const int MaxLineLength = 240;

    internal static bool TryRecord(string backupPath, string updatedPath)
    {
        try
        {
            var preview = Compare(backupPath, updatedPath);
            if (preview is null) return false;

            using var stream = new FileStream(backupPath + PreviewSuffix, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream);
            writer.Write(preview);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static string Read(RemediationHistoryListItem item, IPathSafetyService pathSafety)
    {
        if (!item.CanViewChange || item.BackupDirectory is not { } backupDirectory)
            return "No change preview is available for this entry.";

        try
        {
            var backupPath = pathSafety.GetSafeFullPath(backupDirectory, item.RelativePath);
            var previewPath = pathSafety.GetSafeFullPath(backupDirectory, item.RelativePath + PreviewSuffix);
            if (FileContentClassifier.TryReadTextFile(previewPath, MaxInputBytes, out var recorded, out _)
                && !string.IsNullOrWhiteSpace(recorded))
                return "Recorded at the time of the fix\n\n" + recorded;

            if (!item.CanOpenFile)
                return "The original monitored folder is unavailable for comparison.";

            var currentPath = pathSafety.GetSafeFullPath(item.TargetRootPath!, item.RelativePath);
            var preview = Compare(backupPath, currentPath);
            if (preview is not null)
                return "Backup compared with the current file. This can include later edits.\n\n" + preview;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            return "The saved preview or comparison files could not be opened.";
        }

        return "A text comparison is unavailable. The backup or current file may be missing, binary, or too large.";
    }

    private static string? Compare(string beforePath, string afterPath)
    {
        if (!FileContentClassifier.TryReadTextFile(beforePath, MaxInputBytes, out var before, out _)
            || !FileContentClassifier.TryReadTextFile(afterPath, MaxInputBytes, out var after, out _))
            return null;
        if (before.AsSpan().Count('\n') >= MaxInputLines || after.AsSpan().Count('\n') >= MaxInputLines)
            return null;

        var changes = FileDiffEngine.ComputeTextDiff(before, after).Lines
            .Where(line => line.LineType != FileDiffLineType.Unchanged).ToList();
        if (changes.Count == 0) return "No text lines differ in this comparison.";

        var lines = changes.Take(MaxLines).Select(line =>
        {
            var prefix = line.LineType == FileDiffLineType.Deleted ? "−" : "+";
            var number = line.NewLineNumber ?? line.OldLineNumber;
            var text = line.Text.Length <= MaxLineLength ? line.Text : line.Text[..MaxLineLength] + "…";
            return $"{prefix} {number}  {text}";
        });
        return string.Join('\n', lines) + (changes.Count > MaxLines ? $"\n… {changes.Count - MaxLines} more changed lines" : "");
    }
}
