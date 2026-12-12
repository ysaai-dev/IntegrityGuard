using IntegrityGuard.Application.Security;

namespace IntegrityGuard.Desktop.Services;

public sealed class SecurityScannerInstallLinkService(IExternalUriLauncherService uriLauncher)
    : ISecurityScannerInstallLinkService
{
    public void OpenInstallPageForScanner(string scannerName)
    {
        var url = SecurityScannerInstallLinks.TryGetInstallUrl(scannerName)
                  ?? throw new InvalidOperationException($"No install link is configured for '{scannerName}'.");

        uriLauncher.OpenHttpsUri(url);
    }

    public void OpenUri(string httpsUri) => uriLauncher.OpenHttpsUri(httpsUri);
}
