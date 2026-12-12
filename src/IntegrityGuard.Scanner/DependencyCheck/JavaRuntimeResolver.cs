namespace IntegrityGuard.Scanner.DependencyCheck;

public static class JavaRuntimeResolver
{
    public static bool IsJavaAvailable(out string? detailMessage) =>
        TryResolveJavaHome(out detailMessage);

    public static bool TryResolveJavaHome(out string? detailMessage)
    {
        if (TryFindJavaExecutable(out var javaExe))
        {
            detailMessage = null;
            return true;
        }

        detailMessage =
            "Java (JRE/JDK) was not found. Install OpenJDK, set JAVA_HOME or add java to PATH, then restart IntegrityGuard.";
        return false;
    }

    public static string? GetJavaHomeDirectory()
    {
        if (!TryFindJavaExecutable(out var javaExe))
        {
            return null;
        }

        var binDirectory = Path.GetDirectoryName(javaExe);
        return string.IsNullOrWhiteSpace(binDirectory)
            ? null
            : Path.GetDirectoryName(binDirectory);
    }

    private static bool TryFindJavaExecutable(out string javaExecutablePath)
    {
        var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrWhiteSpace(javaHome))
        {
            var javaExe = Path.Combine(javaHome.Trim(), "bin", OperatingSystem.IsWindows() ? "java.exe" : "java");
            if (File.Exists(javaExe))
            {
                javaExecutablePath = javaExe;
                return true;
            }
        }

        foreach (var pathVariable in GetDistinctPathBlocks())
        {
            foreach (var segment in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = segment.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                var candidate = Path.Combine(trimmed, OperatingSystem.IsWindows() ? "java.exe" : "java");
                if (File.Exists(candidate))
                {
                    javaExecutablePath = candidate;
                    return true;
                }
            }
        }

        if (OperatingSystem.IsWindows())
        {
            foreach (var directory in GetCommonWindowsJavaDirectories())
            {
                var javaExe = Path.Combine(directory, "bin", "java.exe");
                if (File.Exists(javaExe))
                {
                    javaExecutablePath = javaExe;
                    return true;
                }
            }
        }

        javaExecutablePath = string.Empty;
        return false;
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

    private static IEnumerable<string> GetCommonWindowsJavaDirectories()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        foreach (var directory in new[]
                 {
                     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IntegrityGuard", "Tools", "OpenJDK"),
                     Path.Combine(localAppData, "IntegrityGuard", "Tools", "OpenJDK"),
                     Path.Combine(localAppData, "IntegrityGuard", "Tools", "Java")
                 })
        {
            if (Directory.Exists(directory))
            {
                yield return directory;
            }
        }

        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (!Directory.Exists(programFiles))
        {
            yield break;
        }

        foreach (var directory in Directory.EnumerateDirectories(programFiles, "jdk*", SearchOption.TopDirectoryOnly))
        {
            yield return directory;
        }

        var microsoftDir = Path.Combine(programFiles, "Microsoft");
        if (Directory.Exists(microsoftDir))
        {
            foreach (var directory in Directory.EnumerateDirectories(microsoftDir, "jdk*", SearchOption.TopDirectoryOnly))
            {
                yield return directory;
            }
        }
    }
}
