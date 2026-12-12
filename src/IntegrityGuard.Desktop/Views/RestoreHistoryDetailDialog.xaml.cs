using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class RestoreHistoryDetailDialog : Window
{
    public RestoreHistoryDetailDialog(string detailText)
    {
        InitializeComponent();
        DetailText.Text = detailText;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
