using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;
using IntegrityGuard.Scanner.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Semgrep;

public sealed partial class SemgrepSecurityScanner(
    IOptions<IntegrityGuardOptions> options,
    IScannerProcessRunner processRunner,
    SemgrepExecutableResolver executableResolver,
    SemgrepJsonOutputParser outputParser,
    ILogger<SemgrepSecurityScanner> logger) : ISecurityScanner
{
    public string Name => "Semgrep";

    public Task<ScannerAvailability> DetectAsync(CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableSemgrepScanner)
        {
            return Task.FromResult(new ScannerAvailability
            {
                Name = Name,
                IsInstalled = false,
                StatusMessage = "Set IntegrityGuard:EnableSemgrepScanner to true to run Semgrep after scans."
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
                    $"Semgrep was not found. Use Settings -> Security -> Semgrep -> Run installer, or {SecurityScannerInstallLinks.SemgrepInstallUrl} " +
                    "or set IntegrityGuard:SemgrepExecutablePath."
            });
        }

        var configuration = SemgrepConfigArguments.Describe(options.Value.SemgrepConfig,
            SemgrepConfigArguments.BundledRulesPath(options.Value.EnableBundledSemgrepRules));
        return ScannerLaunchProbe.CheckAsync(processRunner, Name, executablePath, configuration, ParseVersion, cancellationToken);
    }

    public async Task<SecurityScanResult> ScanAsync(
        SecurityScanContext context,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableSemgrepScanner)
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = "Semgrep scanner is disabled in configuration."
            };
        }

        var executablePath = executableResolver.ResolveExecutablePath();
        if (executablePath is null)
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = "Semgrep executable was not found."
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

        var bundledRules = SemgrepConfigArguments.BundledRulesPath(options.Value.EnableBundledSemgrepRules);
        var config = SemgrepConfigArguments.Describe(options.Value.SemgrepConfig, bundledRules);
        List<string> Arguments(bool allowExperimentalFlag)
        {
            var arguments = new List<string> { "scan" };
            arguments.AddRange(SemgrepConfigArguments.Build(options.Value.SemgrepConfig, bundledRules));
            arguments.AddRange(SemgrepConfigArguments.FileSelection(targetRoot, allowExperimentalFlag));
            arguments.AddRange(["--json", "--quiet", "--disable-version-check", "."]);
            return arguments;
        }
        Task<ProcessRunResult> RunAsync(bool allowExperimentalFlag) => processRunner.RunAsync(
            new ProcessRunRequest
            {
                ExecutablePath = executablePath,
                WorkingDirectory = targetRoot,
                Arguments = Arguments(allowExperimentalFlag),
                Timeout = TimeSpan.FromSeconds(options.Value.ScannerTimeoutSeconds)
            },
            cancellationToken);

        logger.LogInformation(
            "Running Semgrep for scan {ScanId} under {Root} with config {Config}.",
            context.ScanId,
            targetRoot,
            config);

        ProcessRunResult runResult;
        try
        {
            runResult = await RunAsync(allowExperimentalFlag: true);
            if (!runResult.TimedOut && SemgrepConfigArguments.RejectedExperimentalFlag(runResult.StandardError))
            {
                logger.LogInformation("This Semgrep version does not support {Flag}; scanning with its default exclusions.",
                    SemgrepConfigArguments.IgnoreDefaultExclusionsFlag);
                runResult = await RunAsync(allowExperimentalFlag: false);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Semgrep process failed for scan {ScanId}.", context.ScanId);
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
                ErrorMessage = $"Semgrep timed out after {options.Value.ScannerTimeoutSeconds} seconds.",
                RawOutput = runResult.StandardOutput
            };
        }

        var json = !string.IsNullOrWhiteSpace(runResult.StandardOutput)
            ? runResult.StandardOutput
            : runResult.StandardError;

        IReadOnlyList<NormalizedFinding> findings;
        try {findings = outputParser.Parse(json, targetRoot);}
        catch(InvalidDataException error)
        {
            logger.LogWarning("Semgrep result import failed for scan {ScanId}. No clean scan was established.",context.ScanId);
            return new SecurityScanResult{ScannerName=Name,Success=false,ErrorMessage=error.Message,RawOutput=json};
        }

        if (runResult.ExitCode != 0 && runResult.ExitCode != 1)
        {
            var detail = string.IsNullOrWhiteSpace(runResult.StandardError)
                ? $"Semgrep exited with code {runResult.ExitCode}."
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

        // A successful process can still report files it could not analyze.
        // Such a run must not clear earlier findings or confirm a repair.
        using var report = JsonDocument.Parse(json);
        if (report.RootElement.TryGetProperty("errors", out var errors)
            && (errors.ValueKind != JsonValueKind.Array || errors.GetArrayLength() > 0))
        {
            return new SecurityScanResult
            {
                ScannerName = Name,
                Success = false,
                ErrorMessage = DescribeAnalysisError(errors),
                Findings = findings,
                RawOutput = json
            };
        }

        logger.LogInformation(
            "Semgrep returned {Count} finding(s) for scan {ScanId} (exit {ExitCode}).",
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

    private static string DescribeAnalysisError(JsonElement errors)
    {
        const string summary = "Semgrep reported analysis errors. No clean scan was established.";
        if (errors.ValueKind != JsonValueKind.Array || errors.GetArrayLength() == 0
            || errors[0].ValueKind != JsonValueKind.Object)
            return summary;

        var first = errors[0];
        foreach (var property in new[] { "short_msg", "message", "type" })
        {
            if (!first.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
                continue;
            var detail = value.GetString()!.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(detail)) continue;
            return $"{summary} First scanner error: {(detail.Length > 240 ? detail[..240] + "…" : detail)}";
        }

        return summary;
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
