namespace IntegrityGuard.Desktop.Services;

public interface IExternalUriLauncherService
{
    /// <summary>Opens an HTTPS URL in the default browser.</summary>
    void OpenHttpsUri(string uri);
}
