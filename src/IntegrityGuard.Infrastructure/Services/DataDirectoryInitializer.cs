using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class DataDirectoryInitializer(
    IOptions<IntegrityGuardOptions> options,
    ILogger<DataDirectoryInitializer> logger)
{
    public void EnsureDirectoriesExist()
    {
        var opts = options.Value;
        var directories = new[]
        {
            opts.DataDirectory,
            opts.DatabaseDirectory,
            opts.BaselinesDirectory,
            opts.RestoreBackupsDirectory,
            opts.ReportsDirectory,
            opts.LogsDirectory,
            opts.TempDirectory
        };

        foreach (var directory in directories)
        {
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                logger.LogInformation("Created directory {Directory}", directory);
            }
        }
    }
}
