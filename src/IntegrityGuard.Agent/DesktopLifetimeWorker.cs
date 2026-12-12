using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace IntegrityGuard.Agent;

// Used only when Desktop explicitly launches a development child Agent.
public sealed class DesktopLifetimeWorker(IConfiguration configuration, IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pid = configuration.GetValue<int>("AgentControl:ParentProcessId");
        var started = configuration.GetValue<long>("AgentControl:ParentStartTicks");
        // Console.In can synchronously block even through ReadLineAsync.
        // Keep parent monitoring independent of the redirected input reader.
        var input = Task.Run(() => Console.ReadLine(), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var parent = Process.GetProcessById(pid);
                if (parent.HasExited || parent.StartTime.ToUniversalTime().Ticks != started) break;
            }
            catch (ArgumentException) { break; }
            if (input.IsCompleted) break;
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
        lifetime.StopApplication();
    }
}
