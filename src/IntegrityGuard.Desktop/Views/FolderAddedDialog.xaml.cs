using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class FolderAddedDialog : Window
{
    public bool ScanForVulnerabilitiesRequested { get; private set; }
    public FolderAddedDialog(string name, string path)
    {
        InitializeComponent();
        FolderNameText.Text = name;
        FolderPathText.Text = path;
    }
    private void Create_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    private void Scan_Click(object sender, RoutedEventArgs e)
    {
        ScanForVulnerabilitiesRequested = true;
        DialogResult = false;
    }
}
