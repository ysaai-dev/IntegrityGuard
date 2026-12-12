namespace IntegrityGuard.Desktop.Services;

internal static class UserDialogSummary
{
    public static string TruncateForDialog(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "The operation failed.";
        }

        var text = message.Trim();
        var stackIndex = text.IndexOf("org.owasp", StringComparison.OrdinalIgnoreCase);
        if (stackIndex > 0)
        {
            text = text[..stackIndex].Trim();
        }

        if (text.Length > 600)
        {
            text = text[..600] + "…";
        }

        return text;
    }
}
