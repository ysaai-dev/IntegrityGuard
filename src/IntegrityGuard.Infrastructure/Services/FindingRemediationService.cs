using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Remediation;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using IntegrityGuard.Infrastructure.Services.Remediation;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Semgrep;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class FindingRemediationService(
    IntegrityGuardDbContext dbContext,
    IPathSafetyService pathSafety,
    IFileHashService fileHashService,
    IRemediationHistoryService remediationHistoryService,
    IAuditService auditService,
    IScannerProcessRunner processRunner,
    SemgrepExecutableResolver semgrepExecutableResolver,
    IOptions<IntegrityGuardOptions> options,
    ILogger<FindingRemediationService> logger) : IFindingRemediationService
{
    private static readonly HashSet<string> SemgrepFixExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".php", ".js", ".jsx", ".ts", ".tsx", ".py", ".java", ".go", ".rb", ".cs", ".html", ".vue"
    };

    public async Task<FindingRemediationPlan> GetPlanAsync(Guid findingId, CancellationToken cancellationToken = default)
    {
        var finding = await LoadFindingAsync(findingId, cancellationToken)
            ?? throw new InvalidOperationException("Finding was not found.");

        var root = finding.Scan!.MonitoredTarget!.RootPath;
        var relativePath = finding.RelativePath;

        if (IsSemgrepAutofixCandidate(finding))
        {
            var blockReason = semgrepExecutableResolver.ResolveExecutablePath() is null
                ? "Semgrep is unavailable. Check Settings → Security before trying again."
                : !File.Exists(pathSafety.GetSafeFullPath(root, relativePath))
                    ? $"The current file '{relativePath}' is missing or inaccessible. Check the file and run a fresh scan."
                    : null;
            return new FindingRemediationPlan
            {
                FindingId = findingId,
                Kind = FindingRemediationKind.SemgrepAutofix,
                CanApply = blockReason is null,
                Summary = blockReason ??
                    $"Run Semgrep autofix on '{relativePath}' under the monitored folder. " +
                    "Only rules with an autofix change the file. The finding count updates after security scanners re-run (automatic after a successful change).",
                TargetRootPath = root,
                RelativePath = relativePath,
                Scanner = finding.Scanner,
                RuleId = finding.RuleId
            };
        }

        if (IsDependencyBumpCandidate(finding))
        {
            var manifestPath = DependencyManifestPaths.ResolveManifestRelativePath(relativePath);
            var fixedVersion = ResolveFixedVersion(finding);
            var canApply = !string.IsNullOrWhiteSpace(fixedVersion);
            var safetyMessage="No patched version was found in this advisory. Upgrade manually using the recommendation, then re-scan.";
            if(canApply)canApply=CheckDependencyFiles(root,manifestPath,finding.PackageName!,fixedVersion!,out safetyMessage);
            return new FindingRemediationPlan
            {
                FindingId = findingId,
                Kind = FindingRemediationKind.DependencyVersionBump,
                CanApply = canApply,
                Summary = canApply
                    ? $"Update '{finding.PackageName}' in '{manifestPath}' to {fixedVersion}. Current manifest and companion-file versions were checked."
                    : safetyMessage,
                TargetRootPath = root,
                RelativePath = manifestPath,
                PackageName = finding.PackageName,
                InstalledVersion = finding.InstalledVersion,
                FixedVersion = fixedVersion,
                Scanner = finding.Scanner
            };
        }

        return new FindingRemediationPlan
        {
            FindingId = findingId,
            Kind = FindingRemediationKind.None,
            CanApply = false,
            Summary = "This finding does not support automated fix yet. Use the recommendation manually or restore from baseline.",
            TargetRootPath = root,
            RelativePath = relativePath,
            Scanner = finding.Scanner
        };
    }

    public async Task<FindingRemediationResult> ApplyAsync(Guid findingId, CancellationToken cancellationToken = default)
    {
        var finding = await LoadFindingAsync(findingId, cancellationToken)
            ?? throw new InvalidOperationException("Finding was not found.");

        var plan = await GetPlanAsync(findingId, cancellationToken);
        FindingRemediationResult result;
        if (!plan.CanApply || plan.Kind == FindingRemediationKind.None)
        {
            result = new FindingRemediationResult
            {
                Success = false,
                BlockedBeforeApply = true,
                Message = plan.Summary
            };
        }
        else
        {
            result = plan.Kind switch
            {
                FindingRemediationKind.SemgrepAutofix => await ApplySemgrepAutofixAsync(plan, cancellationToken),
                FindingRemediationKind.DependencyVersionBump => ApplyDependencyBump(plan),
                _ => new FindingRemediationResult { Success = false, Message = "Unsupported remediation kind." }
            };
        }

        result.HistoryEntryId = Guid.NewGuid();
        await RecordHistoryAsync(finding, plan, result, cancellationToken);
        await RecordAuditAsync(finding, plan, result, cancellationToken);
        return result;
    }

    private async Task RecordAuditAsync(
        Domain.Entities.VulnerabilityFinding finding,
        FindingRemediationPlan plan,
        FindingRemediationResult result,
        CancellationToken cancellationToken)
    {
        var targetName = finding.Scan?.MonitoredTarget?.Name ?? "Unknown";
        var summary = result.Success
            ? $"Applied {plan.Kind} for {finding.Scanner} finding '{finding.RuleId}' on {targetName} ({finding.RelativePath})."
            : $"Failed {plan.Kind} for {finding.Scanner} finding '{finding.RuleId}' on {targetName}: {result.Message}";

        if (summary.Length > 900)
        {
            summary = summary[..900];
        }

        await auditService.RecordAsync(
            result.Success ? AuditEventType.RemediationApplied : AuditEventType.RemediationFailed,
            nameof(Domain.Entities.VulnerabilityFinding),
            finding.Id,
            summary,
            cancellationToken: cancellationToken);
    }

    private async Task RecordHistoryAsync(
        Domain.Entities.VulnerabilityFinding finding,
        FindingRemediationPlan plan,
        FindingRemediationResult result,
        CancellationToken cancellationToken)
    {
        var message = result.Message;
        if (message.Length > 2000)
        {
            message = message[..2000];
        }

        await remediationHistoryService.RecordAsync(
            new Domain.Entities.FindingRemediationHistoryEntry
            {
                Id = result.HistoryEntryId,
                AppliedUtc = DateTime.UtcNow,
                AppliedBy = Environment.UserName,
                FindingId = finding.Id,
                ScanId = finding.ScanId,
                TargetName = finding.Scan?.MonitoredTarget?.Name ?? "Unknown",
                TargetRootPath = plan.TargetRootPath ?? finding.Scan?.MonitoredTarget?.RootPath,
                Scanner = finding.Scanner,
                RuleId = finding.RuleId,
                RelativePath = finding.RelativePath,
                LineNumber = finding.LineNumber,
                RemediationKind = plan.Kind.ToString(),
                Success = result.Success,
                Message = message,
                BackupDirectory = result.BackupDirectory
            },
            cancellationToken);
    }

    private async Task<FindingRemediationResult> ApplySemgrepAutofixAsync(
        FindingRemediationPlan plan,
        CancellationToken cancellationToken)
    {
        var executable = semgrepExecutableResolver.ResolveExecutablePath();
        if (executable is null)
        {
            return new FindingRemediationResult { BlockedBeforeApply = true, Message = "Semgrep is unavailable. Check Settings → Security before trying again." };
        }

        var root = Path.GetFullPath(plan.TargetRootPath);
        pathSafety.EnsureSafeDestination(root, plan.RelativePath);
        var targetFile = pathSafety.GetSafeFullPath(root, plan.RelativePath);
        if (!File.Exists(targetFile))
        {
            return new FindingRemediationResult { BlockedBeforeApply = true, Message = $"The current file '{plan.RelativePath}' is missing or inaccessible. Check the file and run a fresh scan." };
        }

        var backupDir = BackupFile(root, plan.RelativePath, targetFile);
        var hashBefore = await fileHashService.ComputeSha256Async(targetFile, cancellationToken);

        var arguments = new List<string> { "scan" };
        arguments.AddRange(SemgrepConfigArguments.Build(options.Value.SemgrepConfig,
            SemgrepConfigArguments.BundledRulesPath(options.Value.EnableBundledSemgrepRules)));
        arguments.AddRange(["--autofix", "--quiet", "--disable-version-check", plan.RelativePath.Replace('\\', '/')]);

        logger.LogInformation("Applying Semgrep autofix to {Path} under {Root}.", plan.RelativePath, root);

        var runResult = await processRunner.RunAsync(
            new ProcessRunRequest
            {
                ExecutablePath = executable,
                WorkingDirectory = root,
                Arguments = arguments,
                Timeout = TimeSpan.FromSeconds(options.Value.ScannerTimeoutSeconds)
            },
            cancellationToken);

        if (runResult.TimedOut)
        {
            return new FindingRemediationResult
            {
                Success = false,
                Message = "Semgrep autofix timed out.",
                BackupDirectory = backupDir
            };
        }

        if (runResult.ExitCode is not 0 and not 1)
        {
            var detail = string.IsNullOrWhiteSpace(runResult.StandardError)
                ? $"Semgrep exited with code {runResult.ExitCode}."
                : runResult.StandardError.Trim();
            return new FindingRemediationResult
            {
                Success = false,
                Message = detail,
                BackupDirectory = backupDir
            };
        }

        var hashAfter = await fileHashService.ComputeSha256Async(targetFile, cancellationToken);
        if (string.Equals(hashBefore, hashAfter, StringComparison.OrdinalIgnoreCase))
        {
            return new FindingRemediationResult
            {
                Success = false,
                Message = UnchangedAutofixMessage(plan, backupDir),
                AutofixLeftFileUnchanged = true,
                BackupDirectory = backupDir
            };
        }

        var backupPath = pathSafety.GetSafeFullPath(backupDir, plan.RelativePath);
        var recordedPreview = RemediationChangePreview.TryRecord(backupPath, targetFile);
        return new FindingRemediationResult
        {
            Success = true,
            Message = recordedPreview
                ? $"Semgrep updated '{plan.RelativePath}'. Open View changes in Fix history to see the recorded edit."
                : $"Semgrep updated '{plan.RelativePath}'. A text preview could not be recorded.",
            BackupDirectory = backupDir,
            ModifiedRelativePaths = [plan.RelativePath]
        };
    }

    private static string UnchangedAutofixMessage(FindingRemediationPlan plan, string backupDir)
    {
        var rule = string.IsNullOrWhiteSpace(plan.RuleId) ? "This rule" : plan.RuleId;
        return $"Semgrep reported an automatic fix for {rule}, but left '{plan.RelativePath}' unchanged. Review manual guidance or compare the finding with a fresh scan.\n\nBackup: {backupDir}";
    }

    private bool CheckDependencyFiles(string root,string relative,string package,string target,out string message)
    {
        if (!File.Exists(pathSafety.GetSafeFullPath(root, relative)))
        {
            message = $"The current manifest '{relative}' is missing or inaccessible. Check the file and run a fresh scan.";
            return false;
        }
        message="No dependency version change is needed. Verify the current finding.";
        var files=new List<string>{relative};
        var file=Path.GetFileName(relative);
        if(file.Equals("package.json",StringComparison.OrdinalIgnoreCase))files.Add(Path.Combine(Path.GetDirectoryName(relative)??"","package-lock.json"));
        if(file.Equals("composer.json",StringComparison.OrdinalIgnoreCase))files.Add(Path.Combine(Path.GetDirectoryName(relative)??"","composer.lock"));
        var upgrade=false;
        foreach(var path in files)
        {
            pathSafety.EnsureSafeDestination(root,path);
            var full=pathSafety.GetSafeFullPath(root,path);
            if(!File.Exists(full))continue;
            var check=DependencyUpgradeSafety.Check(path,package,target,File.ReadAllText(full));
            if (!check.Allowed)
            {
                message = $"{package} in {path}\n\n{check.Message}";
                return false;
            }
            upgrade|=check.NeedsUpgrade;
        }
        if(upgrade)message="Validated current manifest and available companion lockfile versions.";
        return upgrade;
    }

    private FindingRemediationResult ApplyDependencyBump(FindingRemediationPlan plan)
    {
        if (string.IsNullOrWhiteSpace(plan.PackageName) || string.IsNullOrWhiteSpace(plan.FixedVersion))
        {
            return new FindingRemediationResult { Success = false, Message = "Missing package or target version." };
        }

        var root = Path.GetFullPath(plan.TargetRootPath);
        pathSafety.EnsureSafeDestination(root, plan.RelativePath);
        var manifestPath = pathSafety.GetSafeFullPath(root, plan.RelativePath);
        if (!File.Exists(manifestPath))
        {
            return new FindingRemediationResult { BlockedBeforeApply = true, Message = $"The current manifest '{plan.RelativePath}' is missing or inaccessible. Check the file and run a fresh scan." };
        }

        if(!CheckDependencyFiles(root,plan.RelativePath,plan.PackageName,plan.FixedVersion,out var safetyMessage))
            return new FindingRemediationResult { BlockedBeforeApply = true, Message = safetyMessage };

        var changes = new List<(string Path, string PreviousVersion)>();
        string? backupDir = null;

        var originalManifest = File.ReadAllText(manifestPath);
        if (DependencyManifestVersionBumper.TryBump(
                plan.RelativePath,
                plan.PackageName,
                plan.FixedVersion,
                originalManifest,
                out var updatedManifest,
                out var manifestError)
            && !string.Equals(originalManifest, updatedManifest, StringComparison.Ordinal))
        {
            backupDir = BackupFile(root, plan.RelativePath, manifestPath, backupDir);
            File.WriteAllText(manifestPath, updatedManifest);
            changes.Add((plan.RelativePath, PreviousDependencyVersions(plan.RelativePath, plan.PackageName, plan.FixedVersion, originalManifest)));
            logger.LogInformation(
                "Bumped {Package} in {Manifest} to {Version}.",
                plan.PackageName,
                plan.RelativePath,
                plan.FixedVersion);
        }
        else if (manifestError is not null
                 && !manifestError.Contains("was not found", StringComparison.OrdinalIgnoreCase))
        {
            // Invalid JSON etc. — still try lockfile below for npm.
        }

        TryBumpCompanionLockFile(
            root,
            plan.RelativePath,
            plan.PackageName,
            plan.FixedVersion,
            manifestFileName: "package.json",
            lockFileName: "package-lock.json",
            changes,
            ref backupDir);

        TryBumpCompanionLockFile(
            root,
            plan.RelativePath,
            plan.PackageName,
            plan.FixedVersion,
            manifestFileName: "composer.json",
            lockFileName: "composer.lock",
            changes,
            ref backupDir);

        if (changes.Count == 0)
        {
            var detail = manifestError ?? "Files already at the target version or package not found in manifest.";
            return new FindingRemediationResult { Success = false, Message = detail };
        }

        return new FindingRemediationResult
        {
            Success = true,
            Message = $"Updated {plan.PackageName}.\n" + string.Join("\n", changes.Select(change =>
                $"{change.Path}: {change.PreviousVersion} → {plan.FixedVersion}")),
            BackupDirectory = backupDir,
            ModifiedRelativePaths = changes.Select(change => change.Path).ToArray()
        };
    }

    private static string PreviousDependencyVersions(string relativePath, string package, string targetVersion, string content)
    {
        var versions = DependencyUpgradeSafety.Versions(Path.GetFileName(relativePath), package, content)
            .Where(version => !string.Equals(version, targetVersion, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).ToArray();
        return versions.Length > 0 ? string.Join(", ", versions) : "previous version unavailable";
    }

    private void TryBumpCompanionLockFile(
        string root,
        string manifestRelativePath,
        string packageName,
        string fixedVersion,
        string manifestFileName,
        string lockFileName,
        List<(string Path, string PreviousVersion)> changes,
        ref string? backupDir)
    {
        if (!string.Equals(Path.GetFileName(manifestRelativePath), manifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var manifestDirectory = Path.GetDirectoryName(manifestRelativePath.Replace('/', Path.DirectorySeparatorChar));
        var lockRelative = string.IsNullOrEmpty(manifestDirectory)
            ? lockFileName
            : $"{manifestDirectory.Replace('\\', '/')}/{lockFileName}";

        pathSafety.EnsureSafeDestination(root, lockRelative);
        var lockFullPath = pathSafety.GetSafeFullPath(root, lockRelative);
        if (!File.Exists(lockFullPath))
        {
            return;
        }

        var originalLock = File.ReadAllText(lockFullPath);
        if (!DependencyManifestVersionBumper.TryBump(
                lockRelative,
                packageName,
                fixedVersion,
                originalLock,
                out var updatedLock,
                out _)
            || string.Equals(originalLock, updatedLock, StringComparison.Ordinal))
        {
            return;
        }

        backupDir = BackupFile(root, lockRelative, lockFullPath, backupDir);
        File.WriteAllText(lockFullPath, updatedLock);
        changes.Add((lockRelative, PreviousDependencyVersions(lockRelative, packageName, fixedVersion, originalLock)));
        logger.LogInformation(
            "Bumped {Package} in {LockFile} to {Version}.",
            packageName,
            lockRelative,
            fixedVersion);
    }

    private string BackupFile(string root, string relativePath, string fullPath, string? existingBackupRoot = null)
    {
        var backupRoot = existingBackupRoot ?? Path.Combine(options.Value.DataDirectory, "RemediationBackups", Guid.NewGuid().ToString("N"));
        var backupPath = Path.Combine(backupRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var backupDirectory = Path.GetDirectoryName(backupPath);
        if (!string.IsNullOrEmpty(backupDirectory))
        {
            Directory.CreateDirectory(backupDirectory);
        }

        File.Copy(fullPath, backupPath, overwrite: true);
        logger.LogInformation("Remediation backup: {BackupPath} (root {Root}).", backupPath, root);
        return backupRoot;
    }

    private static bool IsSemgrepAutofixCandidate(Domain.Entities.VulnerabilityFinding finding)
    {
        if (!string.Equals(finding.Scanner, "Semgrep", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (DependencyManifestPaths.IsEditableManifest(finding.RelativePath))
        {
            return false;
        }

        var ext = Path.GetExtension(finding.RelativePath);
        return SemgrepFixExtensions.Contains(ext) && SemgrepFixAvailability.FromRawResult(finding.RawResultJson) == true;
    }

    private static bool IsDependencyBumpCandidate(Domain.Entities.VulnerabilityFinding finding)
    {
        if (!DependencyManifestPaths.IsDependencyScanner(finding.Scanner))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(finding.PackageName))
        {
            return false;
        }

        return DependencyManifestPaths.IsEditableManifest(finding.RelativePath);
    }

    private static string? ResolveFixedVersion(Domain.Entities.VulnerabilityFinding finding)
    {
        if (!string.IsNullOrWhiteSpace(finding.FixedVersion))
        {
            return finding.FixedVersion.Trim();
        }

        return DependencyUpgradeVersionHints.TryExtractFromText(finding.Description)
            ?? DependencyUpgradeVersionHints.TryExtractFromText(finding.Recommendation)
            ?? DependencyUpgradeVersionHints.TryExtractFromText(finding.RawResultJson);
    }

    private async Task<Domain.Entities.VulnerabilityFinding?> LoadFindingAsync(
        Guid findingId,
        CancellationToken cancellationToken)
    {
        return await dbContext.VulnerabilityFindings
            .Include(f => f.Scan!)
            .ThenInclude(s => s.MonitoredTarget)
            .FirstOrDefaultAsync(f => f.Id == findingId, cancellationToken);
    }
}

