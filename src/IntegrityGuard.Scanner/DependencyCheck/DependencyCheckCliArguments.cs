using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;

namespace IntegrityGuard.Scanner.DependencyCheck;

internal static class DependencyCheckCliArguments
{
    public static string GetDataDirectory(IntegrityGuardOptions options) =>
        string.IsNullOrWhiteSpace(options.DependencyCheckDataDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "DependencyCheckData")
            : Path.GetFullPath(options.DependencyCheckDataDirectory.Trim());

    public static void AppendSharedOptions(
        List<string> args,
        IntegrityGuardOptions options,
        IDependencyCheckNvdApiKeyProvider nvdApiKeyProvider)
    {
        args.Add("--data");
        args.Add(GetDataDirectory(options));

        var nvdKey = nvdApiKeyProvider.ResolveApiKey();
        if (!string.IsNullOrWhiteSpace(nvdKey))
        {
            args.Add("--nvdApiKey");
            args.Add(nvdKey);
        }
    }
}
