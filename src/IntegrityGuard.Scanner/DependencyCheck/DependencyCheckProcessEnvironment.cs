using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;

namespace IntegrityGuard.Scanner.DependencyCheck;

internal static class DependencyCheckProcessEnvironment
{
    public const string NvdApiKeyVariableName = DependencyCheckNvdApiKeyStatus.EnvironmentVariableName;

    public static IReadOnlyDictionary<string, string>? Build(
        IntegrityGuardOptions options,
        IDependencyCheckNvdApiKeyProvider nvdApiKeyProvider)
    {
        Dictionary<string, string>? environment = null;

        var javaHome = JavaRuntimeResolver.GetJavaHomeDirectory();
        if (!string.IsNullOrWhiteSpace(javaHome))
        {
            environment = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["JAVA_HOME"] = javaHome
            };
        }

        var nvdKey = nvdApiKeyProvider.ResolveApiKey();
        if (!string.IsNullOrWhiteSpace(nvdKey))
        {
            environment ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            environment[NvdApiKeyVariableName] = nvdKey;
        }

        return environment;
    }
}
