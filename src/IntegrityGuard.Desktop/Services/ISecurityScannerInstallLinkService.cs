namespace IntegrityGuard.Desktop.Services;

public interface ISecurityScannerInstallLinkService
{
    void OpenInstallPageForScanner(string scannerName);

    void OpenUri(string httpsUri);
}
