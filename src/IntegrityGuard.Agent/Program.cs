using IntegrityGuard.Agent;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Infrastructure.DependencyInjection;
using IntegrityGuard.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var runBatchNow = args.Contains("--run-batch-now", StringComparer.OrdinalIgnoreCase);

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args.Where(arg => !string.Equals(arg, "--run-batch-now", StringComparison.OrdinalIgnoreCase)).ToArray(),
    ContentRootPath = AppContext.BaseDirectory
});

if (!runBatchNow)
{
    builder.Services.AddWindowsService(options => options.ServiceName = "IntegrityGuardAgent");
}

var controlDirectory = builder.Configuration["AgentControl:Directory"];
var sharedSchedulePath = controlDirectory is not null ? Path.Combine(controlDirectory, "agent-schedule.json") : Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
    "IntegrityGuard",
    "Config",
    "agent-schedule.json");
builder.Configuration.AddJsonFile(sharedSchedulePath, optional: true, reloadOnChange: true);

builder.Services.AddInfrastructure(options =>
{
    builder.Configuration.GetSection(IntegrityGuardOptions.SectionName).Bind(options);
    options.EnforceLicenseWorkGate = true;
    options.LicenseWorkReadSharedCopy = true;
});

builder.Services.Configure<AgentScheduleOptions>(
    builder.Configuration.GetSection(AgentScheduleOptions.SectionName));

if (!runBatchNow)
{
    if (builder.Configuration.GetValue<int>("AgentControl:ParentProcessId") > 0)
        builder.Services.AddHostedService<DesktopLifetimeWorker>();
    builder.Services.AddHostedService<ScheduledScanWorker>();
}

var host = builder.Build();

if (runBatchNow)
{
    var exitCode = await RunBatchNowAsync(host);
    Environment.ExitCode = exitCode;
    return;
}

host.Run();

static async Task<int> RunBatchNowAsync(IHost host)
{
    await host.StartAsync();

    try
    {
        var dataDirs = host.Services.GetRequiredService<DataDirectoryInitializer>();
        dataDirs.EnsureDirectoriesExist();

        using var scope = host.Services.CreateScope();
        var migration = scope.ServiceProvider.GetRequiredService<DatabaseMigrationService>();
        await migration.MigrateAsync();

        var batchService = scope.ServiceProvider.GetRequiredService<IScheduledScanBatchService>();
        var summary = await batchService.RunScheduledBatchAsync();

        Console.WriteLine(
            $"Batch {summary.BatchId}: {summary.Status} — scanned {summary.TargetsScanned}/{summary.TargetsEligible}, " +
            $"{summary.TotalIntegrityChanges} change(s), {summary.TargetsFailed} failure(s).");

        return summary.Status switch
        {
            ScanBatchOverallStatus.AllFailed => 1,
            ScanBatchOverallStatus.PartialFailure => 2,
            _ => 0
        };
    }
    finally
    {
        await host.StopAsync();
    }
}
