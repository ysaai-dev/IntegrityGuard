using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class RenameMonitoredFolderDialog : Window
{
    public RenameMonitoredFolderDialog(string currentName)
    {
        InitializeComponent();
        NameInput.Text = currentName;
        NameInput.SelectAll();
    }

    public string DisplayName => NameInput.Text.Trim();

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (DisplayName.Length is 0 or > 256)
        {
            ValidationMessage.Text = "Enter a display name using 1 to 256 characters.";
            NameInput.Focus();
            return;
        }

        DialogResult = true;
    }
}
