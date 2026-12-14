using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class MonitoredTargetService(
    IntegrityGuardDbContext dbContext,
    IPathSafetyService pathSafetyService,
    IExclusionService exclusionService,
    IAuditService auditService,
    IOptions<IntegrityGuardOptions> options,
    ILicenseWorkGate? licenseWork = null) : IMonitoredTargetService
{
    public async Task<IReadOnlyList<MonitoredTarget>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.MonitoredTargets
            .Include(t => t.ExclusionPatterns)
            .OrderBy(t => t.Name)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<MonitoredTarget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.MonitoredTargets
            .Include(t => t.ExclusionPatterns)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<MonitoredTarget> AddAsync(AddMonitoredTargetRequest request, CancellationToken cancellationToken = default)
    {
        licenseWork?.ThrowIfNewWorkBlocked();
        var rootPath = Path.GetFullPath(request.RootPath);

        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException($"The folder does not exist: {rootPath}");
        }

        if (pathSafetyService.IsApplicationDataPath(rootPath, options.Value.DataDirectory))
        {
            throw new InvalidOperationException("Cannot monitor the IntegrityGuard application data directory.");
        }

        if (request.FtpProfileId is Guid ftpProfileId &&
            !await dbContext.FtpConnectionProfiles.AnyAsync(profile => profile.Id == ftpProfileId, cancellationToken))
            throw new KeyNotFoundException("The FTP profile no longer exists. Select an existing profile and try again.");

        var target = new MonitoredTarget
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            RootPath = rootPath,
            IsEnabled = true,
            IncludeInScheduledScans = true,
            StoreBaselineCopies = request.StoreBaselineCopies,
            FtpProfileId = request.FtpProfileId,
            FtpRemoteRootPath = request.FtpProfileId.HasValue
                ? FtpPathHelper.NormalizeRemotePath(request.FtpRemoteRootPath ?? "/")
                : null,
            CreatedUtc = DateTime.UtcNow
        };

        if (request.UseDefaultExclusions)
        {
            foreach (var pattern in exclusionService.GetDefaultExclusions())
            {
                target.ExclusionPatterns.Add(new ExclusionPattern
                {
                    Id = Guid.NewGuid(),
                    MonitoredTargetId = target.Id,
                    Type = pattern.StartsWith('*') ? ExclusionType.FilePattern : ExclusionType.Directory,
                    Pattern = pattern,
                    IsEnabled = true,
                    IsDefault = true
                });
            }
        }

        foreach (var pattern in request.AdditionalExclusions)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                continue;
            }

            target.ExclusionPatterns.Add(new ExclusionPattern
            {
                Id = Guid.NewGuid(),
                MonitoredTargetId = target.Id,
                Type = pattern.Contains('*') ? ExclusionType.FilePattern : ExclusionType.Directory,
                Pattern = pattern.Trim(),
                IsEnabled = true,
                IsDefault = false
            });
        }

        dbContext.MonitoredTargets.Add(target);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.TargetAdded,
            nameof(MonitoredTarget),
            target.Id,
            $"Added monitored target '{target.Name}' at {target.RootPath}",
            cancellationToken: cancellationToken);

        return target;
    }

    public async Task RenameAsync(Guid id, string name, CancellationToken cancellationToken = default)
    {
        name = name.Trim();
        if (name.Length is 0 or > 256)
            throw new ArgumentException("Enter a display name using 1 to 256 characters.", nameof(name));

        var target = await dbContext.MonitoredTargets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("This monitored folder no longer exists.");
        if (target.Name == name) return;

        var previousName = target.Name;
        target.Name = name;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.RecordAsync(AuditEventType.SettingsChanged, nameof(MonitoredTarget), id,
            $"Renamed monitored folder '{previousName}' to '{name}'.", cancellationToken: cancellationToken);
    }

    public async Task SetExclusionsAsync(Guid id, IReadOnlyList<string> patterns, CancellationToken cancellationToken = default)
    {
        var requested = patterns.Select(p => p.Trim().Replace('\\', '/'))
            .Where(p => p.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (requested.Any(p => p.Length > 512))
            throw new ArgumentException("Each exclusion must be 512 characters or fewer.");

        var target = await GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("This monitored folder no longer exists.");
        var current = target.ExclusionPatterns.Where(p => p.IsEnabled)
            .Select(p => p.Pattern.Replace('\\', '/'));
        if (requested.SetEquals(current)) return;

        foreach (var entry in target.ExclusionPatterns.OrderByDescending(p => p.IsDefault))
            entry.IsEnabled = requested.Remove(entry.Pattern.Replace('\\', '/'));

        foreach (var pattern in requested)
        {
            dbContext.ExclusionPatterns.Add(new ExclusionPattern
            {
                Id = Guid.NewGuid(),
                MonitoredTargetId = id,
                Pattern = pattern,
                Type = pattern.Contains('*') ? ExclusionType.FilePattern : ExclusionType.Directory
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.RecordAsync(AuditEventType.SettingsChanged, nameof(MonitoredTarget), id,
            $"Updated exclusions for '{target.Name}'. Baseline unchanged.", cancellationToken: cancellationToken);
    }

    public async Task SetEnabledAsync(Guid id, bool isEnabled, CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets.FindAsync([id], cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {id} was not found.");

        if (target.IsEnabled == isEnabled)
        {
            return;
        }

        target.IsEnabled = isEnabled;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.SettingsChanged,
            nameof(MonitoredTarget),
            id,
            isEnabled
                ? $"Enabled monitored target '{target.Name}'."
                : $"Disabled monitored target '{target.Name}'.",
            cancellationToken: cancellationToken);
    }

    public async Task SetIncludeInScheduledScansAsync(
        Guid id,
        bool includeInScheduledScans,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets.FindAsync([id], cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {id} was not found.");

        if (target.IncludeInScheduledScans == includeInScheduledScans)
        {
            return;
        }

        target.IncludeInScheduledScans = includeInScheduledScans;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.SettingsChanged,
            nameof(MonitoredTarget),
            id,
            includeInScheduledScans
                ? $"Included monitored target '{target.Name}' in Agent scheduled scans."
                : $"Excluded monitored target '{target.Name}' from Agent scheduled scans.",
            cancellationToken: cancellationToken);
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets.FindAsync([id], cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {id} was not found.");

        var targetName = target.Name;

        var baselineStoragePaths = await dbContext.Baselines
            .AsNoTracking()
            .Where(b => b.MonitoredTargetId == id)
            .Select(b => b.StoragePath)
            .ToListAsync(cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var scans = await dbContext.Scans
            .Where(s => s.MonitoredTargetId == id)
            .ToListAsync(cancellationToken);
        dbContext.Scans.RemoveRange(scans);

        var restoreOperations = await dbContext.RestoreOperations
            .Where(r => r.MonitoredTargetId == id)
            .ToListAsync(cancellationToken);
        dbContext.RestoreOperations.RemoveRange(restoreOperations);

        var baselines = await dbContext.Baselines
            .Where(b => b.MonitoredTargetId == id)
            .ToListAsync(cancellationToken);
        dbContext.Baselines.RemoveRange(baselines);

        var operationJobs = await dbContext.OperationJobs
            .Where(j => j.MonitoredTargetId == id)
            .ToListAsync(cancellationToken);
        foreach (var job in operationJobs)
        {
            job.MonitoredTargetId = null;
        }

        dbContext.MonitoredTargets.Remove(target);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        foreach (var storagePath in baselineStoragePaths)
        {
            if (!string.IsNullOrWhiteSpace(storagePath) && Directory.Exists(storagePath))
            {
                Directory.Delete(storagePath, recursive: true);
            }
        }

        await auditService.RecordAsync(
            AuditEventType.TargetRemoved,
            nameof(MonitoredTarget),
            id,
            $"Removed monitored target '{targetName}' and related baselines/scans.",
            cancellationToken: cancellationToken);
    }
}
