using System.Text;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Helpers;

internal static class RestoreHistoryDetailFormatter
{
    private const int MaxListedFiles = 100;

    public static string Format(RestoreHistoryDetail detail)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Target: {detail.TargetName}");
        sb.AppendLine($"Folder: {detail.TargetRootPath}");
        sb.AppendLine($"Baseline: {detail.BaselineDisplay}");
        sb.AppendLine($"Started: {detail.StartedUtc.ToLocalTime():g}");

        if (detail.CompletedUtc is DateTime completed)
        {
            sb.AppendLine($"Completed: {completed.ToLocalTime():g}");
            var duration = completed - detail.StartedUtc;
            if (duration.TotalSeconds >= 1)
            {
                sb.AppendLine($"Duration: {FormatDuration(duration)}");
            }
        }

        sb.AppendLine($"Status: {detail.StatusDisplay}");
        sb.AppendLine($"Result: {detail.FilesRestored} of {detail.FilesRequested} file(s) restored");

        var failed = detail.Files.Count(f =>
            !string.Equals(f.StatusDisplay, "Completed", StringComparison.OrdinalIgnoreCase));
        if (failed > 0)
        {
            sb.AppendLine($"Per-file failures: {failed}");
        }

        if (detail.RemoveAddedFiles)
        {
            sb.AppendLine("Delete extras: enabled (files not in baseline were removed with backup).");
        }

        if (!string.IsNullOrWhiteSpace(detail.RequestedBy) && detail.RequestedBy != "—")
        {
            sb.AppendLine($"Requested by: {detail.RequestedBy}");
        }

        if (!string.IsNullOrWhiteSpace(detail.Notes))
        {
            sb.AppendLine($"Notes: {detail.Notes.Trim()}");
        }

        if (detail.Files.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Files:");
            var listed = detail.Files.Take(MaxListedFiles);
            foreach (var file in listed)
            {
                var line = $"  • {file.RelativePath} — {file.StatusDisplay}";
                if (!string.IsNullOrWhiteSpace(file.ErrorMessage))
                {
                    line += $" ({file.ErrorMessage.Trim()})";
                }

                sb.AppendLine(line);
            }

            if (detail.Files.Count > MaxListedFiles)
            {
                sb.AppendLine($"  … and {detail.Files.Count - MaxListedFiles} more.");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private static string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalMinutes >= 1)
        {
            return $"{(int)duration.TotalMinutes} min {duration.Seconds} sec";
        }

        return $"{duration.TotalSeconds:F1} sec";
    }
}
