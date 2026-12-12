using System.Reflection;

namespace IntegrityGuard.Desktop.Helpers;

public static class AppVersionInfo
{
    private static readonly Assembly DesktopAssembly = typeof(AppVersionInfo).Assembly;

    /// <summary>Version shown in Help → About; matches <c>Version</c> / installer <c>-p:Version</c>.</summary>
    public static string DisplayVersion { get; } = ResolveDisplayVersion();

    public static string ProductName { get; } = "IntegrityGuard";

    private static string ResolveDisplayVersion()
    {
        var informational = DesktopAssembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus >= 0 ? informational[..plus] : informational.Trim();
        }

        var version = DesktopAssembly.GetName().Version;
        return version is null ? "Unknown" : $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
