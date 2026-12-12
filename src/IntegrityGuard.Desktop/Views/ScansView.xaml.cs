using System.Windows.Controls;
using System.Windows.Input;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class ScansView : UserControl
{
    private ScansViewModel? _viewModel;

    public ScansView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => BindViewModel();
        Loaded += (_, _) => InitializeViewModel();
    }

    private void BindViewModel()
    {
        if (_viewModel is not null)
        {
            _viewModel.SelectScansRequested -= OnSelectScansRequested;
        }

        _viewModel = DataContext as ScansViewModel;
        if (_viewModel is not null)
        {
            _viewModel.SelectScansRequested += OnSelectScansRequested;
            if (IsLoaded) InitializeViewModel();
        }
    }

    private async void InitializeViewModel()
    {
        if (_viewModel is not null) await _viewModel.InitializeAsync();
    }

    private void OnSelectScansRequested(IReadOnlyList<Guid> scanIds)
    {
        Dispatcher.BeginInvoke(() => SelectScansOnGrid(scanIds));
    }

    private void SelectScansOnGrid(IReadOnlyList<Guid> scanIds)
    {
        ScansGrid.SelectedItems.Clear();

        foreach (var id in scanIds)
        {
            var scan = ScansGrid.Items.Cast<ScanSummaryViewModel>().FirstOrDefault(s => s.Id == id);
            if (scan is not null)
            {
                ScansGrid.SelectedItems.Add(scan);
            }
        }
    }

    private void ScansGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        var selected = ScansGrid.SelectedItems.Cast<ScanSummaryViewModel>().ToList();
        _viewModel.ReplaceSelectedScans(selected);
    }

    private void ChangesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid grid) _viewModel?.SetSelectedChangeCount(grid.SelectedItems.Count);
    }

    private void ChangesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!IntegrityGuard.Desktop.Helpers.GridRowInteraction.IsDataRow(sender, e.OriginalSource)) return;
        if (_viewModel?.ViewDiffCommand.CanExecute(null) == true)
        {
            _viewModel.ViewDiffCommand.Execute(null);
        }
    }
    private void ScanResultsInfo_Click(object sender, System.Windows.RoutedEventArgs e) => Services.AppMessageBox.Show(
        "Select an integrity scan to see what changed since the baseline. Double-click a file change to compare versions, or use the available restore actions to revert changes.",
        "About scan results", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

    private void ReviewInfo_Click(object sender, System.Windows.RoutedEventArgs e) => Services.AppMessageBox.Show(
        "Review the differences, then use the action at the end of each row to mark legitimate changes as expected. Use Needs review to reverse that decision.\n\n" +
        "Review decisions are saved, but do not change files or replace the baseline. Investigate or restore unexpected changes first.\n\n" +
        "Create baseline is available for one complete, error-free scan when every change is marked expected. It rechecks the whole folder and stops if files changed since the scan. A new baseline trusts all captured files, not only selected rows.",
        "Reviewing integrity changes", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
}
