namespace IntegrityGuard.Application.Options;

public sealed class IntegrityGuardOptions
{
    public const string SectionName = "IntegrityGuard";

    public string DataDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "IntegrityGuard");

    public long MaxDiffFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int ScannerTimeoutSeconds { get; set; } = 600;
    public int MaxHashConcurrency { get; set; } = 4;
    public bool EnableDefaultExclusions { get; set; } = true;
    public bool EnableSecurityScans { get; set; } = true;
    public bool EnableSemgrepScanner { get; set; } = true;

    /// <summary>
    /// Optional full path to semgrep.exe. When empty, PATH is searched.
    /// </summary>
    public string? SemgrepExecutablePath { get; set; }

    /// <summary>
    /// Semgrep --config value (e.g. auto, p/default, or path to rules).
    /// </summary>
    public string SemgrepConfig { get; set; } = string.Empty;

    /// <summary>Adds IntegrityGuard's bundled Semgrep rules (XSS, open redirect, zip slip, weak seeds, config secrets).</summary>
    public bool EnableBundledSemgrepRules { get; set; } = true;

    public bool EnableTrivyScanner { get; set; } = true;

    /// <summary>Built-in offline check that flags whole files which look planted (web shells, droppers, loaders).</summary>
    public bool EnableMaliciousContentScanner { get; set; } = true;

    /// <summary>
    /// Optional full path to trivy.exe. When empty, PATH is searched.
    /// </summary>
    public string? TrivyExecutablePath { get; set; }

    /// <summary>
    /// Trivy --scanners value for filesystem scans: dependencies, secrets and misconfigurations by default.
    /// </summary>
    public string TrivyScanners { get; set; } = DefaultTrivyScanners;

    public const string DefaultTrivyScanners = "vuln,secret,misconfig";

    /// <summary>
    /// Minimum hours between automatic <c>trivy db update</c> runs (manual refresh bypasses when forced).
    /// </summary>
    public int TrivyDatabaseUpdateMinIntervalHours { get; set; } = 24;

    /// <summary>Timeout for <c>trivy db update</c> (seconds).</summary>
    public int TrivyDatabaseUpdateTimeoutSeconds { get; set; } = 600;

    public bool EnableDependencyCheckScanner { get; set; }

    /// <summary>
    /// Optional full path to dependency-check.bat (or .cmd / .exe). When empty, PATH is searched.
    /// </summary>
    public string? DependencyCheckExecutablePath { get; set; }

    /// <summary>
    /// When true, passes --noupdate on scans (recommended; seed NVD via Settings or --updateonly service).
    /// </summary>
    public bool DependencyCheckSkipDatabaseUpdate { get; set; } = true;

    /// <summary>
    /// Optional NVD/data directory (--data). When empty, Dependency-Check uses its default data location.
    /// </summary>
    public string? DependencyCheckDataDirectory { get; set; }

    /// <summary>Minimum hours between automatic <c>dependency-check --updateonly</c> runs.</summary>
    public int DependencyCheckDatabaseUpdateMinIntervalHours { get; set; } = 168;

    /// <summary>Timeout for <c>dependency-check --updateonly</c> (seconds; updates can be slow).</summary>
    public int DependencyCheckDatabaseUpdateTimeoutSeconds { get; set; } = 3600;

    /// <summary>
    /// Optional NIST NVD API key for Dependency-Check. Prefer the <c>NVD_API_KEY</c> environment variable
    /// so the key is not stored in config files.
    /// </summary>
    public string? DependencyCheckNvdApiKey { get; set; }

    /// <summary>
    /// Desktop and the Agent set this so an expired license past the grace period blocks new folders,
    /// new baselines, and new Agent jobs. Tests leave it false and do not read a developer license file.
    /// </summary>
    public bool EnforceLicenseWorkGate { get; set; }

    /// <summary>Test-only license file path. Production leaves this empty and uses the Windows user license file.</summary>
    public string? LicenseWorkUserPath { get; set; }

    /// <summary>Test-only shared license file path. Production leaves this empty and uses the ProgramData copy.</summary>
    public string? LicenseWorkSharedPath { get; set; }

    /// <summary>
    /// The Agent reads the ProgramData copy because LocalSystem cannot see the signed-in user's license file.
    /// Desktop reads that user's own file. A missing file on the chosen path means no license and stays allowed.
    /// </summary>
    public bool LicenseWorkReadSharedCopy { get; set; }

    public string DatabaseDirectory => Path.Combine(DataDirectory, "Database");
    public string BaselinesDirectory => Path.Combine(DataDirectory, "Baselines");
    public string RestoreBackupsDirectory => Path.Combine(DataDirectory, "RestoreBackups");
    public string ReportsDirectory => Path.Combine(DataDirectory, "Reports");
    public string LogsDirectory => Path.Combine(DataDirectory, "Logs");
    public string TempDirectory => Path.Combine(DataDirectory, "Temp");

    public string DatabasePath => Path.Combine(DatabaseDirectory, "integrityguard.db");
}
