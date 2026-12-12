using System.Diagnostics;

namespace IntegrityGuard.Desktop.Help;

/// <summary>
/// Opens the user guide in the default browser as rendered HTML. Shared by the in-app
/// Help button and the Start-menu shortcut (via <c>--open-user-guide</c>) so there is a
/// single code path and no dependency on a Markdown file association.
/// </summary>
public static class UserGuideLauncher
{
    public static bool TryOpen(out string error)
    {
        error = string.Empty;
        try
        {
            // Preferred: rendered HTML opens in any browser.
            var html = UserGuideHtml.EnsureHtml();
            if (html is not null)
            {
                OpenWithShell(html);
                return true;
            }

            // Fallback: hand the raw guide to the OS if HTML could not be produced.
            var source = UserGuideLocator.Find();
            if (source is not null)
            {
                OpenWithShell(source);
                return true;
            }

            error = "The user guide was not found with this installation.";
            return false;
        }
        catch (Exception ex)
        {
            error = "The user guide could not be opened. " + ex.Message;
            return false;
        }
    }

    private static void OpenWithShell(string path) =>
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
}
