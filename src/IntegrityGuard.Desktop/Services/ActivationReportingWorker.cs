using IntegrityGuard.Infrastructure.Services;
using Microsoft.Extensions.Hosting;

namespace IntegrityGuard.Desktop.Services;

public sealed class ActivationReportingWorker(ProductLicenseStore store, LicenseActivationReporter reporter) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                store.QueueSavedActivation();
                await reporter.SendPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            { Serilog.Log.Warning("Activation reporting deferred ({ErrorType}).", ex.GetType().Name); }
            try { await reporter.WaitForWorkAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
