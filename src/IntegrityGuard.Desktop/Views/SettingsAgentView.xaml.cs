using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class SettingsAgentView : UserControl
{
    private void AgentInformation_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsAgentViewModel vm)
            Services.AppMessageBox.Show(vm.StatusMessage, "Agent information",
                icon: MessageBoxImage.Information, owner: Window.GetWindow(this));
    }

    private readonly DispatcherTimer refreshTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    public SettingsAgentView()
    {
        InitializeComponent();
        refreshTimer.Tick += async (_, _) =>
        {
            if (DataContext is SettingsAgentViewModel vm && !vm.IsBusy && !vm.IsJobEditorOpen)
                await vm.PollStatusAsync();
        };
        Loaded += async (_, _) =>
        {
            if (DataContext is SettingsAgentViewModel vm) await vm.LoadAsync();
            if (IsLoaded) refreshTimer.Start();
        };
        Unloaded += (_, _) => refreshTimer.Stop();
    }
    private void JobsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGrid grid || e.OriginalSource is not DependencyObject source
            || ItemsControl.ContainerFromElement(grid, source) is not DataGridRow) return;
        if (DataContext is SettingsAgentViewModel vm && vm.ViewJobDetailsCommand.CanExecute(null))
        {
            vm.ViewJobDetailsCommand.Execute(null);
            e.Handled = true;
        }
    }

}
