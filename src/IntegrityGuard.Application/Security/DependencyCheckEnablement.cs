using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;

namespace IntegrityGuard.Application.Security;

public static class DependencyCheckEnablement
{
    public static bool IsEnabledForScans(IntegrityGuardOptions options, ISecurityUserSettingsStore userSettings) =>
        userSettings.GetEnableDependencyCheckScanner() ?? options.EnableDependencyCheckScanner;
}
