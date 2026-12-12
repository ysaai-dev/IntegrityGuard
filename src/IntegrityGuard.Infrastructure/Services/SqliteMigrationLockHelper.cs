using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

internal static class SqliteMigrationLockHelper
{
    internal const string LockTableName = "__EFMigrationsLock";

    /// <summary>
    /// EF Core 9+ leaves a row in <see cref="LockTableName"/> if the process dies during migration.
    /// Subsequent startups then wait forever on <c>INSERT OR IGNORE</c> before the UI can show.
    /// </summary>
    internal static async Task ClearAbandonedLockIfPresentAsync(
        DbContext dbContext,
        TimeSpan maxLockAge,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        if (!wasOpen)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            if (!await LockTableExistsAsync(connection, cancellationToken))
            {
                return;
            }

            var timestampText = await ReadLockTimestampAsync(connection, cancellationToken);
            if (timestampText is null)
            {
                return;
            }

            if (!DateTimeOffset.TryParse(timestampText, out var lockTimestamp))
            {
                logger.LogWarning("Clearing unreadable SQLite migration lock (timestamp: {Timestamp}).", timestampText);
                await DeleteLockRowAsync(connection, cancellationToken);
                return;
            }

            var age = DateTimeOffset.UtcNow - lockTimestamp.ToUniversalTime();
            if (age <= maxLockAge)
            {
                return;
            }

            logger.LogWarning(
                "Clearing abandoned SQLite migration lock (held for {AgeSeconds:F0}s, max {MaxSeconds:F0}s).",
                age.TotalSeconds,
                maxLockAge.TotalSeconds);
            await DeleteLockRowAsync(connection, cancellationToken);
        }
        finally
        {
            if (!wasOpen)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static async Task<bool> LockTableExistsAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*) FROM "sqlite_master"
            WHERE "type" = 'table' AND "name" = $name;
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$name";
        parameter.Value = LockTableName;
        command.Parameters.Add(parameter);

        var count = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(count) > 0;
    }

    private static async Task<string?> ReadLockTimestampAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT "Timestamp" FROM "{LockTableName}" WHERE "Id" = 1 LIMIT 1;
            """;

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null or DBNull ? null : result.ToString();
    }

    internal static async Task ForceClearLockIfPresentAsync(
        DbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        if (!wasOpen)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            if (!await LockTableExistsAsync(connection, cancellationToken))
            {
                return;
            }

            var timestampText = await ReadLockTimestampAsync(connection, cancellationToken);
            if (timestampText is null)
            {
                return;
            }

            logger.LogWarning("Clearing SQLite migration lock before applying migrations.");
            await DeleteLockRowAsync(connection, cancellationToken);
        }
        finally
        {
            if (!wasOpen)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static async Task DeleteLockRowAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"""DELETE FROM "{LockTableName}";""";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
