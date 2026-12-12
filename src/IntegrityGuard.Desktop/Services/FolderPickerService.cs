using System.IO;
using Microsoft.Win32;

namespace IntegrityGuard.Desktop.Services;

public interface IFolderPickerService
{
    string? PickFolder(string? initialPath = null);
}

public sealed class FolderPickerService : IFolderPickerService
{
    public string? PickFolder(string? initialPath = null)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select folder to monitor",
            Multiselect = false
        };

        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
        {
            dialog.InitialDirectory = initialPath;
        }

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
