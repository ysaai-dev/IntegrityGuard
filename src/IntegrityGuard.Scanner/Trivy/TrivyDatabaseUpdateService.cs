using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Scanner.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Trivy;

public sealed class TrivyDatabaseUpdateService(
    IOptions<IntegrityGuardOptions> options,
    TrivyExecutableResolver executableResolver,
    TrivyCliCapabilityResolver cliCapabilityResolver,
    IScannerProcessRunner processRunner,
    ILogger<TrivyDatabaseUpdateService> logger) : ITrivyDatabaseUpdateService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task<TrivyDatabaseUpdateResult> UpdateDatabaseIfDueAsync(CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableTrivyScanner)
        {
            return TrivyDatabaseUpdateResult.Skipped("Trivy scanner is disabled in configuration.");
        }

        var lastUtc = await ReadLastSuccessfulUpdateUtcAsync(cancellationToken);
        var minHours = Math.Max(1, options.Value.TrivyDatabaseUpdateMinIntervalHours);
        if (lastUtc is not null && DateTime.UtcNow - lastUtc.Value < TimeSpan.FromHours(minHours))
        {
            return TrivyDatabaseUpdateResult.Skipped(
                $"Trivy database was updated {lastUtc.Value:u}; next refresh after {minHours} hour(s).");
        }

        return await UpdateDatabaseAsync(force: false, cancellationToken);
    }

    public async Task<TrivyDatabaseUpdateResult> UpdateDatabaseAsync(
        bool force,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableTrivyScanner)
        {
            return TrivyDatabaseUpdateResult.Skipped("Trivy scanner is disabled in configuration.");
        }

        var executablePath = executableResolver.ResolveExecutablePath();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return TrivyDatabaseUpdateResult.Failed(
                "Trivy was not found. Install from https://trivy.dev/ or set IntegrityGuard:TrivyExecutablePath.");
        }

        if (!force)
        {
            var lastUtc = await ReadLastSuccessfulUpdateUtcAsync(cancellationToken);
            var minHours = Math.Max(1, options.Value.TrivyDatabaseUpdateMinIntervalHours);
            if (lastUtc is not null && DateTime.UtcNow - lastUtc.Value < TimeSpan.FromHours(minHours))
            {
                return TrivyDatabaseUpdateResult.Skipped(
                    $"Trivy database was updated {lastUtc.Value:u}; use refresh anyway to bypass the {minHours}-hour interval.");
            }
        }

        TrivyCliCapabilities capabilities;
        try
        {
            capabilities = await cliCapabilityResolver.ResolveAsync(executablePath, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not detect Trivy CLI capabilities.");
            return TrivyDatabaseUpdateResult.Failed(ex.Message);
        }

        if (capabilities.DatabaseUpdateMode == TrivyDatabaseUpdateMode.None)
        {
            return TrivyDatabaseUpdateResult.Failed(
                "This Trivy install is too old for a database refresh command. Use Settings → Security → Get Trivy to install a current release, or run a scan and let Trivy download data on first use.");
        }

        IReadOnlyList<string> updateArgs;
        try
        {
            updateArgs = capabilities.BuildDatabaseUpdateArguments();
        }
        catch (Exception ex)
        {
            return TrivyDatabaseUpdateResult.Failed(ex.Message);
        }

        var timeoutSeconds = Math.Max(60, options.Value.TrivyDatabaseUpdateTimeoutSeconds);
        logger.LogInformation(
            "Running Trivy database update ({Executable}, mode {Mode}).",
            executablePath,
            capabilities.DatabaseUpdateMode);

        ProcessRunResult runResult;
        try
        {
            runResult = await processRunner.RunAsync(
                new ProcessRunRequest
                {
                    ExecutablePath = executablePath,
                    Arguments = updateArgs,
                    Timeout = TimeSpan.FromSeconds(timeoutSeconds)
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Trivy database update process failed.");
            return TrivyDatabaseUpdateResult.Failed(ex.Message);
        }

        if (runResult.TimedOut)
        {
            return TrivyDatabaseUpdateResult.Failed(
                $"Trivy database update timed out after {timeoutSeconds} seconds.");
        }

        if (runResult.ExitCode != 0)
        {
            var detail = string.IsNullOrWhiteSpace(runResult.StandardError)
                ? runResult.StandardOutput.Trim()
                : runResult.StandardError.Trim();
            if (detail.Length > 500)
            {
                detail = detail[..500] + "…";
            }

            return TrivyDatabaseUpdateResult.Failed(
                string.IsNullOrWhiteSpace(detail)
                    ? $"Trivy database update exited with code {runResult.ExitCode}."
                    : detail);
        }

        var completedUtc = DateTime.UtcNow;
        await WriteLastSuccessfulUpdateUtcAsync(completedUtc, cancellationToken);
        logger.LogInformation("Trivy database update completed at {Utc}.", completedUtc);

        return TrivyDatabaseUpdateResult.Succeeded(
            $"Trivy vulnerability database updated ({completedUtc:u}).",
            completedUtc);
    }

    public DateTime? GetLastSuccessfulDataUpdateUtc() => ReadLastSuccessfulUpdateUtcCore();

    private string StateFilePath =>
        Path.Combine(options.Value.DataDirectory, "Config", "trivy-db-update.json");

    private async Task<DateTime?> ReadLastSuccessfulUpdateUtcAsync(CancellationToken cancellationToken)
    {
        return ReadLastSuccessfulUpdateUtcCore();
    }

    private DateTime? ReadLastSuccessfulUpdateUtcCore()
    {
        var path = StateFilePath;
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(path);
            var doc = JsonSerializer.Deserialize<TrivyDbUpdateStateDocument>(json, JsonOptions);
            return doc?.LastSuccessfulUpdateUtc;
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not read Trivy db update state from {Path}.", path);
            return null;
        }
    }

    private async Task WriteLastSuccessfulUpdateUtcAsync(DateTime utc, CancellationToken cancellationToken)
    {
        var path = StateFilePath;
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var doc = new TrivyDbUpdateStateDocument { LastSuccessfulUpdateUtc = utc };
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken);
    }

    private sealed class TrivyDbUpdateStateDocument
    {
        public DateTime LastSuccessfulUpdateUtc { get; set; }
    }
}
