namespace IntegrityGuard.Scanner.Semgrep;

/// <summary>Builds Semgrep rule-source and file-selection arguments shared by scans and autofix.</summary>
public static class SemgrepConfigArguments
{
    public const string Default = "auto";
    public const string BundledRulesFileName = "integrityguard.semgrep.yml";

    /// <summary>Semgrep's experimental switch that stops its built-in ignore list (which skips tests/ and similar folders).</summary>
    public const string IgnoreDefaultExclusionsFlag = "--x-ignore-semgrepignore-files";

    private static readonly string[] DependencyFolders =
        ["node_modules", "bower_components", "vendor", ".git", ".svn", ".hg", "bin", "obj", ".venv", "venv", "__pycache__", ".tox", ".npm", ".yarn"];

    public static IReadOnlyList<string> Sources(string? configured)
    {
        var sources = (configured ?? "")
            .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return sources;
    }

    public static string? BundledRulesPath(bool enabled, string? baseDirectory = null)
    {
        if (!enabled) return null;
        var path = Path.Combine(baseDirectory ?? AppContext.BaseDirectory, "Rules", BundledRulesFileName);
        return File.Exists(path) ? path : null;
    }

    public static IEnumerable<string> Build(string? configured, string? bundledRulesPath = null)
    {
        var sources = Sources(configured).Append(bundledRulesPath).OfType<string>();
        return sources.DefaultIfEmpty(Default).SelectMany(source => new[] { "--config", source });
    }

    public static string Describe(string? configured, string? bundledRulesPath = null)
    {
        var sources = Sources(configured);
        if (sources.Count == 0) return bundledRulesPath is null ? Default : "IntegrityGuard bundled rules";
        return string.Join(", ", sources) + (bundledRulesPath is null ? "" : " + IntegrityGuard rules");
    }

    /// <summary>
    /// Scan everything on disk except dependency folders: git-ignored upload folders and tests/ are where planted or
    /// forgotten code lives. A project's own .semgrepignore is respected.
    /// </summary>
    public static IReadOnlyList<string> FileSelection(string targetRoot, bool allowExperimentalFlag)
    {
        var arguments = new List<string> { "--no-git-ignore" };
        if (allowExperimentalFlag && !File.Exists(Path.Combine(targetRoot, ".semgrepignore")))
            arguments.Add(IgnoreDefaultExclusionsFlag);
        foreach (var folder in DependencyFolders) arguments.AddRange(["--exclude", folder]);
        return arguments;
    }

    public static bool RejectedExperimentalFlag(string? standardError) =>
        standardError?.Contains(IgnoreDefaultExclusionsFlag["--".Length..], StringComparison.OrdinalIgnoreCase) == true
        && (standardError.Contains("no such option", StringComparison.OrdinalIgnoreCase)
            || standardError.Contains("unrecognized", StringComparison.OrdinalIgnoreCase)
            || standardError.Contains("unknown option", StringComparison.OrdinalIgnoreCase));
}
