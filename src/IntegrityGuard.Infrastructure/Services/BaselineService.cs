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

public sealed class BaselineService(
    IntegrityGuardDbContext dbContext,
    IFileSystemScanner fileSystemScanner,
    IPathSafetyService pathSafetyService,
    IBaselineManifestBuilder manifestBuilder,
    IOperationService operationService,
    IAuditService auditService,
    IOptions<IntegrityGuardOptions> options,
    ILogger<BaselineService> logger,
    ILicenseWorkGate? licenseWork = null) : IBaselineService
{
    public async Task<Baseline> CreateBaselineAsync(
        Guid monitoredTargetId,
        string description,
        IProgress<FileScanProgress>? progress = null,
        CancellationToken cancellationToken = default,
        bool? storeFileCopies = null,
        Guid? reviewedScanId = null)
    {
        licenseWork?.ThrowIfNewWorkBlocked();
        var target = await dbContext.MonitoredTargets
            .Include(t => t.ExclusionPatterns)
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {monitoredTargetId} was not found.");

        var keepCopies = storeFileCopies ?? target.StoreBaselineCopies;
        var operation = await operationService.StartOperationAsync(
            OperationType.CreateBaseline,
            monitoredTargetId,
            cancellationToken);

        var baselineId = Guid.NewGuid();
        var baselineStoragePath = Path.Combine(options.Value.BaselinesDirectory, baselineId.ToString("N"));
        var filesStoragePath = Path.Combine(baselineStoragePath, "files");
        var manifestPath = Path.Combine(baselineStoragePath, "manifest.json");

        Directory.CreateDirectory(filesStoragePath);

        var baseline = new Baseline
        {
            Id = baselineId,
            MonitoredTargetId = target.Id,
            CreatedUtc = DateTime.UtcNow,
            Description = description.Trim(),
            IsActive = false,
            StoragePath = baselineStoragePath,
            ManifestPath = manifestPath
        };

        var exclusionPatterns = target.ExclusionPatterns
            .Where(p => p.IsEnabled)
            .Select(p => p.Pattern)
            .ToList();

        var baselineFiles = new List<BaselineFile>();
        var errorCount = 0;

        try
        {
            await foreach (var scanResult in fileSystemScanner.ScanDirectoryAsync(
                target.RootPath,
                exclusionPatterns,
                progress,
                cancellationToken))
            {
                if (scanResult.Error is not null)
                {
                    errorCount++;
                    logger.LogWarning(
                        "Baseline scan error for {Path}: {Code} - {Message}",
                        scanResult.Error.RelativePath,
                        scanResult.Error.ErrorCode,
                        scanResult.Error.Message);
                    throw new IOException($"Baseline was not created because '{scanResult.Error.RelativePath}' could not be read: {scanResult.Error.Message}. The existing baseline was not replaced. Resolve the read error and try again.");
                }

                var metadata = scanResult.Metadata
                    ?? throw new IOException("Baseline was not created because file metadata was incomplete. The existing baseline was not replaced.");
                string? backupPath = null;

                if (keepCopies)
                {
                    var sourcePath = pathSafetyService.GetSafeFullPath(target.RootPath, metadata.RelativePath);
                    backupPath = Path.Combine(filesStoragePath, metadata.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                    var backupDirectory = Path.GetDirectoryName(backupPath);
                    if (!string.IsNullOrEmpty(backupDirectory))
                    {
                        Directory.CreateDirectory(backupDirectory);
                    }

                    File.Copy(sourcePath, backupPath, overwrite: true);
                }

                baselineFiles.Add(new BaselineFile
                {
                    Id = Guid.NewGuid(),
                    BaselineId = baselineId,
                    RelativePath = metadata.RelativePath,
                    FileName = metadata.FileName,
                    Extension = metadata.Extension,
                    Sha256Hash = metadata.Sha256Hash,
                    FileSize = metadata.FileSize,
                    CreatedUtc = metadata.CreatedUtc,
                    ModifiedUtc = metadata.ModifiedUtc,
                    Attributes = metadata.Attributes,
                    Owner = metadata.Owner,
                    AccessControlFingerprint = metadata.AccessControlFingerprint,
                    BackupStoragePath = backupPath
                });

                await operationService.UpdateProgressAsync(
                    operation.Id,
                    baselineFiles.Count + errorCount,
                    baselineFiles.Count + errorCount,
                    metadata.RelativePath,
                    cancellationToken);
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            if (reviewedScanId is Guid reviewId)
            {
                var reviewed = await dbContext.Scans.AsNoTracking().FirstOrDefaultAsync(s => s.Id == reviewId && s.MonitoredTargetId == target.Id, cancellationToken)
                    ?? throw new InvalidOperationException("Reviewed scan was not found for this folder.");
                if (reviewed.TriggerSource == ScanTriggerSource.ManualSecurity || reviewed.Status != ScanStatus.Completed || reviewed.ErrorCount != 0 || errorCount != 0)
                    throw new InvalidOperationException("A complete, error-free integrity scan is required before accepting reviewed files.");
                if (!await dbContext.Baselines.AnyAsync(b => b.Id == reviewed.BaselineId && b.IsActive, cancellationToken))
                    throw new InvalidOperationException("The active baseline changed. Run and review a new integrity scan.");
                if (await dbContext.FileChanges.AnyAsync(c => c.ScanId == reviewId && !c.IsReviewed, cancellationToken))
                    throw new InvalidOperationException("Some changes still need review. Mark every expected change before creating this baseline.");
                var saved = await dbContext.ApplicationSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == ScanSnapshotFingerprint.Key(reviewId), cancellationToken);
                if (saved is null || saved.Value != ScanSnapshotFingerprint.Compute(baselineFiles))
                    throw new InvalidOperationException("Files or permissions changed since that scan, or this older scan has no review snapshot. Run a new integrity scan and review its changes. The active baseline was not replaced.");
                // Ensure restore copies contain exactly the bytes that were reviewed.
                foreach (var file in baselineFiles.Where(f => f.BackupStoragePath is not null))
                {
                    await using var copy = File.OpenRead(file.BackupStoragePath!);
                    var hash = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(copy, cancellationToken));
                    if (!hash.Equals(file.Sha256Hash, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("A file changed while its restore copy was captured. Scan and review again.");
                }
            }

            baseline.FileCount = baselineFiles.Count;
            baseline.TotalBytes = baselineFiles.Sum(f => f.FileSize);

            var manifest = manifestBuilder.CreateManifest(baseline, baselineFiles);
            var manifestJson = manifestBuilder.SerializeManifest(manifest);
            await manifestBuilder.WriteManifestAsync(manifestPath, manifest, cancellationToken);
            baseline.ManifestHash = manifestBuilder.ComputeManifestHash(manifestJson);

            await DeactivateBaselinesForTargetAsync(target.Id, cancellationToken);

            baseline.IsActive = true;
            dbContext.Baselines.Add(baseline);
            dbContext.BaselineFiles.AddRange(baselineFiles);

            target.LastBaselineUtc = baseline.CreatedUtc;
            target.StoreBaselineCopies = keepCopies;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await operationService.CompleteOperationAsync(
                operation.Id,
                OperationStatus.Completed,
                cancellationToken: cancellationToken);

            await auditService.RecordAsync(
                AuditEventType.BaselineCreated,
                nameof(Baseline),
                baseline.Id,
                $"Created baseline for '{target.Name}' with {baseline.FileCount} files and {errorCount} errors.",
                cancellationToken: cancellationToken);

            await auditService.RecordAsync(
                AuditEventType.BaselineActivated,
                nameof(Baseline),
                baseline.Id,
                $"Activated baseline for '{target.Name}'.",
                cancellationToken: cancellationToken);

            return baseline;
        }
        catch (OperationCanceledException)
        {
            await operationService.CompleteOperationAsync(operation.Id, OperationStatus.Cancelled, cancellationToken: CancellationToken.None);
            CleanupStorageDirectory(baselineStoragePath);
            throw;
        }
        catch (Exception ex)
        {
            await operationService.CompleteOperationAsync(operation.Id, OperationStatus.Failed, ex.Message, CancellationToken.None);
            CleanupStorageDirectory(baselineStoragePath);
            throw;
        }
    }

    public async Task<IReadOnlyList<Baseline>> GetBaselinesAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Baselines
            .Where(b => b.MonitoredTargetId == monitoredTargetId)
            .OrderByDescending(b => b.CreatedUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BaselineListItem>> GetAllBaselinesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Baselines
            .Include(b => b.MonitoredTarget)
            .OrderByDescending(b => b.CreatedUtc)
            .Select(b => new BaselineListItem
            {
                Id = b.Id,
                MonitoredTargetId = b.MonitoredTargetId,
                TargetName = b.MonitoredTarget!.Name,
                CreatedUtc = b.CreatedUtc,
                Description = b.Description,
                FileCount = b.FileCount,
                TotalBytes = b.TotalBytes,
                ManifestHash = b.ManifestHash,
                IsActive = b.IsActive,
                HasFileCopies = b.Files.Any(f => f.BackupStoragePath != null)
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task SetActiveBaselineAsync(Guid baselineId, CancellationToken cancellationToken = default)
    {
        var baseline = await dbContext.Baselines.FindAsync([baselineId], cancellationToken)
            ?? throw new KeyNotFoundException($"Baseline {baselineId} was not found.");

        await DeactivateBaselinesForTargetAsync(baseline.MonitoredTargetId, cancellationToken);
        baseline.IsActive = true;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.BaselineActivated,
            nameof(Baseline),
            baseline.Id,
            $"Activated baseline {baseline.Id}.",
            cancellationToken: cancellationToken);
    }

    public async Task<Baseline?> GetActiveBaselineAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Baselines
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.MonitoredTargetId == monitoredTargetId && b.IsActive, cancellationToken);
    }

    public async Task DeleteBaselineAsync(Guid baselineId, CancellationToken cancellationToken = default)
    {
        var baseline = await dbContext.Baselines
            .Include(b => b.Scans)
            .Include(b => b.RestoreOperations)
            .FirstOrDefaultAsync(b => b.Id == baselineId, cancellationToken)
            ?? throw new KeyNotFoundException($"Baseline {baselineId} was not found.");

        if (baseline.IsActive)
        {
            throw new InvalidOperationException("Cannot delete the active baseline. Activate another baseline first.");
        }

        if (baseline.RestoreOperations.Count > 0)
        {
            throw new InvalidOperationException("Cannot delete a baseline referenced by restore operations.");
        }

        if (baseline.Scans.Count > 0)
        {
            throw new InvalidOperationException("Cannot delete a baseline referenced by scans.");
        }

        dbContext.Baselines.Remove(baseline);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(baseline.StoragePath) && Directory.Exists(baseline.StoragePath))
        {
            Directory.Delete(baseline.StoragePath, recursive: true);
        }

        await auditService.RecordAsync(
            AuditEventType.BaselineDeleted,
            nameof(Baseline),
            baselineId,
            $"Deleted baseline {baselineId}.",
            cancellationToken: cancellationToken);
    }

    private async Task DeactivateBaselinesForTargetAsync(Guid monitoredTargetId, CancellationToken cancellationToken)
    {
        var activeBaselines = await dbContext.Baselines
            .Where(b => b.MonitoredTargetId == monitoredTargetId && b.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var active in activeBaselines)
        {
            active.IsActive = false;
        }
    }

    private static void CleanupStorageDirectory(string storagePath)
    {
        if (Directory.Exists(storagePath))
        {
            Directory.Delete(storagePath, recursive: true);
        }
    }
}
