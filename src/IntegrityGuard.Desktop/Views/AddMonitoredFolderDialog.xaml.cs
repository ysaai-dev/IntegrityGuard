using System.IO;
using System.Windows;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class AddMonitoredFolderDialog : Window
{
    private readonly IFolderPickerService _folderPickerService;

    public AddMonitoredFolderDialog(IFolderPickerService folderPickerService)
    {
        InitializeComponent();
        _folderPickerService = folderPickerService;
    }

    public AddMonitoredTargetRequest? Result { get; private set; }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var selected = _folderPickerService.PickFolder(FolderTextBox.Text);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            FolderTextBox.Text = selected;

            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                NameTextBox.Text = new DirectoryInfo(selected).Name;
            }
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            AppMessageBox.Show("Enter a name for this monitored folder.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
            return;
        }

        if (string.IsNullOrWhiteSpace(FolderTextBox.Text) || !Directory.Exists(FolderTextBox.Text))
        {
            AppMessageBox.Show("Select a valid folder to monitor.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
            return;
        }

        var exclusions = ExclusionsTextBox.Text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        Result = new AddMonitoredTargetRequest
        {
            Name = NameTextBox.Text.Trim(),
            RootPath = FolderTextBox.Text.Trim(),
            StoreBaselineCopies = StoreCopiesCheckBox.IsChecked == true,
            UseDefaultExclusions = true,
            AdditionalExclusions = exclusions
        };

        DialogResult = true;
        Close();
    }
}
