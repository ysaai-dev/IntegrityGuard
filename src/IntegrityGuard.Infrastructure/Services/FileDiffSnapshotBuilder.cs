using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Infrastructure.Services;

internal static class FileDiffSnapshotBuilder
{
    public static string? TryBuildSnapshot(
        FileChange change,
        Baseline baseline,
        MonitoredTarget target,
        IPathSafetyService pathSafetyService)
    {
        var baselineRelativePath = change.ChangeType == FileChangeType.Renamed && !string.IsNullOrEmpty(change.PreviousRelativePath)
            ? change.PreviousRelativePath
            : change.RelativePath;

        var baselineFile = baseline.Files.FirstOrDefault(
            f => string.Equals(f.RelativePath, baselineRelativePath, StringComparison.OrdinalIgnoreCase));

        var baselinePath = BaselineBackupPathResolver.ResolveFromBaseline(baseline, baselineFile, baselineRelativePath);

        string? currentPath = null;
        if (change.ChangeType != FileChangeType.Deleted)
        {
            try
            {
                var resolved = pathSafetyService.GetSafeFullPath(target.RootPath, change.RelativePath);
                if (File.Exists(resolved))
                {
                    currentPath = resolved;
                }
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        var needsBaseline = change.ChangeType is FileChangeType.Modified or FileChangeType.Renamed or FileChangeType.Deleted;
        if (needsBaseline && baselinePath is null)
        {
            return null;
        }

        if (change.ChangeType == FileChangeType.Added && currentPath is null)
        {
            return null;
        }

        var baselineText = string.Empty;
        var currentText = string.Empty;

        if (baselinePath is not null
            && !FileContentClassifier.TryReadTextFile(
                baselinePath,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out baselineText,
                out _))
        {
            return null;
        }

        if (currentPath is not null
            && !FileContentClassifier.TryReadTextFile(
                currentPath,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out currentText,
                out _))
        {
            return null;
        }

        IReadOnlyList<FileDiffLine> lines;
        if (change.ChangeType == FileChangeType.Added)
        {
            lines = FileDiffPresentationBuilder.BuildAddedFileLines(currentText);
        }
        else if (change.ChangeType == FileChangeType.Deleted)
        {
            lines = FileDiffPresentationBuilder.BuildDeletedFileLines(baselineText);
        }
        else if (change.ChangeType == FileChangeType.Renamed
            && string.Equals(change.BaselineHash, change.CurrentHash, StringComparison.OrdinalIgnoreCase))
        {
            lines = FileDiffPresentationBuilder.BuildCurrentFilePreview(currentText);
        }
        else
        {
            lines = FileDiffEngine.ComputeTextDiff(baselineText, currentText).Lines;
        }

        return FileDiffEngine.SerializeLines(lines);
    }
}
