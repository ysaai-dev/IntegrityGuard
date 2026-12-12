using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class RestoreService(
    IntegrityGuardDbContext dbContext,
    IPathSafetyService pathSafetyService,
    IFileHashService fileHashService,
    IFileSystemScanner fileSystemScanner,
    IOperationService operationService,
    IAuditService auditService,
    IOptions<IntegrityGuardOptions> options,
    ILogger<RestoreService> logger) : IRestoreService
{
    public async Task<IReadOnlyList<RestorableFileItem>> GetRestorableFilesAsync(
        Guid monitoredTargetId,
        Guid baselineId,
        CancellationToken cancellationToken = default)
    {
        var baseline = await dbContext.Baselines
            .Include(b => b.Files)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Id == baselineId && b.MonitoredTargetId == monitoredTargetId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Baseline not found for the selected folder.");

        return baseline.Files
            .OrderBy(f => f.RelativePath, StringComparer.OrdinalIgnoreCase)
            .Select(f => new RestorableFileItem
            {
                RelativePath = f.RelativePath,
                FileSize = f.FileSize,
                HasBackupCopy = BaselineBackupPathResolver.ResolveFromBaseline(baseline, f, f.RelativePath) is not null
            })
            .ToList();
    }

    public async Task<RestoreFolderComparisonResult> CompareFolderToBaselineAsync(
        Guid monitoredTargetId,
        Guid baselineId,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .Include(t => t.ExclusionPatterns)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {monitoredTargetId} was not found.");

        var baseline = await dbContext.Baselines
            .Include(b => b.Files)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Id == baselineId && b.MonitoredTargetId == monitoredTargetId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Baseline not found for the selected folder.");

        var currentFiles = await ScanCurrentFilesAsync(target, cancellationToken);
        var baselineByPath = baseline.Files.ToDictionary(f => f.RelativePath, StringComparer.OrdinalIgnoreCase);
        var comparison = FileIntegrityComparer.Compare(baselineByPath, currentFiles);

        var baselineFileByPath = baseline.Files.ToDictionary(f => f.RelativePath, StringComparer.OrdinalIgnoreCase);

        var items = comparison.Entries
            .Select(entry => MapComparisonEntry(entry, baseline, baselineFileByPath))
            .OrderBy(i => i.ChangeType == FileChangeType.Unchanged ? 1 : 0)
            .ThenBy(i => i.PathDisplay, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new RestoreFolderComparisonResult
        {
            AddedCount = comparison.AddedCount,
            ModifiedCount = comparison.ModifiedCount,
            DeletedCount = comparison.DeletedCount,
            RenamedCount = comparison.RenamedCount,
            PermissionChangedCount = comparison.PermissionChangedCount,
            UnchangedCount = comparison.UnchangedCount,
            Items = items
        };
    }

    private async Task<Dictionary<string, FileMetadataSnapshot>> ScanCurrentFilesAsync(
        MonitoredTarget target,
        CancellationToken cancellationToken)
    {
        var exclusionPatterns = target.ExclusionPatterns
            .Where(p => p.IsEnabled)
            .Select(p => p.Pattern)
            .ToList();

        var currentFiles = new Dictionary<string, FileMetadataSnapshot>(StringComparer.OrdinalIgnoreCase);

        await foreach (var scanResult in fileSystemScanner.ScanDirectoryAsync(
            target.RootPath,
            exclusionPatterns,
            cancellationToken: cancellationToken))
        {
            if (scanResult.Error is not null || scanResult.Metadata is null)
            {
                throw new IOException(scanResult.Error is { } error
                    ? $"Folder comparison could not read '{error.RelativePath}': {error.Message}"
                    : "Folder comparison returned a file without metadata. Refresh and try again.");
            }

            currentFiles[scanResult.Metadata.RelativePath] = scanResult.Metadata;
        }

        return currentFiles;
    }

    private static RestoreFileComparisonItem MapComparisonEntry(
        IntegrityComparisonEntry entry,
        Baseline baseline,
        IReadOnlyDictionary<string, BaselineFile> baselineFileByPath)
    {
        var restorePath = entry.ChangeType == FileChangeType.Renamed && !string.IsNullOrEmpty(entry.PreviousRelativePath)
            ? entry.PreviousRelativePath
            : entry.RelativePath;

        var pathDisplay = entry.ChangeType == FileChangeType.Renamed && !string.IsNullOrEmpty(entry.PreviousRelativePath)
            ? $"{entry.PreviousRelativePath} → {entry.RelativePath}"
            : entry.RelativePath;

        baselineFileByPath.TryGetValue(restorePath, out var baselineFile);
        var hasBackupCopy = BaselineBackupPathResolver.ResolveFromBaseline(baseline, baselineFile, restorePath) is not null;

        var fileSize = entry.CurrentSize ?? entry.BaselineSize ?? baselineFile?.FileSize ?? 0;

        var canRestore = entry.ChangeType != FileChangeType.Added && hasBackupCopy;
        var recommendSelect = hasBackupCopy && entry.ChangeType is FileChangeType.Modified
            or FileChangeType.Deleted
            or FileChangeType.PermissionChanged
            or FileChangeType.Renamed;

        return new RestoreFileComparisonItem
        {
            ChangeType = entry.ChangeType,
            RelativePath = entry.RelativePath,
            PreviousRelativePath = entry.PreviousRelativePath,
            RestoreRelativePath = restorePath,
            PathDisplay = pathDisplay,
            FileSize = fileSize,
            HasBackupCopy = hasBackupCopy,
            CanRestoreFromBaseline = canRestore,
            RecommendSelect = recommendSelect,
            BaselineHash = entry.BaselineHash,
            CurrentHash = entry.CurrentHash,
            BaselineSize = entry.BaselineSize,
            CurrentSize = entry.CurrentSize
        };
    }

    public async Task<IReadOnlyList<RestoreHistoryItem>> GetRestoreHistoryAsync(
        Guid? monitoredTargetId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.RestoreOperations
            .Include(r => r.MonitoredTarget)
            .AsNoTracking()
            .AsQueryable();

        if (monitoredTargetId.HasValue)
        {
            query = query.Where(r => r.MonitoredTargetId == monitoredTargetId.Value);
        }

        return await query
            .OrderByDescending(r => r.StartedUtc)
            .Take(50)
            .Select(r => new RestoreHistoryItem
            {
                Id = r.Id,
                TargetName = r.MonitoredTarget!.Name,
                StartedUtc = r.StartedUtc,
                CompletedUtc = r.CompletedUtc,
                StatusDisplay = r.Status.ToString(),
                FilesRequested = r.FilesRequested,
                FilesRestored = r.FilesRestored,
                RemoveAddedFiles = r.RemoveAddedFiles
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<RestoreHistoryDetail?> GetRestoreHistoryDetailAsync(
        Guid restoreOperationId,
        CancellationToken cancellationToken = default)
    {
        var operation = await dbContext.RestoreOperations
            .AsNoTracking()
            .Include(r => r.MonitoredTarget)
            .Include(r => r.Baseline)
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == restoreOperationId, cancellationToken);

        if (operation is null)
        {
            return null;
        }

        var baseline = operation.Baseline;
        var baselineDisplay = baseline is null
            ? "—"
            : $"{baseline.CreatedUtc.ToLocalTime():g}"
              + (baseline.IsActive ? " (active baseline)" : string.Empty);

        return new RestoreHistoryDetail
        {
            Id = operation.Id,
            TargetName = operation.MonitoredTarget!.Name,
            TargetRootPath = operation.MonitoredTarget.RootPath,
            BaselineDisplay = baselineDisplay,
            StartedUtc = operation.StartedUtc,
            CompletedUtc = operation.CompletedUtc,
            StatusDisplay = operation.Status.ToString(),
            FilesRequested = operation.FilesRequested,
            FilesRestored = operation.FilesRestored,
            RemoveAddedFiles = operation.RemoveAddedFiles,
            RequestedBy = string.IsNullOrWhiteSpace(operation.RequestedBy) ? "—" : operation.RequestedBy,
            Notes = operation.Notes,
            Files = operation.Items
                .OrderBy(i => i.RelativePath, StringComparer.OrdinalIgnoreCase)
                .Select(i => new RestoreHistoryFileDetail
                {
                    RelativePath = i.RelativePath,
                    StatusDisplay = i.Status.ToString(),
                    ErrorMessage = i.ErrorMessage
                })
                .ToList()
        };
    }

    public async Task<RestoreOperation> RestoreFilesAsync(
        RestoreRequest request,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .Include(t => t.ExclusionPatterns)
            .FirstOrDefaultAsync(t => t.Id == request.MonitoredTargetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {request.MonitoredTargetId} was not found.");

        var baseline = await dbContext.Baselines
            .Include(b => b.Files)
            .FirstOrDefaultAsync(
                b => b.Id == request.BaselineId && b.MonitoredTargetId == target.Id,
                cancellationToken)
            ?? throw new KeyNotFoundException("Baseline not found for the selected folder.");

        var filesToRestore = ResolveFilesToRestore(baseline, request);
        if (filesToRestore.Count == 0)
        {
            throw new InvalidOperationException("No restorable files were selected. Baseline file copies are required.");
        }

        var operationJob = await operationService.StartOperationAsync(
            OperationType.Restore,
            target.Id,
            cancellationToken);

        var restoreOperation = new RestoreOperation
        {
            Id = Guid.NewGuid(),
            MonitoredTargetId = target.Id,
            BaselineId = baseline.Id,
            StartedUtc = DateTime.UtcNow,
            Status = OperationStatus.Running,
            FilesRequested = filesToRestore.Count,
            RequestedBy = request.RequestedBy,
            Notes = request.Notes,
            RemoveAddedFiles = request.RemoveAddedFiles
        };

        dbContext.RestoreOperations.Add(restoreOperation);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.RestoreRequested,
            nameof(RestoreOperation),
            restoreOperation.Id,
            $"Restore requested for '{target.Name}': {filesToRestore.Count} file(s).",
            cancellationToken: cancellationToken);

        var backupRoot = Path.Combine(options.Value.RestoreBackupsDirectory, restoreOperation.Id.ToString("N"));
        Directory.CreateDirectory(backupRoot);

        var restoredCount = 0;
        var items = new List<RestoreOperationItem>();

        try
        {
            var currentFiles = request.RemoveAddedFiles ? await ScanCurrentFilesAsync(target, cancellationToken) : null;
            foreach (var baselineFile in filesToRestore)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var item = await RestoreSingleFileAsync(
                    target,
                    baseline,
                    baselineFile,
                    backupRoot,
                    cancellationToken);
                item.RestoreOperationId = restoreOperation.Id;
                items.Add(item);

                if (item.Status == OperationStatus.Completed)
                {
                    restoredCount++;
                }

                await operationService.UpdateProgressAsync(
                    operationJob.Id,
                    filesToRestore.Count,
                    items.Count,
                    baselineFile.RelativePath,
                    cancellationToken);
            }

            if (request.RemoveAddedFiles)
            {
                await RemoveAddedFilesAsync(target, baseline, backupRoot, currentFiles!, cancellationToken);
            }

            restoreOperation.FilesRestored = restoredCount;
            restoreOperation.CompletedUtc = DateTime.UtcNow;
            restoreOperation.Status = restoredCount == filesToRestore.Count
                ? OperationStatus.Completed
                : OperationStatus.Failed;

            dbContext.RestoreOperationItems.AddRange(items);
            await dbContext.SaveChangesAsync(cancellationToken);

            await operationService.CompleteOperationAsync(
                operationJob.Id,
                restoreOperation.Status,
                restoreOperation.Status == OperationStatus.Failed
                    ? "One or more files could not be restored."
                    : null,
                cancellationToken);

            await auditService.RecordAsync(
                restoreOperation.Status == OperationStatus.Completed
                    ? AuditEventType.RestoreCompleted
                    : AuditEventType.RestoreFailed,
                nameof(RestoreOperation),
                restoreOperation.Id,
                $"Restore finished for '{target.Name}': {restoredCount}/{filesToRestore.Count} file(s).",
                cancellationToken: cancellationToken);

            return restoreOperation;
        }
        catch (Exception ex)
        {
            restoreOperation.Status = OperationStatus.Failed;
            restoreOperation.CompletedUtc = DateTime.UtcNow;
            restoreOperation.FilesRestored = restoredCount;
            await dbContext.SaveChangesAsync(cancellationToken);

            await operationService.CompleteOperationAsync(
                operationJob.Id,
                OperationStatus.Failed,
                ex.Message,
                cancellationToken);

            await auditService.RecordAsync(
                AuditEventType.RestoreFailed,
                nameof(RestoreOperation),
                restoreOperation.Id,
                ex.Message,
                cancellationToken: cancellationToken);

            throw;
        }
    }

    private static List<BaselineFile> ResolveFilesToRestore(Baseline baseline, RestoreRequest request)
    {
        IEnumerable<BaselineFile> candidates = baseline.Files;

        if (!request.RestoreAll)
        {
            var pathSet = request.RelativePaths
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            candidates = candidates.Where(f => pathSet.Contains(f.RelativePath));
        }

        return candidates
            .Where(f => BaselineBackupPathResolver.ResolveFromBaseline(baseline, f, f.RelativePath) is not null)
            .ToList();
    }

    private async Task<RestoreOperationItem> RestoreSingleFileAsync(
        MonitoredTarget target,
        Baseline baseline,
        BaselineFile baselineFile,
        string backupRoot,
        CancellationToken cancellationToken)
    {
        var item = new RestoreOperationItem
        {
            Id = Guid.NewGuid(),
            RelativePath = baselineFile.RelativePath,
            Status = OperationStatus.Running
        };

        try
        {
            var sourcePath = BaselineBackupPathResolver.ResolveFromBaseline(baseline, baselineFile, baselineFile.RelativePath);
            if (sourcePath is null)
            {
                item.Status = OperationStatus.Failed;
                item.ErrorMessage = "No baseline file copy is available for this path.";
                return item;
            }

            var destinationPath = pathSafetyService.GetSafeFullPath(target.RootPath, baselineFile.RelativePath);
            var destinationDirectory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(destinationDirectory))
            {
                Directory.CreateDirectory(destinationDirectory);
            }

            if (File.Exists(destinationPath))
            {
                var preRestoreBackupPath = Path.Combine(
                    backupRoot,
                    baselineFile.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                var preRestoreDirectory = Path.GetDirectoryName(preRestoreBackupPath);
                if (!string.IsNullOrEmpty(preRestoreDirectory))
                {
                    Directory.CreateDirectory(preRestoreDirectory);
                }

                File.Copy(destinationPath, preRestoreBackupPath, overwrite: true);
            }

            File.Copy(sourcePath, destinationPath, overwrite: true);

            var hash = await fileHashService.ComputeSha256Async(destinationPath, cancellationToken);
            if (!string.Equals(hash, baselineFile.Sha256Hash, StringComparison.OrdinalIgnoreCase))
            {
                item.Status = OperationStatus.Failed;
                item.ErrorMessage = "Hash verification failed after restore.";
                item.VerifiedHash = hash;
                return item;
            }

            item.Status = OperationStatus.Completed;
            item.VerifiedHash = hash;
            return item;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Restore failed for {Path}", baselineFile.RelativePath);
            item.Status = OperationStatus.Failed;
            item.ErrorMessage = ex.Message;
            return item;
        }
    }

    private async Task RemoveAddedFilesAsync(
        MonitoredTarget target,
        Baseline baseline,
        string backupRoot,
        IReadOnlyDictionary<string, FileMetadataSnapshot> currentFiles,
        CancellationToken cancellationToken)
    {
        var baselinePaths = baseline.Files
            .Select(f => f.RelativePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var metadata in currentFiles.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relativePath = metadata.RelativePath;
            if (baselinePaths.Contains(relativePath))
            {
                continue;
            }

            var fullPath = pathSafetyService.GetSafeFullPath(target.RootPath, relativePath);
            if (!File.Exists(fullPath))
            {
                continue;
            }

            var backupPath = Path.Combine(backupRoot, "removed", relativePath.Replace('/', Path.DirectorySeparatorChar));
            var backupDirectory = Path.GetDirectoryName(backupPath);
            if (!string.IsNullOrEmpty(backupDirectory))
            {
                Directory.CreateDirectory(backupDirectory);
            }

            await BackupAndDeleteFileAsync(target, relativePath, backupRoot, "removed", cancellationToken);
        }
    }

    public async Task<ScanChangeRestorePreview> GetScanChangeRestorePreviewAsync(
        Guid scanId,
        CancellationToken cancellationToken = default)
    {
        var (_, target, _, changes) = await LoadScanChangeContextAsync(scanId, null, cancellationToken);
        return BuildPreview(target.Name, changes);
    }

    public async Task<ScanChangeRestorePreview> GetFileChangeRestorePreviewAsync(
        Guid fileChangeId,
        CancellationToken cancellationToken = default)
    {
        var (_, target, _, changes) = await LoadScanChangeContextAsync(null, fileChangeId, cancellationToken);
        return BuildPreview(target.Name, changes);
    }

    private static ScanChangeRestorePreview BuildPreview(string targetName, List<FileChange> changes)
    {
        return new ScanChangeRestorePreview
        {
            TargetName = targetName,
            PlannedActions = changes.Select(DescribeUndoAction).ToList()
        };
    }

    public Task<RestoreOperation> RestoreScanChangesAsync(Guid scanId, CancellationToken cancellationToken = default)
        => RestoreScanChangesInternalAsync(scanId, fileChangeId: null, cancellationToken);

    public Task<RestoreOperation> RestoreFileChangeAsync(Guid fileChangeId, CancellationToken cancellationToken = default)
        => RestoreScanChangesInternalAsync(scanId: null, fileChangeId, cancellationToken);

    public async Task<RestoreOperation> QuarantineFileAsync(
        Guid scanId,
        string relativePath,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var scan = await dbContext.Scans
            .Include(s => s.MonitoredTarget)
            .FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken)
            ?? throw new KeyNotFoundException($"Scan {scanId} was not found.");
        var target = scan.MonitoredTarget
            ?? throw new InvalidOperationException("Scan is missing monitored target metadata.");
        var fullPath = pathSafetyService.GetSafeFullPath(target.RootPath, relativePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("The file is no longer in the monitored folder; nothing was quarantined.", relativePath);
        }

        var restoreOperation = new RestoreOperation
        {
            Id = Guid.NewGuid(),
            MonitoredTargetId = target.Id,
            BaselineId = scan.BaselineId,
            StartedUtc = DateTime.UtcNow,
            Status = OperationStatus.Running,
            FilesRequested = 1,
            RequestedBy = Environment.UserName,
            Notes = $"Quarantine: {reason}",
            RemoveAddedFiles = false
        };
        dbContext.RestoreOperations.Add(restoreOperation);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.RecordAsync(
            AuditEventType.RestoreRequested,
            nameof(RestoreOperation),
            restoreOperation.Id,
            $"Quarantine requested for '{relativePath}' in '{target.Name}': {reason}",
            cancellationToken: cancellationToken);

        var backupRoot = Path.Combine(options.Value.RestoreBackupsDirectory, restoreOperation.Id.ToString("N"));
        var item = new RestoreOperationItem
        {
            Id = Guid.NewGuid(),
            RestoreOperationId = restoreOperation.Id,
            RelativePath = relativePath,
            Status = OperationStatus.Running
        };
        try
        {
            BackupAndDeleteFile(target, relativePath, backupRoot, "quarantined");
            item.Status = OperationStatus.Completed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            item.Status = OperationStatus.Failed;
            item.ErrorMessage = ex.Message;
        }

        restoreOperation.Status = item.Status;
        restoreOperation.FilesRestored = item.Status == OperationStatus.Completed ? 1 : 0;
        restoreOperation.CompletedUtc = DateTime.UtcNow;
        dbContext.RestoreOperationItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.RecordAsync(
            item.Status == OperationStatus.Completed ? AuditEventType.RestoreCompleted : AuditEventType.RestoreFailed,
            nameof(RestoreOperation),
            restoreOperation.Id,
            item.Status == OperationStatus.Completed
                ? $"Quarantined '{relativePath}' from '{target.Name}' to {Path.Combine(backupRoot, "quarantined")}."
                : $"Quarantine of '{relativePath}' failed: {item.ErrorMessage}",
            cancellationToken: cancellationToken);
        logger.LogInformation("Quarantine of {Path} in {Target}: {Status}", relativePath, target.Name, item.Status);
        return restoreOperation;
    }

    private async Task<RestoreOperation> RestoreScanChangesInternalAsync(
        Guid? scanId,
        Guid? fileChangeId,
        CancellationToken cancellationToken)
    {
        if (scanId is null && fileChangeId is null)
        {
            throw new ArgumentException("Either scanId or fileChangeId must be provided.");
        }

        var (scan, target, baseline, changes) = await LoadScanChangeContextAsync(scanId, fileChangeId, cancellationToken);
        if (changes.Count == 0)
        {
            throw new InvalidOperationException("There are no file changes to undo for this scan.");
        }

        var operationJob = await operationService.StartOperationAsync(
            OperationType.Restore,
            target.Id,
            cancellationToken);

        var restoreOperation = new RestoreOperation
        {
            Id = Guid.NewGuid(),
            MonitoredTargetId = target.Id,
            BaselineId = baseline.Id,
            StartedUtc = DateTime.UtcNow,
            Status = OperationStatus.Running,
            FilesRequested = changes.Count,
            RequestedBy = Environment.UserName,
            Notes = fileChangeId.HasValue ? "Undo single scan change." : "Undo all scan changes.",
            RemoveAddedFiles = false
        };

        dbContext.RestoreOperations.Add(restoreOperation);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.RestoreRequested,
            nameof(RestoreOperation),
            restoreOperation.Id,
            $"Scan undo requested for '{target.Name}': {changes.Count} change(s).",
            cancellationToken: cancellationToken);

        var backupRoot = Path.Combine(options.Value.RestoreBackupsDirectory, restoreOperation.Id.ToString("N"));
        Directory.CreateDirectory(backupRoot);

        var items = new List<RestoreOperationItem>();
        var successCount = 0;

        try
        {
            foreach (var change in changes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var changeItems = await ApplyScanChangeUndoAsync(
                    target,
                    baseline,
                    change,
                    backupRoot,
                    restoreOperation.Id,
                    cancellationToken);
                items.AddRange(changeItems);
                successCount += changeItems.Count(i => i.Status == OperationStatus.Completed);
            }

            restoreOperation.FilesRestored = successCount;
            restoreOperation.CompletedUtc = DateTime.UtcNow;
            restoreOperation.Status = successCount == items.Count && items.Count > 0
                ? OperationStatus.Completed
                : OperationStatus.Failed;

            dbContext.RestoreOperationItems.AddRange(items);
            await dbContext.SaveChangesAsync(cancellationToken);

            await operationService.CompleteOperationAsync(
                operationJob.Id,
                restoreOperation.Status,
                restoreOperation.Status == OperationStatus.Failed ? "One or more undo actions failed." : null,
                cancellationToken);

            await auditService.RecordAsync(
                restoreOperation.Status == OperationStatus.Completed
                    ? AuditEventType.RestoreCompleted
                    : AuditEventType.RestoreFailed,
                nameof(RestoreOperation),
                restoreOperation.Id,
                $"Scan undo finished for '{target.Name}': {successCount}/{items.Count} action(s).",
                cancellationToken: cancellationToken);

            return restoreOperation;
        }
        catch (Exception ex)
        {
            restoreOperation.Status = OperationStatus.Failed;
            restoreOperation.CompletedUtc = DateTime.UtcNow;
            restoreOperation.FilesRestored = successCount;
            await dbContext.SaveChangesAsync(cancellationToken);
            await operationService.CompleteOperationAsync(operationJob.Id, OperationStatus.Failed, ex.Message, cancellationToken);
            throw;
        }
    }

    private async Task<(Scan Scan, MonitoredTarget Target, Baseline Baseline, List<FileChange> Changes)> LoadScanChangeContextAsync(
        Guid? scanId,
        Guid? fileChangeId,
        CancellationToken cancellationToken)
    {
        FileChange? anchorChange = null;
        if (fileChangeId.HasValue)
        {
            anchorChange = await dbContext.FileChanges
                .Include(c => c.Scan!)
                    .ThenInclude(s => s!.MonitoredTarget)
                .FirstOrDefaultAsync(c => c.Id == fileChangeId.Value, cancellationToken)
                ?? throw new KeyNotFoundException($"File change {fileChangeId} was not found.");

            scanId = anchorChange.ScanId;
        }

        var scan = await dbContext.Scans
            .Include(s => s.MonitoredTarget)
            .Include(s => s.FileChanges)
            .FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken)
            ?? throw new KeyNotFoundException($"Scan {scanId} was not found.");

        var target = scan.MonitoredTarget
            ?? throw new InvalidOperationException("Scan is missing monitored target metadata.");

        if (scan.BaselineId is null)
            throw new InvalidOperationException("This security-only scan has no baseline. Create a trusted baseline and run an integrity scan before restoring file changes.");
        if (scan.Status != ScanStatus.Completed || scan.ErrorCount != 0)
            throw new InvalidOperationException("A complete, error-free integrity scan is required before reverting file changes. Resolve file read errors and run a fresh scan.");
        var baseline = await dbContext.Baselines
            .Include(b => b.Files)
            .FirstOrDefaultAsync(b => b.Id == scan.BaselineId && b.MonitoredTargetId == target.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Baseline for this scan was not found.");

        List<FileChange> changes;
        if (anchorChange is not null)
        {
            changes = [anchorChange];
        }
        else
        {
            changes = scan.FileChanges
                .Where(c => c.ChangeType != FileChangeType.Unchanged)
                .OrderBy(c => c.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        return (scan, target, baseline, changes);
    }

    private async Task<List<RestoreOperationItem>> ApplyScanChangeUndoAsync(
        MonitoredTarget target,
        Baseline baseline,
        FileChange change,
        string backupRoot,
        Guid restoreOperationId,
        CancellationToken cancellationToken)
    {
        var items = new List<RestoreOperationItem>();

        switch (change.ChangeType)
        {
            case FileChangeType.Modified:
            case FileChangeType.PermissionChanged:
            case FileChangeType.Deleted:
                items.Add(await RestoreChangeFromBaselineAsync(
                    target, baseline, change.RelativePath, backupRoot, restoreOperationId, cancellationToken));
                break;

            case FileChangeType.Renamed:
                var previousPath = change.PreviousRelativePath ?? change.RelativePath;
                items.Add(await RestoreChangeFromBaselineAsync(
                    target, baseline, previousPath, backupRoot, restoreOperationId, cancellationToken));

                if (!string.Equals(previousPath, change.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    items.Add(await RemoveAddedPathAsync(
                        target, change.RelativePath, backupRoot, restoreOperationId, cancellationToken));
                }

                break;

            case FileChangeType.Added:
                items.Add(await RemoveAddedPathAsync(
                    target, change.RelativePath, backupRoot, restoreOperationId, cancellationToken));
                break;
        }

        return items;
    }

    private async Task<RestoreOperationItem> RestoreChangeFromBaselineAsync(
        MonitoredTarget target,
        Baseline baseline,
        string baselineRelativePath,
        string backupRoot,
        Guid restoreOperationId,
        CancellationToken cancellationToken)
    {
        var baselineFile = baseline.Files.FirstOrDefault(
            f => string.Equals(f.RelativePath, baselineRelativePath, StringComparison.OrdinalIgnoreCase));

        if (baselineFile is null)
        {
            return new RestoreOperationItem
            {
                Id = Guid.NewGuid(),
                RestoreOperationId = restoreOperationId,
                RelativePath = baselineRelativePath,
                Status = OperationStatus.Failed,
                ErrorMessage = "File is not present in the baseline catalog."
            };
        }

        var item = await RestoreSingleFileAsync(target, baseline, baselineFile, backupRoot, cancellationToken);
        item.RestoreOperationId = restoreOperationId;
        return item;
    }

    private Task<RestoreOperationItem> RemoveAddedPathAsync(
        MonitoredTarget target,
        string relativePath,
        string backupRoot,
        Guid restoreOperationId,
        CancellationToken cancellationToken)
    {
        var item = new RestoreOperationItem
        {
            Id = Guid.NewGuid(),
            RestoreOperationId = restoreOperationId,
            RelativePath = relativePath,
            Status = OperationStatus.Running
        };

        try
        {
            var fullPath = pathSafetyService.GetSafeFullPath(target.RootPath, relativePath);
            if (!File.Exists(fullPath))
            {
                item.Status = OperationStatus.Completed;
                item.ErrorMessage = "File already absent on disk.";
                return Task.FromResult(item);
            }

            BackupAndDeleteFile(target, relativePath, backupRoot, "removed");
            item.Status = OperationStatus.Completed;
            return Task.FromResult(item);
        }
        catch (Exception ex)
        {
            item.Status = OperationStatus.Failed;
            item.ErrorMessage = ex.Message;
            return Task.FromResult(item);
        }
    }

    private void BackupAndDeleteFile(
        MonitoredTarget target,
        string relativePath,
        string backupRoot,
        string backupSubfolder)
    {
        var fullPath = pathSafetyService.GetSafeFullPath(target.RootPath, relativePath);
        if (!File.Exists(fullPath))
        {
            return;
        }

        var backupPath = Path.Combine(backupRoot, backupSubfolder, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var backupDirectory = Path.GetDirectoryName(backupPath);
        if (!string.IsNullOrEmpty(backupDirectory))
        {
            Directory.CreateDirectory(backupDirectory);
        }

        File.Copy(fullPath, backupPath, overwrite: true);
        File.Delete(fullPath);
    }

    private Task BackupAndDeleteFileAsync(
        MonitoredTarget target,
        string relativePath,
        string backupRoot,
        string backupSubfolder,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        BackupAndDeleteFile(target, relativePath, backupRoot, backupSubfolder);
        return Task.CompletedTask;
    }

    private static string DescribeUndoAction(FileChange change) => change.ChangeType switch
    {
        FileChangeType.Modified => $"Restore modified file: {change.RelativePath}",
        FileChangeType.Deleted => $"Restore deleted file: {change.RelativePath}",
        FileChangeType.PermissionChanged => $"Restore file (permissions/content): {change.RelativePath}",
        FileChangeType.Renamed => $"Undo rename: restore {change.PreviousRelativePath} and remove {change.RelativePath}",
        FileChangeType.Added => $"Remove added file: {change.RelativePath}",
        _ => $"{change.ChangeType}: {change.RelativePath}"
    };
}
