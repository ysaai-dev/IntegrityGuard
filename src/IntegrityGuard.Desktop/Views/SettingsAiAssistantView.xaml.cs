using System.Windows.Controls;
using System.Windows.Input;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class SettingsAiAssistantView : UserControl
{
    public SettingsAiAssistantView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is SettingsAiAssistantViewModel vm && vm.RefreshCommand.CanExecute(null))
                await vm.RefreshCommand.ExecuteAsync(null);
        };
        Unloaded += (_, _) =>
        {
            DownloadInfoToggle.IsChecked = false;
            if (DataContext is SettingsAiAssistantViewModel vm) vm.CancelOperations();
        };
    }

    private void OpenModels_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ModelsTab.IsSelected = true;
    }

    private void DownloadInfo_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        DownloadInfoToggle.IsChecked = false;
        e.Handled = true;
    }
}
