using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Scanner.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.DependencyCheck;

public sealed class DependencyCheckDatabaseUpdateService(
    IOptions<IntegrityGuardOptions> options,
    DependencyCheckExecutableResolver executableResolver,
    IDependencyCheckNvdApiKeyProvider nvdApiKeyProvider,
    IScannerProcessRunner processRunner,
    ILogger<DependencyCheckDatabaseUpdateService> logger) : IDependencyCheckDatabaseUpdateService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly object _updateGate = new();
    private Task<TrivyDatabaseUpdateResult>? _inFlightUpdate;

    public bool IsUpdateInProgress { get; private set; }

    public DependencyCheckUpdateProgress? CurrentUpdateProgress { get; private set; }

    public event EventHandler<DependencyCheckUpdateProgress>? UpdateProgressChanged;

    public event EventHandler? UpdateCompleted;

    public bool CanUpdateDatabase() =>
        executableResolver.ResolveExecutablePath() is not null
        && JavaRuntimeResolver.IsJavaAvailable(out _);

    public async Task<TrivyDatabaseUpdateResult> UpdateDatabaseIfDueAsync(CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableDependencyCheckScanner)
        {
            return TrivyDatabaseUpdateResult.Skipped(
                "Automatic Dependency-Check updates are off. Use Settings -> Security -> Update when you need NVD data.");
        }

        var lastUtc = await ReadLastSuccessfulUpdateUtcAsync(cancellationToken);
        var minHours = Math.Max(1, options.Value.DependencyCheckDatabaseUpdateMinIntervalHours);
        if (lastUtc is not null && DateTime.UtcNow - lastUtc.Value < TimeSpan.FromHours(minHours))
        {
            return TrivyDatabaseUpdateResult.Skipped(
                $"Dependency-Check data was updated {lastUtc.Value:u}; next refresh after {minHours} hour(s).");
        }

        return await UpdateDatabaseAsync(force: false, progress: null, cancellationToken);
    }

    public Task<TrivyDatabaseUpdateResult> UpdateDatabaseAsync(
        bool force,
        IProgress<DependencyCheckUpdateProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        lock (_updateGate)
        {
            if (_inFlightUpdate is not null)
            {
                return _inFlightUpdate;
            }

            _inFlightUpdate = UpdateDatabaseCoreAsync(force, progress, cancellationToken);
            return _inFlightUpdate;
        }
    }

    private async Task<TrivyDatabaseUpdateResult> UpdateDatabaseCoreAsync(
        bool force,
        IProgress<DependencyCheckUpdateProgress>? progress,
        CancellationToken cancellationToken)
    {
        IsUpdateInProgress = true;
        try
        {
            return await RunDependencyCheckUpdateAsync(force, progress, cancellationToken);
        }
        finally
        {
            IsUpdateInProgress = false;
            CurrentUpdateProgress = null;
            lock (_updateGate)
            {
                _inFlightUpdate = null;
            }

            UpdateCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task<TrivyDatabaseUpdateResult> RunDependencyCheckUpdateAsync(
        bool force,
        IProgress<DependencyCheckUpdateProgress>? progress,
        CancellationToken cancellationToken)
    {
        var executablePath = executableResolver.ResolveExecutablePath();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return TrivyDatabaseUpdateResult.Failed(
                "Dependency-Check was not found. Install from https://owasp.org/www-project-dependency-check/ " +
                "or set IntegrityGuard:DependencyCheckExecutablePath.");
        }

        if (!JavaRuntimeResolver.IsJavaAvailable(out var javaMessage))
        {
            return TrivyDatabaseUpdateResult.Failed(javaMessage ?? "Java is required for Dependency-Check.");
        }

        if (!nvdApiKeyProvider.IsConfigured())
        {
            return TrivyDatabaseUpdateResult.Failed(
                "Save an NVD API key in Settings -> Security before updating Dependency-Check data.");
        }

        if (!force)
        {
            var lastUtc = await ReadLastSuccessfulUpdateUtcAsync(cancellationToken);
            var minHours = Math.Max(1, options.Value.DependencyCheckDatabaseUpdateMinIntervalHours);
            if (lastUtc is not null && DateTime.UtcNow - lastUtc.Value < TimeSpan.FromHours(minHours))
            {
                return TrivyDatabaseUpdateResult.Skipped(
                    $"Dependency-Check data was updated {lastUtc.Value:u}; use refresh anyway to bypass the {minHours}-hour interval.");
            }
        }

        var args = new List<string> { "--updateonly" };
        DependencyCheckCliArguments.AppendSharedOptions(args, options.Value, nvdApiKeyProvider);

        var timeoutSeconds = Math.Max(60, options.Value.DependencyCheckDatabaseUpdateTimeoutSeconds);
        logger.LogInformation("Running Dependency-Check --updateonly ({Executable}).", executablePath);

        var startedUtc = DateTime.UtcNow;
        var broadcast = new Progress<DependencyCheckUpdateProgress>(report =>
        {
            CurrentUpdateProgress = report;
            progress?.Report(report);
            UpdateProgressChanged?.Invoke(this, report);
        });
        var progressReporter = new DependencyCheckUpdateProgressReporter(options.Value, broadcast, startedUtc);
        progressReporter.CaptureBaselineBytes();
        progressReporter.ReportProgress();

        using var pollCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pollTask = PollDependencyCheckProgressAsync(progressReporter, pollCts.Token);

        ProcessRunResult runResult;
        try
        {
            Directory.CreateDirectory(DependencyCheckCliArguments.GetDataDirectory(options.Value));
            runResult = await processRunner.RunAsync(
                CreateProcessRequest(
                    executablePath,
                    args,
                    timeoutSeconds,
                    options.Value,
                    nvdApiKeyProvider,
                    progressReporter.HandleOutputLine),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Dependency-Check --updateonly failed.");
            return TrivyDatabaseUpdateResult.Failed(ex.Message);
        }
        finally
        {
            pollCts.Cancel();
            try
            {
                await pollTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected when update completes.
            }
        }

        if (runResult.TimedOut)
        {
            return TrivyDatabaseUpdateResult.Failed(
                $"Dependency-Check --updateonly timed out after {timeoutSeconds} seconds.");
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

            var friendly = DependencyCheckUserMessages.FormatFailure(
                string.IsNullOrWhiteSpace(detail)
                    ? $"Dependency-Check --updateonly exited with code {runResult.ExitCode}."
                    : detail,
                hasNvdApiKeyConfigured: nvdApiKeyProvider.IsConfigured());

            return TrivyDatabaseUpdateResult.Failed(friendly);
        }

        var completedUtc = DateTime.UtcNow;
        progressReporter.ReportCompleted();
        await WriteLastSuccessfulUpdateUtcAsync(completedUtc, cancellationToken);
        logger.LogInformation("Dependency-Check NVD data update completed at {Utc}.", completedUtc);

        return TrivyDatabaseUpdateResult.Succeeded(
            $"Dependency-Check vulnerability data updated ({completedUtc:u}). This can take several minutes.",
            completedUtc);
    }

    private static async Task PollDependencyCheckProgressAsync(
        DependencyCheckUpdateProgressReporter reporter,
        CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                reporter.PollDataDirectory();
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when the update finishes.
        }
    }

    private static ProcessRunRequest CreateProcessRequest(
        string executablePath,
        IReadOnlyList<string> arguments,
        int timeoutSeconds,
        IntegrityGuardOptions appOptions,
        IDependencyCheckNvdApiKeyProvider nvdApiKeyProvider,
        Action<ProcessStreamLine>? onOutputLine = null)
    {
        return new ProcessRunRequest
        {
            ExecutablePath = executablePath,
            Arguments = arguments,
            Timeout = TimeSpan.FromSeconds(timeoutSeconds),
            EnvironmentVariables = DependencyCheckProcessEnvironment.Build(appOptions, nvdApiKeyProvider),
            OnOutputLine = onOutputLine
        };
    }

    public DateTime? GetLastSuccessfulDataUpdateUtc() => ReadLastSuccessfulUpdateUtcCore();

    private string StateFilePath =>
        Path.Combine(DependencyCheckCliArguments.GetDataDirectory(options.Value), "dependency-check-db-update.json");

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
            var doc = JsonSerializer.Deserialize<DbUpdateStateDocument>(json, JsonOptions);
            return doc?.LastSuccessfulUpdateUtc;
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not read Dependency-Check update state from {Path}.", path);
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

        var doc = new DbUpdateStateDocument { LastSuccessfulUpdateUtc = utc };
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken);
    }

    private sealed class DbUpdateStateDocument
    {
        public DateTime LastSuccessfulUpdateUtc { get; set; }
    }
}
