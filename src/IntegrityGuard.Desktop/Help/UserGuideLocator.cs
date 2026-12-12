using System.IO;

namespace IntegrityGuard.Desktop.Help;

public static class UserGuideLocator
{
    public static string? Find()
    {
        var besideApp = Path.Combine(AppContext.BaseDirectory, "docs", "USER_GUIDE.md");
        if (File.Exists(besideApp))
        {
            return besideApp;
        }

        var installRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "docs", "USER_GUIDE.md"));
        return File.Exists(installRoot) ? installRoot : null;
    }
}
