using System.Diagnostics;

namespace IntegrityGuard.Desktop.Services;

public sealed class ExternalUriLauncherService : IExternalUriLauncherService
{
    public void OpenHttpsUri(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed)
            || parsed.Scheme is not "https")
        {
            throw new InvalidOperationException("Only HTTPS links can be opened.");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = parsed.AbsoluteUri,
            UseShellExecute = true
        });
    }
}
