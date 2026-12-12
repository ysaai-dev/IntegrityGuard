namespace IntegrityGuard.Application.Services;

/// <summary>
/// Extensions that must not be opened via the shell (Open file), because Windows may execute them.
/// </summary>
public static class ShellLaunchBlockedFilePolicy
{
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe",
        ".com",
        ".scr",
        ".pif",
        ".msi",
        ".msp",
        ".bat",
        ".cmd",
        ".ps1",
        ".psm1",
        ".psd1",
        ".ps1xml",
        ".vbs",
        ".vbe",
        ".vb",
        ".wsf",
        ".wsh",
        ".hta",
        ".reg",
        ".msc",
        ".cpl",
        ".inf",
        ".lnk"
    };

    public static bool IsShellLaunchBlocked(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return true;
        }

        var extension = Path.GetExtension(filePath);
        return BlockedExtensions.Contains(extension);
    }

    public static string BlockedFileMessage(string filePath) =>
        $"Opening this file type is blocked for safety ({Path.GetExtension(filePath)}). Use Reveal in Explorer instead.";
}
