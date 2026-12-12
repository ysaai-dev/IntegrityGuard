using System.Text.RegularExpressions;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;
using IntegrityGuard.Scanner.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Trivy;

public sealed partial class TrivySecurityScanner(
    IOptions<IntegrityGuardOptions> options,
    IScannerProcessRunner processRunner,
    TrivyExecutableResolver executableResolver,
    TrivyCliCapabilityResolver cliCapabilityResolver,
    TrivyJsonOutputParser outputParser,
    ILogger<TrivySecurityScanner> logger) : ISecurityScanner
{
    public string Name => "Trivy";

    public Task<ScannerAvailability> DetectAsync(CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableTrivyScanner)
        {
            return Task.FromResult(new ScannerAvailability
            {
                Name = Name,
                IsInstalled = false,
                StatusMessage = "Set IntegrityGuard:EnableTrivyScanner to true to run Trivy after scans."
            });
        }

        var executablePath = executableResolver.ResolveExecutablePath();
        if (executablePath is null)
        {
            return Task.FromResult(new ScannerAvailability
            {
                Name = Name,
                IsInstalled = false,
                StatusMessage =
                    "Trivy was not found for the current Windows account. Use Settings > Security > Trivy > Run installer to install for Desktop and the Windows Agent (administrator approval required), or set IntegrityGuard:TrivyExecutablePath to a service-accessible executable."
            });
        }

        var configuration = $"fs, {GetScannersArgument()}";
        return ScannerLaunchProbe.CheckAsync(processRunner, Name, executablePath, configuration, ParseVersion, cancellationToken);
    }

    public async Task<SecurityScanResult> ScanAsync(
        SecurityScanContext context,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableTrivyScanner)
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = "Trivy scanner is disabled in configuration."
            };
        }

        var executablePath = executableResolver.ResolveExecutablePath();
        if (executablePath is null)
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = "Trivy executable was not found."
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

        var scanners = GetScannersArgument();
        TrivyCliCapabilities capabilities;
        try
        {
            capabilities = await cliCapabilityResolver.ResolveAsync(executablePath, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not detect Trivy CLI capabilities for scan {ScanId}.", context.ScanId);
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = ex.Message
            };
        }

        Task<ProcessRunResult> RunAsync(string scannerList) => processRunner.RunAsync(
            new ProcessRunRequest
            {
                ExecutablePath = executablePath,
                WorkingDirectory = targetRoot,
                Arguments = [capabilities.FilesystemSubcommand, "--scanners", scannerList, "--format", "json", "--quiet", "."],
                Timeout = TimeSpan.FromSeconds(options.Value.ScannerTimeoutSeconds)
            },
            cancellationToken);

        logger.LogInformation(
            "Running Trivy for scan {ScanId} under {Root} (scanners={Scanners}, subcommand={Subcommand}).",
            context.ScanId,
            targetRoot,
            scanners,
            capabilities.FilesystemSubcommand);

        ProcessRunResult runResult;
        try
        {
            runResult = await RunAsync(scanners);
            if (!runResult.TimedOut && runResult.ExitCode is not (0 or 1) && LegacyScannerNames(scanners, runResult.StandardError) is { } legacy)
            {
                logger.LogInformation("This Trivy version uses older scanner names; retrying with {Scanners}.", legacy);
                runResult = await RunAsync(legacy);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Trivy process failed for scan {ScanId}.", context.ScanId);
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = ex.Message
            };
        }

        if (runResult.TimedOut)
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = $"Trivy timed out after {options.Value.ScannerTimeoutSeconds} seconds.",
                RawOutput = runResult.StandardOutput
            };
        }

        var json = !string.IsNullOrWhiteSpace(runResult.StandardOutput)
            ? runResult.StandardOutput
            : runResult.StandardError;

        IReadOnlyList<NormalizedFinding> imported;
        try
        {
            imported = outputParser.Parse(json, targetRoot);
        }
        catch (InvalidDataException error)
        {
            logger.LogWarning("Trivy result import failed for scan {ScanId}. No clean scan was established.", context.ScanId);
            return new SecurityScanResult { ScannerName = Name, Success = false, ErrorMessage = error.Message, RawOutput = json };
        }
        var findings = imported.ToList();
        var reported = findings.Where(f => f.Cve != null).Select(f => (f.PackageName, f.Cve)).ToHashSet();
        findings.AddRange(ManifestAdvisories.Findings(targetRoot).Where(f => !reported.Contains((f.PackageName, f.Cve))));

        if (runResult.ExitCode != 0 && runResult.ExitCode != 1)
        {
            var detail = string.IsNullOrWhiteSpace(runResult.StandardError)
                ? $"Trivy exited with code {runResult.ExitCode}."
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
            "Trivy returned {Count} finding(s) for scan {ScanId} (exit {ExitCode}).",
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

    private string GetScannersArgument()
    {
        var value = options.Value.TrivyScanners;
        return string.IsNullOrWhiteSpace(value) ? IntegrityGuardOptions.DefaultTrivyScanners : value.Trim();
    }

    /// <summary>Trivy before 0.46 calls the misconfiguration scanner "config"; null when no retry applies.</summary>
    internal static string? LegacyScannerNames(string scanners, string? standardError)
    {
        var names = scanners.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!names.Contains("misconfig", StringComparer.OrdinalIgnoreCase)
            || standardError?.Contains("misconfig", StringComparison.OrdinalIgnoreCase) != true)
            return null;
        return string.Join(",", names.Select(n => n.Equals("misconfig", StringComparison.OrdinalIgnoreCase) ? "config" : n));
    }

    private static string? ParseVersion(string stdout, string stderr)
    {
        var combined = $"{stdout}\n{stderr}".Trim();
        if (combined.Length == 0)
        {
            return null;
        }

        var match = VersionLineRegex().Match(combined);
        return match.Success ? match.Value.Trim() : combined.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
    }

    [GeneratedRegex(@"\d+\.\d+\.\d+")]
    private static partial Regex VersionLineRegex();
}
