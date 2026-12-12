using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class SecurityScanLogDialog : Window
{
    public SecurityScanLogDialog(string logText)
    {
        InitializeComponent();
        LogTextBox.Text = logText;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
