using IntegrityGuard.Application.Options;

namespace IntegrityGuard.Application.Security;

/// <summary>Non-secret scanner defaults shared with the child development Agent.</summary>
public static class AgentScannerConfiguration
{
    public static IReadOnlyDictionary<string, string> Create(IntegrityGuardOptions options) => new Dictionary<string, string>
    {
        [nameof(options.EnableSecurityScans)] = options.EnableSecurityScans.ToString(),
        [nameof(options.EnableSemgrepScanner)] = options.EnableSemgrepScanner.ToString(),
        [nameof(options.SemgrepConfig)] = options.SemgrepConfig,
        [nameof(options.SemgrepExecutablePath)] = options.SemgrepExecutablePath ?? "",
        [nameof(options.EnableBundledSemgrepRules)] = options.EnableBundledSemgrepRules.ToString(),
        [nameof(options.EnableTrivyScanner)] = options.EnableTrivyScanner.ToString(),
        [nameof(options.TrivyScanners)] = options.TrivyScanners,
        [nameof(options.TrivyExecutablePath)] = options.TrivyExecutablePath ?? "",
        [nameof(options.EnableDependencyCheckScanner)] = options.EnableDependencyCheckScanner.ToString(),
        [nameof(options.DependencyCheckExecutablePath)] = options.DependencyCheckExecutablePath ?? "",
        [nameof(options.DependencyCheckDataDirectory)] = options.DependencyCheckDataDirectory ?? "",
        [nameof(options.DependencyCheckSkipDatabaseUpdate)] = options.DependencyCheckSkipDatabaseUpdate.ToString(),
        [nameof(options.EnableMaliciousContentScanner)] = options.EnableMaliciousContentScanner.ToString(),
        [nameof(options.ScannerTimeoutSeconds)] = options.ScannerTimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)
    };
}
