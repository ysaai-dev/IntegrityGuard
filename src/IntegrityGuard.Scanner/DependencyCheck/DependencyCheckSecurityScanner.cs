using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.DependencyCheck;

public sealed partial class DependencyCheckSecurityScanner(
    IOptions<IntegrityGuardOptions> options,
    ISecurityUserSettingsStore userSettingsStore,
    IScannerProcessRunner processRunner,
    DependencyCheckExecutableResolver executableResolver,
    IDependencyCheckNvdApiKeyProvider nvdApiKeyProvider,
    DependencyCheckJsonOutputParser outputParser,
    ILogger<DependencyCheckSecurityScanner> logger) : ISecurityScanner
{
    private const string ReportFileName = "dependency-check-report.json";
    private static readonly TimeSpan VersionProbeTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DetectCacheTtl = TimeSpan.FromMinutes(5);
    private readonly object _detectCacheLock = new();
    private DetectCacheEntry? _detectCache;

    public string Name => "Dependency-Check";

    public Task<ScannerAvailability> DetectAsync(CancellationToken cancellationToken = default)
    {
        var executablePath = executableResolver.ResolveExecutablePath();
        if (executablePath is null)
        {
            ClearDetectCache();
            return Task.FromResult(new ScannerAvailability
            {
                Name = Name,
                IsInstalled = false,
                StatusMessage =
                    "OWASP Dependency-Check was not found. Use Settings -> Security -> Dependency-Check -> Run installer, or " +
                    $"{SecurityScannerInstallLinks.DependencyCheckGitHubReleasesUrl} " +
                    "or set IntegrityGuard:DependencyCheckExecutablePath."
            });
        }

        if (!JavaRuntimeResolver.IsJavaAvailable(out var javaMessage))
        {
            ClearDetectCache();
            return Task.FromResult(new ScannerAvailability
            {
                Name = Name,
                IsInstalled = false,
                ExecutablePath = executablePath,
                StatusMessage = javaMessage
            });
        }

        lock (_detectCacheLock)
        {
            if (_detectCache is { } entry &&
                entry.ExecutablePath.Equals(executablePath, StringComparison.OrdinalIgnoreCase) &&
                entry.ExpiresUtc > DateTime.UtcNow)
            {
                return Task.FromResult(entry.Availability);
            }
        }

        var enabledForScans = DependencyCheckEnablement.IsEnabledForScans(options.Value, userSettingsStore);
        var readyMessage = options.Value.DependencyCheckSkipDatabaseUpdate
            ? "Ready (scan uses --noupdate). Refresh NVD data in Settings → Security."
            : "Ready (scan may update NVD data during each run).";
        var statusMessage = enabledForScans
            ? readyMessage
            : "Installed. Turn on Use in scans to run it during a full scan.";

        var fast = new ScannerAvailability
        {
            Name = Name,
            IsInstalled = true,
            ExecutablePath = executablePath,
            StatusMessage = statusMessage
        };

        CacheDetectResult(executablePath, fast);
        ScheduleVersionProbe(executablePath, cancellationToken);

        return Task.FromResult(fast);
    }

    public async Task<SecurityScanResult> ScanAsync(
        SecurityScanContext context,
        CancellationToken cancellationToken = default)
    {
        if (!DependencyCheckEnablement.IsEnabledForScans(options.Value, userSettingsStore))
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage =
                    "Dependency-Check is installed but not enabled for scans. Settings -> Security -> Use in scans."
            };
        }

        var executablePath = executableResolver.ResolveExecutablePath();
        if (executablePath is null)
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = "Dependency-Check executable was not found."
            };
        }

        var targetRoot = Path.GetFullPath(context.TargetRootPath);
        if (!Directory.Exists(targetRoot))
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = $"Target folder does not exist: {targetRoot}"
            };
        }

        var reportDirectory = Path.Combine(
            options.Value.TempDirectory,
            "dependency-check",
            context.ScanId.ToString("N"));
        Directory.CreateDirectory(reportDirectory);

        var arguments = BuildScanArguments(
            context.ScanId,
            targetRoot,
            reportDirectory,
            options.Value.DependencyCheckSkipDatabaseUpdate);

        logger.LogInformation(
            "Running OWASP Dependency-Check for scan {ScanId} under {Root}.",
            context.ScanId,
            targetRoot);

        ProcessRunResult runResult;
        try
        {
            runResult = await processRunner.RunAsync(
                CreateProcessRequest(
                    executablePath,
                    arguments,
                    targetRoot,
                    TimeSpan.FromSeconds(options.Value.ScannerTimeoutSeconds)),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Dependency-Check process failed for scan {ScanId}.", context.ScanId);
            TryDeleteDirectory(reportDirectory);
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = ex.Message
            };
        }

        if (runResult.TimedOut)
        {
            TryDeleteDirectory(reportDirectory);
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage =
                    $"Dependency-Check timed out after {options.Value.ScannerTimeoutSeconds} seconds.",
                RawOutput = runResult.StandardOutput
            };
        }

        string json;
        try
        {
            var reportPath = Path.Combine(reportDirectory, ReportFileName);
            if (!File.Exists(reportPath))
            {
                reportPath = Directory
                    .EnumerateFiles(reportDirectory, "*.json", SearchOption.TopDirectoryOnly)
                    .FirstOrDefault() ?? reportPath;
            }

            if (!File.Exists(reportPath))
            {
                var detail = string.IsNullOrWhiteSpace(runResult.StandardError)
                    ? $"Dependency-Check exited with code {runResult.ExitCode} and did not write {ReportFileName}."
                    : runResult.StandardError.Trim();

                return new SecurityScanResult
                {
                    ScannerName = Name,
                    Success = false,
                    ErrorMessage = detail,
                    RawOutput = runResult.StandardOutput
                };
            }

            json = await File.ReadAllTextAsync(reportPath, cancellationToken);
        }
        finally
        {
            TryDeleteDirectory(reportDirectory);
        }

        IReadOnlyList<NormalizedFinding> imported;
        try
        {
            imported = outputParser.Parse(json, targetRoot);
        }
        catch (InvalidDataException error)
        {
            logger.LogWarning("Dependency-Check result import failed for scan {ScanId}. No clean scan was established.", context.ScanId);
            return new SecurityScanResult { ScannerName = Name, Success = false, ErrorMessage = error.Message, RawOutput = json };
        }
        var findings = imported.ToList();

        if (runResult.ExitCode is not 0 and not 1)
        {
            var detail = string.IsNullOrWhiteSpace(runResult.StandardError)
                ? $"Dependency-Check exited with code {runResult.ExitCode}."
                : runResult.StandardError.Trim();

            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = detail,
                Findings = findings,
                RawOutput = json
            };
        }

        logger.LogInformation(
            "Dependency-Check returned {Count} finding(s) for scan {ScanId} (exit {ExitCode}).",
            findings.Count,
            context.ScanId,
            runResult.ExitCode);

        return new SecurityScanResult
        {
            ScannerName = Name,
            Success = true,
            Findings = findings,
            RawOutput = json
        };
    }

    private ProcessRunRequest CreateProcessRequest(
        string executablePath,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        TimeSpan timeout)
    {
        return new ProcessRunRequest
        {
            ExecutablePath = executablePath,
            WorkingDirectory = workingDirectory,
            Arguments = arguments,
            Timeout = timeout,
            EnvironmentVariables = DependencyCheckProcessEnvironment.Build(options.Value, nvdApiKeyProvider)
        };
    }

    private List<string> BuildScanArguments(
        Guid scanId,
        string targetRoot,
        string reportDirectory,
        bool skipDatabaseUpdate)
    {
        var args = new List<string>
        {
            "--project",
            $"IntegrityGuard-{scanId:N}",
            "--scan",
            targetRoot,
            "--format",
            "JSON",
            "--out",
            reportDirectory
        };

        if (skipDatabaseUpdate)
        {
            args.Add("--noupdate");
        }

        DependencyCheckCliArguments.AppendSharedOptions(args, options.Value, nvdApiKeyProvider);

        return args;
    }

    private void ScheduleVersionProbe(string executablePath, CancellationToken cancellationToken)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var versionResult = await processRunner.RunAsync(
                    CreateProcessRequest(
                        executablePath,
                        ["--version"],
                        workingDirectory: string.Empty,
                        VersionProbeTimeout),
                    cancellationToken);

                if (versionResult.TimedOut || versionResult.ExitCode != 0)
                {
                    return;
                }

                var version = ParseVersion(versionResult.StandardOutput, versionResult.StandardError);
                var baseMessage = options.Value.DependencyCheckSkipDatabaseUpdate
                    ? "Ready (scan uses --noupdate)"
                    : "Ready (scan may update NVD data)";
                var enriched = new ScannerAvailability
                {
                    Name = Name,
                    IsInstalled = true,
                    Version = version,
                    ExecutablePath = executablePath,
                    StatusMessage = string.IsNullOrWhiteSpace(version)
                        ? $"{baseMessage}."
                        : $"{baseMessage} · {version}."
                };

                CacheDetectResult(executablePath, enriched);
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Background Dependency-Check version probe failed.");
            }
        }, CancellationToken.None);
    }

    private void CacheDetectResult(string executablePath, ScannerAvailability availability)
    {
        lock (_detectCacheLock)
        {
            _detectCache = new DetectCacheEntry(
                executablePath,
                availability,
                DateTime.UtcNow.Add(DetectCacheTtl));
        }
    }

    private void ClearDetectCache()
    {
        lock (_detectCacheLock)
        {
            _detectCache = null;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    private sealed record DetectCacheEntry(
        string ExecutablePath,
        ScannerAvailability Availability,
        DateTime ExpiresUtc);

    private static string? ParseVersion(string stdout, string stderr)
    {
        var combined = $"{stdout}\n{stderr}".Trim();
        if (combined.Length == 0)
        {
            return null;
        }

        var match = VersionLineRegex().Match(combined);
        return match.Success
            ? match.Value.Trim()
            : combined.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
    }

    [GeneratedRegex(@"\d+\.\d+\.\d+")]
    private static partial Regex VersionLineRegex();
}
