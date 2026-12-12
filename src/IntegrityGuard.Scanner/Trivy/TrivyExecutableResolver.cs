using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Trivy;

public sealed class TrivyExecutableResolver(IOptions<IntegrityGuardOptions> options)
{
    private static readonly string[] ExecutableNames = ["trivy.exe", "trivy"];

    public string? ResolveExecutablePath()
    {
        var configured = options.Value.TrivyExecutablePath;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var full = Path.GetFullPath(configured.Trim());
            return File.Exists(full) ? full : null;
        }

        // Prefer the protected shared installation so Desktop and LocalSystem use the same tool.
        if (OperatingSystem.IsWindows())
        {
            var shared = FindExecutableInDirectory(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Trivy"));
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

        var commonAppData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        foreach (var directory in new[]
                 {
                     Path.Combine(localAppData, "IntegrityGuard", "Tools", "Trivy"),
                     Path.Combine(commonAppData, "IntegrityGuard", "Tools", "Trivy"),
                     Path.Combine(programFiles, "Trivy"),
                     Path.Combine(localAppData, "Programs", "Trivy"),
                     @"C:\ProgramData\chocolatey\bin",
                     Path.Combine(localAppData, "Microsoft", "WinGet", "Links")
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
