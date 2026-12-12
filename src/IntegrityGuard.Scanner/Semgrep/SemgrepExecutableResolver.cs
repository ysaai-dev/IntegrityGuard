using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Semgrep;

public sealed class SemgrepExecutableResolver(IOptions<IntegrityGuardOptions> options)
{
    private static readonly string[] ExecutableNames = ["semgrep.exe", "semgrep.cmd", "semgrep"];

    public string? ResolveExecutablePath()
    {
        var configured = options.Value.SemgrepExecutablePath;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var full = Path.GetFullPath(configured.Trim());
            return File.Exists(full) ? full : null;
        }

        if (OperatingSystem.IsWindows())
        {
            var shared = FindExecutableInDirectory(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IntegrityGuard", "Tools", "Semgrep", "Scripts"));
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
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        var directories =
            new[]
            {
                Path.Combine(localAppData, "IntegrityGuard", "Tools", "Semgrep", "Scripts"),
                Path.Combine(localAppData, "uv", "tools"),
                Path.Combine(localAppData, "Programs", "Python"),
                Path.Combine(userProfile, "AppData", "Local", "Programs", "Python"),
                Path.Combine(localAppData, "pipx", "venvs", "semgrep", "Scripts"),
                Path.Combine(userProfile, ".local", "bin"),
                Path.Combine(localAppData, "Microsoft", "WinGet", "Links")
            };

        foreach (var directory in directories.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(directory))
            {
                continue;
            }

            if (directory.EndsWith("Python", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var scriptsDir in Directory.EnumerateDirectories(directory, "Python*", SearchOption.TopDirectoryOnly)
                             .Select(d => Path.Combine(d, "Scripts")))
                {
                    var found = FindExecutableInDirectory(scriptsDir);
                    if (found is not null)
                    {
                        return found;
                    }
                }

                continue;
            }

            if (directory.EndsWith($"{Path.DirectorySeparatorChar}uv{Path.DirectorySeparatorChar}tools", StringComparison.OrdinalIgnoreCase)
                || directory.EndsWith(@"\uv\tools", StringComparison.OrdinalIgnoreCase))
            {
                var nested = FindExecutableInDirectoryTree(directory);
                if (nested is not null)
                {
                    return nested;
                }

                continue;
            }

            var direct = FindExecutableInDirectory(directory);
            if (direct is not null)
            {
                return direct;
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

    private static string? FindExecutableInDirectoryTree(string rootDirectory)
    {
        if (!Directory.Exists(rootDirectory))
        {
            return null;
        }

        foreach (var fileName in ExecutableNames)
        {
            foreach (var match in Directory.EnumerateFiles(rootDirectory, fileName, SearchOption.AllDirectories))
            {
                return Path.GetFullPath(match);
            }
        }

        return null;
    }
}
