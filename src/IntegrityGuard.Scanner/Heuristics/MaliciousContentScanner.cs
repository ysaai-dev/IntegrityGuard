using System.Text.Json;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Heuristics;

/// <summary>
/// Built-in, offline check that reports whole files which look planted (web shells, reverse shells, droppers,
/// obfuscated loaders, antivirus test files). External scanners report individual risky calls in such files, so
/// without this the user is offered line fixes for code that should be contained instead.
/// </summary>
public sealed class MaliciousContentScanner(IOptions<IntegrityGuardOptions> options, ILogger<MaliciousContentScanner> logger) : ISecurityScanner
{
    public const string ScannerName = "Malicious content";
    public const string RulePrefix = "integrityguard.malicious-content.";

    private static readonly HashSet<string> SkippedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".svn", ".hg", "node_modules", "bower_components", "vendor", "packages", "bin", "obj", ".venv", "venv", "__pycache__"
    };

    public string Name => ScannerName;

    public Task<ScannerAvailability> DetectAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new ScannerAvailability
        {
            Name = Name,
            IsInstalled = options.Value.EnableMaliciousContentScanner,
            Version = "built-in",
            StatusMessage = options.Value.EnableMaliciousContentScanner
                ? "Built-in check for planted files (web shells, reverse shells, droppers, obfuscated loaders)."
                : "Set IntegrityGuard:EnableMaliciousContentScanner to true to check for planted files."
        });

    public Task<SecurityScanResult> ScanAsync(SecurityScanContext context, CancellationToken cancellationToken = default) =>
        Task.Run(() => Scan(context, cancellationToken), cancellationToken);

    private SecurityScanResult Scan(SecurityScanContext context, CancellationToken cancellationToken)
    {
        if (!options.Value.EnableMaliciousContentScanner)
            return new SecurityScanResult { ScannerName = Name, Success = false, ErrorMessage = "Malicious content check is disabled in configuration." };
        var root = Path.GetFullPath(context.TargetRootPath);
        if (!Directory.Exists(root))
            return new SecurityScanResult { ScannerName = Name, Success = false, ErrorMessage = $"Target folder does not exist: {root}" };

        var findings = new List<NormalizedFinding>();
        foreach (var file in EnumerateFiles(root, cancellationToken))
        {
            string text;
            try
            {
                if (new FileInfo(file).Length > MaliciousContentHeuristics.MaxFileBytes) continue;
                text = File.ReadAllText(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogDebug(ex, "Malicious content check skipped unreadable file {Path}.", file);
                continue;
            }

            var signals = MaliciousContentHeuristics.Inspect(text);
            if (signals.Count > 0)
                findings.Add(ToFinding(Path.GetRelativePath(root, file).Replace('\\', '/'), signals));
        }

        return new SecurityScanResult { ScannerName = Name, Success = true, Findings = findings };
    }

    private static IEnumerable<string> EnumerateFiles(string root, CancellationToken cancellationToken)
    {
        var pending = new Stack<string>([root]);
        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = pending.Pop();
            string[] files, children;
            try
            {
                files = Directory.GetFiles(directory);
                children = Directory.GetDirectories(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var child in children)
                if (!SkippedDirectories.Contains(Path.GetFileName(child))
                    && !new DirectoryInfo(child).Attributes.HasFlag(FileAttributes.ReparsePoint))
                    pending.Push(child);
            foreach (var file in files) yield return file;
        }
    }

    internal static NormalizedFinding ToFinding(string relativePath, IReadOnlyList<MaliciousContentSignal> signals)
    {
        var primary = signals[0];
        var evidence = string.Join("; ", signals.Select(s => $"{s.Description} (line {s.Line})"));
        var message = $"This file looks planted rather than merely vulnerable: {evidence}.";
        var raw = JsonSerializer.Serialize(new
        {
            check_id = RulePrefix + primary.Id,
            path = relativePath,
            start = new { line = primary.Line },
            end = new { line = primary.Line },
            extra = new
            {
                message,
                metadata = new { cwe = new[] { "CWE-506: Embedded Malicious Code" }, vulnerability_class = new[] { "Malicious code" } },
                signals = signals.Select(s => new { s.Id, s.Description, s.Line, s.Strong })
            }
        });
        return new NormalizedFinding
        {
            RuleId = RulePrefix + primary.Id,
            Title = "Likely malicious file: " + primary.Description,
            Description = message,
            Severity = Severity.Critical,
            RelativePath = relativePath,
            LineNumber = primary.Line,
            Cwe = "CWE-506",
            Recommendation = MaliciousCodeIndicator.HandlingText,
            RawResultJson = raw
        };
    }
}
