using System.IO;

namespace IntegrityGuard.Desktop.Services;

public static class UserFacingErrors
{
    public static string Format(Exception ex)
    {
        return ex switch
        {
            OperationCanceledException => "The operation was canceled.",
            UnauthorizedAccessException =>
                "Access was denied. Check folder permissions or run with an account that can read and write the monitored paths.",
            InvalidOperationException or ArgumentException => ex.Message,
            IOException => ex.Message,
            _ => $"{ex.Message}{Environment.NewLine}{Environment.NewLine}See logs under %ProgramData%\\IntegrityGuard\\Logs."
        };
    }
}
