using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Desktop.ViewModels.Pages;
namespace IntegrityGuard.Desktop.Views;
public partial class SettingsEmailView : UserControl
{
    public SettingsEmailView()
    {
        InitializeComponent();
        Loaded += async (_, _) => { if (DataContext is SettingsEmailViewModel vm) { vm.ClearPassword += ClearPassword; await vm.LoadAsync(); } };
        Unloaded += (_, _) => { if (DataContext is SettingsEmailViewModel vm) { vm.ClearPassword -= ClearPassword; PasswordInput.Clear(); vm.PendingPassword = ""; } };
    }
    private void EmailLayout_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var wide = e.NewSize.Width >= 920;
        ConnectionColumn.Width = new GridLength(1, GridUnitType.Star);
        SectionGap.Width = new GridLength(wide ? 16 : 0);
        DeliveryColumn.Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(DeliveryPanel, wide ? 2 : 0);
        Grid.SetRow(DeliveryPanel, wide ? 0 : 1);
    }
    private void ClearPassword() => PasswordInput.Clear();
    private void GmailHelp_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            MessageBox.Show("Could not open your browser. Visit support.google.com/accounts/answer/185833 for Gmail setup help.", "Gmail setup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
    private void PasswordInput_Changed(object sender, RoutedEventArgs e)
    { if (DataContext is SettingsEmailViewModel vm) vm.PendingPassword = PasswordInput.Password; }
}
