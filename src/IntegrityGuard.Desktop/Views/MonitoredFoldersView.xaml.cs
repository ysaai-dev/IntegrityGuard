using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using IntegrityGuard.Desktop.Controls;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class MonitoredFoldersView : UserControl
{
    private void BaselineInfo_Click(object sender, RoutedEventArgs e) =>
        Services.AppMessageBox.Show(
            "A baseline is the trusted snapshot used by integrity scans to detect file changes.\n\n" +
            "Create one before the first integrity scan, and create a new one after an approved deployment or reviewed configuration, dependency, or security changes.\n\n" +
            "After a successful security fix changes files, Baseline review recommended appears until a new baseline is created or a clean integrity scan confirms files match the existing baseline. This is a review reminder, not proof that the fix is secure.\n\n" +
            "Recommended flow: scan → review changes → confirm changes are expected → create a new baseline. Investigate or restore unexpected changes first.\n\n" +
            "An active baseline means integrity scans are ready; it does not prove files are secure or mean a replacement is needed. Review vulnerability findings separately. IntegrityGuard cannot decide whether a change is trusted on your behalf.",
            "When to create a baseline", MessageBoxButton.OK, MessageBoxImage.Information);

    public MonitoredFoldersView()
    {
        InitializeComponent();
    }

    private void DropdownItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is DependencyObject start)
        {
            CloseAncestorToolbarMenu(start);
        }
    }

    private static void CloseAncestorToolbarMenu(DependencyObject start)
    {
        for (var node = start; node != null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is ToolbarMenuButton menu)
            {
                menu.CloseMenu();
                return;
            }
        }
    }

    private void TargetsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!IntegrityGuard.Desktop.Helpers.GridRowInteraction.IsDataRow(sender, e.OriginalSource)) return;
        if (DataContext is MonitoredFoldersViewModel viewModel
            && viewModel.OpenSelectedFolderCommand.CanExecute(null))
        {
            viewModel.OpenSelectedFolderCommand.Execute(null);
        }
    }
}

