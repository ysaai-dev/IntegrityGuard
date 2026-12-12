using System.Windows;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class RunSecurityScannersDialog : Window
{
    public RunSecurityScannersDialog(
        string targetName,
        string integrityScanDisplay,
        int storedFindings,
        IReadOnlyList<string> scannerNames)
    {
        InitializeComponent();
        DialogOwnerHelper.ApplyOwner(this);

        TargetText.Text = targetName;
        IntegrityScanText.Text = integrityScanDisplay;
        StoredFindingsText.Text = storedFindings.ToString();
        ScannerChips.ItemsSource = scannerNames;
    }

    private void RunScanners_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
