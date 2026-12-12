using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class FileDiffService(
    IntegrityGuardDbContext dbContext,
    IPathSafetyService pathSafetyService) : IFileDiffService
{
    public async Task<FileDiffResult> GetDiffAsync(Guid fileChangeId, CancellationToken cancellationToken = default)
    {
        var change = await dbContext.FileChanges
            .AsNoTracking()
            .Include(c => c.Scan!)
                .ThenInclude(s => s!.MonitoredTarget)
            .FirstOrDefaultAsync(c => c.Id == fileChangeId, cancellationToken)
            ?? throw new KeyNotFoundException($"File change {fileChangeId} was not found.");

        var scan = change.Scan!;
        var target = scan.MonitoredTarget
            ?? throw new InvalidOperationException("Scan is missing monitored target metadata.");

        if (!string.IsNullOrWhiteSpace(change.DiffText))
        {
            var storedLines = FileDiffEngine.DeserializeLines(change.DiffText);
            if (storedLines.Count > 0)
            {
                return new FileDiffResult
                {
                    FileChangeId = change.Id,
                    IsRecordedScanDiff = true,
                    TargetName = target.Name,
                    RelativePath = change.RelativePath,
                    PreviousRelativePath = change.PreviousRelativePath,
                    ChangeType = change.ChangeType,
                    ContentKind = FileDiffContentKind.Text,
                    BaselineHash = change.BaselineHash,
                    CurrentHash = change.CurrentHash,
                    Lines = storedLines,
                    ChangeAnchorIndices = DiffAnchorBuilder.BuildChangeAnchors(storedLines)
                };
            }
        }

        return await BuildDiffForChangeAsync(change, target,
            scan.BaselineId ?? throw new InvalidOperationException("File change comparison requires a baseline."), cancellationToken);
    }

    public async Task<FileDiffResult> GetComparisonDiffAsync(
        Guid monitoredTargetId,
        Guid baselineId,
        IntegrityComparisonEntry entry,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {monitoredTargetId} was not found.");

        var change = new Domain.Entities.FileChange
        {
            Id = Guid.Empty,
            ChangeType = entry.ChangeType,
            RelativePath = entry.RelativePath,
            PreviousRelativePath = entry.PreviousRelativePath,
            BaselineHash = entry.BaselineHash,
            CurrentHash = entry.CurrentHash,
            BaselineSize = entry.BaselineSize,
            CurrentSize = entry.CurrentSize,
            BaselineModifiedUtc = entry.BaselineModifiedUtc,
            CurrentModifiedUtc = entry.CurrentModifiedUtc
        };

        return await BuildDiffForChangeAsync(change, target, baselineId, cancellationToken);
    }

    private async Task<FileDiffResult> BuildDiffForChangeAsync(
        Domain.Entities.FileChange change,
        Domain.Entities.MonitoredTarget target,
        Guid baselineId,
        CancellationToken cancellationToken)
    {
        var baselineRelativePath = change.ChangeType == FileChangeType.Renamed && !string.IsNullOrEmpty(change.PreviousRelativePath)
            ? change.PreviousRelativePath
            : change.RelativePath;

        var backupResolution = await BaselineBackupPathResolver.ResolveAsync(
            dbContext,
            baselineId,
            baselineRelativePath,
            cancellationToken);
        var baselineFile = backupResolution.BaselineFile;
        var baselinePath = backupResolution.BackupPath;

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
                // Leave currentPath null; message below.
            }
        }

        var hasBaselineContent = baselinePath is not null;
        var hasCurrentContent = currentPath is not null;

        if (!hasBaselineContent && !hasCurrentContent)
        {
            return BuildMetadataOnlyResult(change, target.Name, "No baseline copy and no current file are available for comparison.");
        }

        if (change.ChangeType == FileChangeType.Added)
        {
            return BuildAddedResult(change, target, currentPath, hasCurrentContent);
        }

        if (change.ChangeType == FileChangeType.Deleted)
        {
            return BuildDeletedResult(change, target, baselinePath, hasBaselineContent, baselineFile);
        }

        if (change.ChangeType == FileChangeType.Renamed)
        {
            return BuildRenamedResult(
                change,
                target,
                baselinePath,
                currentPath,
                hasBaselineContent,
                hasCurrentContent,
                baselineFile);
        }

        if (!hasBaselineContent && change.ChangeType == FileChangeType.Modified)
        {
            if (hasCurrentContent
                && FileContentClassifier.TryReadTextFile(
                    currentPath!,
                    FileContentClassifier.DefaultMaxTextDiffBytes,
                    out var currentPreview,
                    out _))
            {
                var previewLines = FileDiffPresentationBuilder.BuildCurrentFilePreview(currentPreview);
                return new FileDiffResult
                {
                    FileChangeId = change.Id,
                    TargetName = target.Name,
                    RelativePath = change.RelativePath,
                    PreviousRelativePath = change.PreviousRelativePath,
                    ChangeType = change.ChangeType,
                    ContentKind = FileDiffContentKind.Text,
                    BaselineHash = change.BaselineHash,
                    CurrentHash = change.CurrentHash,
                    Message = BuildMissingBaselineCopyMessage(target, baselineFile),
                    Lines = previewLines,
                    ChangeAnchorIndices = []
                };
            }

            return BuildMetadataOnlyResult(change, target.Name, BuildMissingBaselineCopyMessage(target, baselineFile));
        }

        string baselineText = string.Empty;
        string currentText = string.Empty;

        if (hasBaselineContent && !FileContentClassifier.TryReadTextFile(
                baselinePath!,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out baselineText,
                out var baselineError))
        {
            return BuildBinaryOrErrorResult(change, target.Name, baselineError ?? "Unable to read baseline file.");
        }

        if (hasCurrentContent && !FileContentClassifier.TryReadTextFile(
                currentPath!,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out currentText,
                out var currentError))
        {
            return BuildBinaryOrErrorResult(change, target.Name, currentError ?? "Unable to read current file.");
        }

        var (lines, anchors) = FileDiffEngine.ComputeTextDiff(baselineText, currentText);

        return new FileDiffResult
        {
            FileChangeId = change.Id,
            TargetName = target.Name,
            RelativePath = change.RelativePath,
            PreviousRelativePath = change.PreviousRelativePath,
            ChangeType = change.ChangeType,
            ContentKind = FileDiffContentKind.Text,
            BaselineHash = change.BaselineHash,
            CurrentHash = change.CurrentHash,
            Lines = lines,
            ChangeAnchorIndices = anchors
        };
    }

    private static FileDiffResult BuildRenamedResult(
        Domain.Entities.FileChange change,
        Domain.Entities.MonitoredTarget target,
        string? baselinePath,
        string? currentPath,
        bool hasBaselineContent,
        bool hasCurrentContent,
        Domain.Entities.BaselineFile? baselineFile)
    {
        var renameBanner = BuildRenameMessage(change);

        if (!hasBaselineContent)
        {
            if (hasCurrentContent
                && currentPath is not null
                && FileContentClassifier.TryReadTextFile(
                    currentPath,
                    FileContentClassifier.DefaultMaxTextDiffBytes,
                    out var currentPreview,
                    out _))
            {
                var previewLines = FileDiffPresentationBuilder.BuildCurrentFilePreview(currentPreview);
                return new FileDiffResult
                {
                    FileChangeId = change.Id,
                    TargetName = target.Name,
                    RelativePath = change.RelativePath,
                    PreviousRelativePath = change.PreviousRelativePath,
                    ChangeType = change.ChangeType,
                    ContentKind = FileDiffContentKind.Text,
                    BaselineHash = change.BaselineHash,
                    CurrentHash = change.CurrentHash,
                    Message = renameBanner + " " + BuildMissingBaselineCopyMessage(target, baselineFile),
                    Lines = previewLines,
                    ChangeAnchorIndices = []
                };
            }

            return BuildMetadataOnlyResult(
                change,
                target.Name,
                renameBanner + " " + BuildMissingBaselineCopyMessage(target, baselineFile));
        }

        if (!hasCurrentContent || currentPath is null)
        {
            return BuildMetadataOnlyResult(
                change,
                target.Name,
                renameBanner + " The file at the new path is no longer on disk.");
        }

        if (!FileContentClassifier.TryReadTextFile(
                baselinePath!,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out var baselineText,
                out var baselineError))
        {
            return BuildBinaryOrErrorResult(change, target.Name, baselineError ?? "Unable to read baseline copy.");
        }

        if (!FileContentClassifier.TryReadTextFile(
                currentPath,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out var currentText,
                out var currentError))
        {
            return BuildBinaryOrErrorResult(change, target.Name, currentError ?? "Unable to read current file.");
        }

        var contentUnchanged = string.Equals(change.BaselineHash, change.CurrentHash, StringComparison.OrdinalIgnoreCase)
            || string.Equals(baselineText, currentText, StringComparison.Ordinal);

        IReadOnlyList<FileDiffLine> lines;
        IReadOnlyList<int> anchors;
        string message;

        if (contentUnchanged)
        {
            lines = FileDiffPresentationBuilder.BuildCurrentFilePreview(currentText);
            anchors = [];
            message = renameBanner + " File content is unchanged (shown below).";
        }
        else
        {
            (lines, anchors) = FileDiffEngine.ComputeTextDiff(baselineText, currentText);
            message = renameBanner + " Content also changed — highlights below compare old (baseline path) vs new path.";
        }

        return new FileDiffResult
        {
            FileChangeId = change.Id,
            TargetName = target.Name,
            RelativePath = change.RelativePath,
            PreviousRelativePath = change.PreviousRelativePath,
            ChangeType = change.ChangeType,
            ContentKind = FileDiffContentKind.Text,
            BaselineHash = change.BaselineHash,
            CurrentHash = change.CurrentHash,
            Message = message,
            Lines = lines,
            ChangeAnchorIndices = anchors
        };
    }

    private static string BuildRenameMessage(Domain.Entities.FileChange change)
    {
        if (!string.IsNullOrEmpty(change.PreviousRelativePath))
        {
            return $"Renamed from '{change.PreviousRelativePath}' to '{change.RelativePath}'.";
        }

        return $"File renamed to '{change.RelativePath}'.";
    }

    private static FileDiffResult BuildAddedResult(
        Domain.Entities.FileChange change,
        Domain.Entities.MonitoredTarget target,
        string? currentPath,
        bool hasCurrentContent)
    {
        if (!hasCurrentContent || currentPath is null)
        {
            return BuildMetadataOnlyResult(
                change,
                target.Name,
                "This file was added after the baseline, but it is no longer on disk.");
        }

        if (!FileContentClassifier.TryReadTextFile(
                currentPath,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out var currentText,
                out var error))
        {
            return BuildBinaryOrErrorResult(
                change,
                target.Name,
                error ?? "Unable to read the added file.");
        }

        var lines = FileDiffPresentationBuilder.BuildAddedFileLines(currentText);
        return new FileDiffResult
        {
            FileChangeId = change.Id,
            TargetName = target.Name,
            RelativePath = change.RelativePath,
            PreviousRelativePath = change.PreviousRelativePath,
            ChangeType = change.ChangeType,
            ContentKind = FileDiffContentKind.Text,
            BaselineHash = change.BaselineHash,
            CurrentHash = change.CurrentHash,
            Message = "This file was not in the baseline. All lines below are new.",
            Lines = lines,
            ChangeAnchorIndices = lines.Count > 0 ? [0] : []
        };
    }

    private static FileDiffResult BuildDeletedResult(
        Domain.Entities.FileChange change,
        Domain.Entities.MonitoredTarget target,
        string? baselinePath,
        bool hasBaselineContent,
        Domain.Entities.BaselineFile? baselineFile)
    {
        if (!hasBaselineContent || baselinePath is null)
        {
            return BuildMetadataOnlyResult(
                change,
                target.Name,
                BuildMissingBaselineCopyMessage(target, baselineFile)
                    + " Deleted files need a baseline copy to show removed content.");
        }

        if (!FileContentClassifier.TryReadTextFile(
                baselinePath,
                FileContentClassifier.DefaultMaxTextDiffBytes,
                out var baselineText,
                out var error))
        {
            return BuildBinaryOrErrorResult(change, target.Name, error ?? "Unable to read baseline copy.");
        }

        var lines = FileDiffPresentationBuilder.BuildDeletedFileLines(baselineText);
        return new FileDiffResult
        {
            FileChangeId = change.Id,
            TargetName = target.Name,
            RelativePath = change.RelativePath,
            PreviousRelativePath = change.PreviousRelativePath,
            ChangeType = change.ChangeType,
            ContentKind = FileDiffContentKind.Text,
            BaselineHash = change.BaselineHash,
            CurrentHash = change.CurrentHash,
            Message = "This file was removed after the baseline. All lines below were deleted.",
            Lines = lines,
            ChangeAnchorIndices = lines.Count > 0 ? [0] : []
        };
    }

    private static FileDiffResult BuildMetadataOnlyResult(Domain.Entities.FileChange change, string targetName, string message)
    {
        return new FileDiffResult
        {
            FileChangeId = change.Id,
            TargetName = targetName,
            RelativePath = change.RelativePath,
            PreviousRelativePath = change.PreviousRelativePath,
            ChangeType = change.ChangeType,
            ContentKind = FileDiffContentKind.Unavailable,
            BaselineHash = change.BaselineHash,
            CurrentHash = change.CurrentHash,
            Message = message,
            Lines = [],
            ChangeAnchorIndices = []
        };
    }

    private static string BuildMissingBaselineCopyMessage(Domain.Entities.MonitoredTarget target, Domain.Entities.BaselineFile? baselineFile)
    {
        if (baselineFile is null)
        {
            return "This file is not listed in the baseline used for this scan, so there is no baseline content to compare.";
        }

        if (!string.IsNullOrEmpty(baselineFile.BackupStoragePath))
        {
            return "The baseline copy path is recorded but the file is missing from disk under Program Data. "
                + "Create a new baseline to capture fresh copies, then run a scan after changes.";
        }

        if (!target.StoreBaselineCopies)
        {
            return "This baseline stores file hashes only (Store baseline copies was off when the baseline was created). "
                + "Create a new baseline with copies enabled, then run scans after changes for line diffs. "
                + "Below is the current file on disk only (not a full comparison).";
        }

        return "No on-disk copy exists for this file in the baseline. Create a new baseline with Store baseline copies enabled.";
    }

    private static FileDiffResult BuildBinaryOrErrorResult(Domain.Entities.FileChange change, string targetName, string message)
    {
        return new FileDiffResult
        {
            FileChangeId = change.Id,
            TargetName = targetName,
            RelativePath = change.RelativePath,
            PreviousRelativePath = change.PreviousRelativePath,
            ChangeType = change.ChangeType,
            ContentKind = FileDiffContentKind.Binary,
            BaselineHash = change.BaselineHash,
            CurrentHash = change.CurrentHash,
            Message = message,
            Lines = [],
            ChangeAnchorIndices = []
        };
    }

}
