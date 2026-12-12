using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.DependencyCheck;

public sealed class DependencyCheckExecutableResolver(IOptions<IntegrityGuardOptions> options)
{
    private static readonly string[] ExecutableNames =
    [
        "dependency-check.bat",
        "dependency-check.cmd",
        "dependency-check.exe",
        "dependency-check"
    ];

    public string? ResolveExecutablePath()
    {
        var configured = options.Value.DependencyCheckExecutablePath;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var full = Path.GetFullPath(configured.Trim());
            return File.Exists(full) ? full : null;
        }

        if (OperatingSystem.IsWindows())
        {
            var shared = FindExecutableInDirectory(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IntegrityGuard", "Tools", "DependencyCheck", "bin"));
            if (shared is not null) return shared;
        }

        foreach (var pathVariable in GetDistinctPathBlocks())
        {
            var fromPath = FindInPath(pathVariable);
            if (fromPath is not null)
            {
                return fromPath;
            }
        }

        if (OperatingSystem.IsWindows())
        {
            return FindInCommonWindowsInstallLocations();
        }

        return null;
    }

    private static IEnumerable<string> GetDistinctPathBlocks()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in new[]
                 {
                     EnvironmentVariableTarget.Process,
                     EnvironmentVariableTarget.User,
                     EnvironmentVariableTarget.Machine
                 })
        {
            var block = Environment.GetEnvironmentVariable("PATH", target);
            if (string.IsNullOrWhiteSpace(block) || !seen.Add(block))
            {
                continue;
            }

            yield return block;
        }
    }

    private static string? FindInPath(string pathVariable)
    {
        foreach (var segment in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = segment.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            foreach (var fileName in ExecutableNames)
            {
                var candidate = Path.Combine(trimmed, fileName);
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
            }
        }

        return null;
    }

    private static string? FindInCommonWindowsInstallLocations()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        foreach (var directory in new[]
                 {
                     Path.Combine(localAppData, "IntegrityGuard", "Tools", "DependencyCheck", "bin"),
                     Path.Combine(programFiles, "OWASP", "Dependency-Check", "bin"),
                     Path.Combine(programFilesX86, "OWASP", "Dependency-Check", "bin"),
                     Path.Combine(programFiles, "dependency-check", "bin"),
                     @"C:\ProgramData\chocolatey\bin"
                 })
        {
            var found = FindExecutableInDirectory(directory);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static string? FindExecutableInDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return null;
        }

        foreach (var fileName in ExecutableNames)
        {
            var candidate = Path.Combine(directory, fileName);
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        return null;
    }
}
