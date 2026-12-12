using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.DependencyCheck;

public sealed class DependencyCheckNvdApiKeyProvider(
    IOptions<IntegrityGuardOptions> options,
    ISecurityUserSettingsStore userSettingsStore) : IDependencyCheckNvdApiKeyProvider
{
    public string? ResolveApiKey()
    {
        var fromStore = userSettingsStore.GetDependencyCheckNvdApiKey();
        if (!string.IsNullOrWhiteSpace(fromStore))
        {
            return fromStore.Trim();
        }

        if (!string.IsNullOrWhiteSpace(options.Value.DependencyCheckNvdApiKey))
        {
            return options.Value.DependencyCheckNvdApiKey.Trim();
        }

        var fromEnv = Environment.GetEnvironmentVariable(DependencyCheckNvdApiKeyStatus.EnvironmentVariableName);
        return string.IsNullOrWhiteSpace(fromEnv) ? null : fromEnv.Trim();
    }

    public bool IsConfigured() => !string.IsNullOrWhiteSpace(ResolveApiKey());
}
