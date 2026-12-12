using System.Diagnostics;
using System.IO;
using IntegrityGuard.Application.Services;

namespace IntegrityGuard.Desktop.Services;

public sealed class FolderExplorerService : IFolderExplorerService
{
    public void OpenFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            throw new ArgumentException("Folder path is required.", nameof(folderPath));
        }

        var fullPath = Path.GetFullPath(folderPath);
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException($"Folder not found: {fullPath}");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = fullPath,
            UseShellExecute = true
        });
    }

    public void RevealFile(string filePath)
    {
        var fullPath = ResolveExistingFile(filePath);
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{fullPath}\"",
            UseShellExecute = true
        });
    }

    public void OpenFile(string filePath)
    {
        var fullPath = ResolveExistingFile(filePath);
        if (ShellLaunchBlockedFilePolicy.IsShellLaunchBlocked(fullPath))
        {
            throw new InvalidOperationException(ShellLaunchBlockedFilePolicy.BlockedFileMessage(fullPath));
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = fullPath,
            UseShellExecute = true
        });
    }

    private static string ResolveExistingFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path is required.", nameof(filePath));
        }

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"File not found: {fullPath}", fullPath);
        }

        return fullPath;
    }
}
