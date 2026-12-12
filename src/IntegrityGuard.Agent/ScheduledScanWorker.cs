using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Scheduling;
using IntegrityGuard.Infrastructure.Licensing;
using IntegrityGuard.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Agent;

public sealed class ScheduledScanWorker(DataDirectoryInitializer directories, DatabaseMigrationService migration,
    IServiceScopeFactory scopes, IOptionsMonitor<AgentScheduleOptions> legacyOptions, IConfiguration configuration,
    ILicenseWorkGate licenseWork, ILogger<ScheduledScanWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        SharedLicensePublisher.EnsureDirectory();
        directories.EnsureDirectoriesExist();
        await migration.MigrateAsync(stoppingToken);
        var control = new AgentScheduleStore(configuration["AgentControl:Directory"]);
        var jobs = new AgentJobStore(control.DirectoryPath);
        if (!jobs.Exists)
        {
            using var scope = scopes.CreateScope();
            var targets = await scope.ServiceProvider.GetRequiredService<IMonitoredTargetService>().GetAllAsync(stoppingToken);
            var legacy = legacyOptions.CurrentValue;
            jobs.Initialize(targets.Where(t => t.IncludeInScheduledScans).Select(t => new AgentJob
            {
                Id = Guid.NewGuid(), TargetId = t.Id, Name = $"Daily scan - {t.Name}", FolderName = t.Name, FolderPath = t.RootPath,
                Source = "Local files", Time = legacy.DailyRunTimeLocal, SecurityScans = legacy.RunSecurityScanners,
                Enabled = legacy.Enabled && t.IsEnabled
            }).ToList());
        }
        jobs.MarkEngineAvailable();
        var firstSeen = new HashSet<Guid>();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var definitions = jobs.Load();
                foreach (var job in definitions)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    try { AgentJobPlanner.Validate(job); }
                    catch (ArgumentException ex) { logger.LogError(ex, "Invalid job {JobId}; skipping.", job.Id); continue; }
                    var state = jobs.State(job.Id);
                    if (state is null || state.Revision != job.Revision)
                    {
                        state = new AgentJobState { Revision = job.Revision, NextRun = job.Enabled ? AgentJobPlanner.Next(job, DateTimeOffset.Now) : null };
                        jobs.SaveState(job.Id, state);
                    }
                    if (AgentJobPolicy.HasConflict(job, definitions))
                    {
                        jobs.TakeRequest(job.Id);
                        if (state.Status != "Conflict")
                        {
                            state.Status = "Conflict";
                            state.Message = "This folder has more than one job. Remove the extra job to resume scheduling.";
                            state.NextRun = null;
                            jobs.SaveState(job.Id, state);
                        }
                        continue;
                    }
                    if (state.Status == "Conflict")
                    {
                        state.Status = "Ready"; state.Message = "Duplicate job removed. Ready to run.";
                        state.NextRun = job.Enabled ? AgentJobPlanner.Next(job, DateTimeOffset.Now) : null;
                        jobs.SaveState(job.Id, state);
                    }
                    if (firstSeen.Add(job.Id) && state.Status == "Running")
                    {
                        state.Status = "Interrupted"; state.Message = "Agent stopped during the last run. Review local files before retrying.";
                        state.NextRun = job.Enabled ? AgentJobPlanner.Next(job, DateTimeOffset.Now) : null;
                        jobs.SaveState(job.Id, state);
                    }
                    var requested = jobs.TakeRequest(job.Id);
                    if (!requested && !(job.Enabled && state.NextRun <= DateTimeOffset.Now)) continue;
                    var current = jobs.Load().FirstOrDefault(j => j.Id == job.Id);
                    if (current is null || current.Revision != job.Revision || (!requested && !current.Enabled)) continue;
                    try { licenseWork.ThrowIfNewWorkBlocked(); }
                    catch (InvalidOperationException ex)
                    {
                        state.Status = "Ready";
                        state.Message = ex.Message;
                        state.NextRun = job.Enabled ? AgentJobPlanner.Next(job, DateTimeOffset.Now) : null;
                        jobs.SaveState(job.Id, state);
                        continue;
                    }
                    state.Status = "Running"; state.LastRun = DateTimeOffset.Now;
                    state.Message = job.Source == "FTP download" ? "Downloading FTP files, then scanning..." : "Scanning local files...";
                    jobs.SaveState(job.Id, state);
                    using var scope = scopes.CreateScope();
                    logger.LogInformation("Starting job {JobId}: {Name} ({Source}).", job.Id, job.Name, job.Source);
                    var result = await scope.ServiceProvider.GetRequiredService<AgentJobRunner>().RunAsync(job, stoppingToken, progress => jobs.SaveState(job.Id, progress));
                    result.NextRun = job.Enabled ? AgentJobPlanner.Next(job, DateTimeOffset.Now) : null;
                    jobs.SaveState(job.Id, result);
                    await scope.ServiceProvider.GetRequiredService<IJobEmailNotificationService>().NotifyAsync(job, result, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Agent job processing failed; retrying safely."); }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
