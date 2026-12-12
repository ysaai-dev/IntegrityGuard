using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class DatabaseMigrationService(
    IntegrityGuardDbContext dbContext,
    ILogger<DatabaseMigrationService> logger)
{
    private const string MigrationMutexName = @"Global\IntegrityGuard.DatabaseMigration";
    private static readonly TimeSpan AbandonedLockMaxAge = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan MigrationMutexWait = TimeSpan.FromMinutes(2);

    public Task MigrateAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => MigrateUnderProcessMutex(cancellationToken), cancellationToken);

    private void MigrateUnderProcessMutex(CancellationToken cancellationToken)
    {
        using var migrationMutex = new Mutex(false, MigrationMutexName);
        var ownsMigrationMutex = migrationMutex.WaitOne(MigrationMutexWait);
        if (!ownsMigrationMutex)
        {
            throw new InvalidOperationException(
                "Another IntegrityGuard process is applying database migrations. Close other instances and try again.");
        }

        try
        {
            SqliteMigrationLockHelper.ClearAbandonedLockIfPresentAsync(
                    dbContext,
                    AbandonedLockMaxAge,
                    logger,
                    cancellationToken)
                .GetAwaiter()
                .GetResult();

            SqliteMigrationLockHelper.ForceClearLockIfPresentAsync(
                    dbContext,
                    logger,
                    cancellationToken)
                .GetAwaiter()
                .GetResult();

            dbContext.Database.Migrate();
            logger.LogInformation("Database migration completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database migration failed.");
            throw;
        }
        finally
        {
            if (ownsMigrationMutex)
            {
                migrationMutex.ReleaseMutex();
            }
        }
    }
}
