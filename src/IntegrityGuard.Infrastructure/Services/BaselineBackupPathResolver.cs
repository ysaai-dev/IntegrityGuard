using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

internal sealed record BaselineBackupResolution(BaselineFile? BaselineFile, string? BackupPath);

internal static class BaselineBackupPathResolver
{
    public static async Task<BaselineBackupResolution> ResolveAsync(
        IntegrityGuardDbContext dbContext,
        Guid baselineId,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var baselineFiles = await dbContext.BaselineFiles
            .AsNoTracking()
            .Where(f => f.BaselineId == baselineId)
            .ToListAsync(cancellationToken);

        var baselineFile = baselineFiles.FirstOrDefault(
            f => string.Equals(f.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));

        if (baselineFile?.BackupStoragePath is { Length: > 0 } storedPath && File.Exists(storedPath))
        {
            return new BaselineBackupResolution(baselineFile, storedPath);
        }

        var baseline = await dbContext.Baselines
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == baselineId, cancellationToken);

        if (baseline?.StoragePath is { Length: > 0 })
        {
            var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
            var candidate = Path.Combine(baseline.StoragePath, "files", normalized);
            if (File.Exists(candidate))
            {
                return new BaselineBackupResolution(baselineFile, candidate);
            }
        }

        return new BaselineBackupResolution(baselineFile, null);
    }

    public static string? ResolveFromBaseline(Baseline baseline, BaselineFile? baselineFile, string relativePath)
    {
        if (baselineFile?.BackupStoragePath is { Length: > 0 } storedPath && File.Exists(storedPath))
        {
            return storedPath;
        }

        if (string.IsNullOrEmpty(baseline.StoragePath))
        {
            return null;
        }

        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var candidate = Path.Combine(baseline.StoragePath, "files", normalized);
        return File.Exists(candidate) ? candidate : null;
    }
}
