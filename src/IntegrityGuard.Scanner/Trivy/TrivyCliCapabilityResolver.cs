using System.Text.RegularExpressions;
using IntegrityGuard.Scanner.Abstractions;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Scanner.Trivy;

public sealed partial class TrivyCliCapabilityResolver(
    IScannerProcessRunner processRunner,
    ILogger<TrivyCliCapabilityResolver> logger)
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);
    private readonly object _cacheLock = new();
    private CacheEntry? _cache;

    public async Task<TrivyCliCapabilities> ResolveAsync(string executablePath, CancellationToken cancellationToken = default)
    {
        lock (_cacheLock)
        {
            if (_cache is not null &&
                _cache.ExecutablePath.Equals(executablePath, StringComparison.OrdinalIgnoreCase) &&
                _cache.ExpiresUtc > DateTime.UtcNow)
            {
                return _cache.Capabilities;
            }
        }

        var helpText = await ReadHelpTextAsync(executablePath, ["--help"], cancellationToken);
        if (!helpText.Contains("--download-db-only", StringComparison.Ordinal)
            && HasTopLevelCommand(helpText.Replace("\r\n", "\n"), "image"))
        {
            var imageHelp = await ReadHelpTextAsync(executablePath, ["image", "--help"], cancellationToken);
            helpText = $"{helpText}\n{imageHelp}";
        }

        var capabilities = ParseCapabilities(executablePath, helpText);

        lock (_cacheLock)
        {
            _cache = new CacheEntry(executablePath, capabilities, DateTime.UtcNow.AddMinutes(30));
        }

        logger.LogDebug(
            "Trivy CLI profile for {Executable}: fs={Fs}, dbUpdate={Mode}",
            executablePath,
            capabilities.FilesystemSubcommand,
            capabilities.DatabaseUpdateMode);

        return capabilities;
    }

    internal static TrivyCliCapabilities ParseCapabilities(string executablePath, string helpText)
    {
        var normalized = helpText.Replace("\r\n", "\n");

        var filesystemSubcommand =
            HasTopLevelCommand(normalized, "fs") ? "fs"
            : HasTopLevelCommand(normalized, "filesystem") ? "filesystem"
            : "fs";

        var databaseUpdateMode = TrivyDatabaseUpdateMode.None;
        if (HasTopLevelCommand(normalized, "db"))
        {
            databaseUpdateMode = TrivyDatabaseUpdateMode.DbUpdateSubcommand;
        }
        else if (normalized.Contains("--download-db-only", StringComparison.Ordinal)
                 || HasTopLevelCommand(normalized, "image"))
        {
            // Older CLIs omit --download-db-only from root help but still support it on `trivy image`.
            databaseUpdateMode = TrivyDatabaseUpdateMode.ImageDownloadDbOnly;
        }

        return new TrivyCliCapabilities
        {
            ExecutablePath = executablePath,
            FilesystemSubcommand = filesystemSubcommand,
            DatabaseUpdateMode = databaseUpdateMode
        };
    }

    private static bool HasTopLevelCommand(string helpText, string command)
    {
        foreach (Match match in CommandLineRegex().Matches(helpText))
        {
            if (string.Equals(match.Groups[1].Value, command, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<string> ReadHelpTextAsync(
        string executablePath,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(
            new ProcessRunRequest
            {
                ExecutablePath = executablePath,
                Arguments = arguments,
                Timeout = ProbeTimeout
            },
            cancellationToken);

        return $"{result.StandardOutput}\n{result.StandardError}";
    }

    private sealed record CacheEntry(string ExecutablePath, TrivyCliCapabilities Capabilities, DateTime ExpiresUtc);

    [GeneratedRegex(@"(?m)^\s{2,}([a-z][a-z0-9-]*)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex CommandLineRegex();
}
