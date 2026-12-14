using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using IntegrityGuard.Desktop.Models;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class VulnerabilitiesView : UserControl
{
    private void SavedResultsInfo_Click(object sender, RoutedEventArgs e) =>
        Services.AppMessageBox.Show(
            "This section displays findings already saved in IntegrityGuard. It does not run a scan.\n\n" +
            "Scan history — combined findings combines historical records and removes repeated issues. Older issues can remain here even when absent from the latest scan.\n\n" +
            "Choose This scan only with the newest timestamp to review that scan's saved findings. Use search, severity, and scanner filters above the grid to narrow the displayed rows.",
            "View saved results", MessageBoxButton.OK, MessageBoxImage.Information);

    private void SecurityScanInfo_Click(object sender, RoutedEventArgs e) =>
        Services.AppMessageBox.Show(
            "Open Scan a folder now, choose a folder and check the scanners you want. Confirm the folder path below the picker, then select Scan folder. The selected scanners check the folder’s current files for vulnerabilities.\n\n" +
            "Each run creates a new dated security-scan record for the selected scanners. Previous results remain unchanged. A scanner that was not run cannot confirm that its previous issues are resolved.\n\n" +
            "When scanning finishes, Browse saved findings opens with that record selected and table filters cleared. You can return to the scan tab and select View results.",
            "Scan a folder now", MessageBoxButton.OK, MessageBoxImage.Information);

    private bool _isApplyingGridLayout;
    private VulnerabilitiesViewModel? _subscribedViewModel;

    public VulnerabilitiesView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DataContextChanged += OnDataContextChanged;
        FindingsGrid.ColumnDisplayIndexChanged += OnFindingsGridColumnDisplayIndexChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UnsubscribeFromViewModel(_subscribedViewModel);
        _subscribedViewModel = DataContext as VulnerabilitiesViewModel;
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.GridColumnPreferencesChanged += OnGridColumnPreferencesChanged;
            ApplyColumnVisibility(_subscribedViewModel);
            UpdateFindingsSortIndicators(_subscribedViewModel);
        }
    }

    private void UnsubscribeFromViewModel(VulnerabilitiesViewModel? viewModel)
    {
        if (viewModel is null)
        {
            return;
        }

        viewModel.GridColumnPreferencesChanged -= OnGridColumnPreferencesChanged;
    }

    private void OnGridColumnPreferencesChanged(object? sender, EventArgs e)
    {
        if (sender is VulnerabilitiesViewModel vm)
        {
            ApplyColumnVisibility(vm);
        }
    }

    private void OnFindingsGridColumnDisplayIndexChanged(object? sender, DataGridColumnEventArgs e)
    {
        SaveGridLayout();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is VulnerabilitiesViewModel vm)
        {
            ApplyColumnVisibility(vm);
            UpdateFindingsSortIndicators(vm);
        }

        ApplySavedGridLayout();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        SaveGridLayout();
        UnsubscribeFromViewModel(_subscribedViewModel);
        _subscribedViewModel = null;
    }

    private void FindingsGrid_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (DataContext is not VulnerabilitiesViewModel vm || string.IsNullOrEmpty(e.Column.SortMemberPath))
            return;

        var member = e.Column.SortMemberPath;
        var direction = e.Column.SortDirection switch
        {
            ListSortDirection.Ascending => ListSortDirection.Descending,
            ListSortDirection.Descending => ListSortDirection.Ascending,
            _ when e.Column == AutoFixColumn => ListSortDirection.Descending,
            _ => ListSortDirection.Ascending
        };
        var sort = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? vm.FindingsSort.ToList() : [];
        var index = sort.FindIndex(description => description.PropertyName == member);
        var requested = new SortDescription(member, direction);
        if (index >= 0) sort[index] = requested;
        else sort.Add(requested);
        vm.SetFindingsSort(sort);
        UpdateFindingsSortIndicators(vm);
    }

    private void UpdateFindingsSortIndicators(VulnerabilitiesViewModel vm)
    {
        var directions = vm.FindingsSort.ToDictionary(description => description.PropertyName, description => description.Direction);
        foreach (var column in FindingsGrid.Columns)
            column.SortDirection = directions.TryGetValue(column.SortMemberPath, out var direction) ? direction : null;
    }

    private void FindingsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is VulnerabilitiesViewModel vm)
            vm.MarkFalsePositivesCommand.NotifyCanExecuteChanged();
    }

    private void FindingsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!IntegrityGuard.Desktop.Helpers.GridRowInteraction.IsDataRow(sender, e.OriginalSource)) return;
        if (DataContext is VulnerabilitiesViewModel vm && vm.ViewFindingDetailsCommand.CanExecute(null))
        {
            vm.ViewFindingDetailsCommand.Execute(null);
        }
    }

    private void ApplyColumnVisibility(VulnerabilitiesViewModel vm)
    {
        SetColumnVisible(FindingsAsOfColumn, vm.ShowFindingsAsOfColumnPreference);
        SetColumnVisible(RuleColumn, vm.ShowRuleColumnPreference);
        SetColumnVisible(FindingColumn, vm.ShowFindingColumnPreference);
        SetColumnVisible(LocationColumn, vm.ShowLocationColumnPreference);
        SetColumnVisible(FileChangeColumn, vm.ShowFileChangeColumnPreference);
        SetColumnVisible(PackageCveColumn, vm.ShowPackageCveColumnPreference);
        SetColumnVisible(AutoFixColumn, vm.ShowAutoFixColumnPreference);
        SetColumnVisible(ReviewStatusColumn, vm.ShowReviewColumnPreference);
        SetColumnVisible(HowToFixColumn, vm.ShowHowToFixColumnPreference);
        SetColumnVisible(TargetColumn, vm.ShowTargetColumnPreference);
    }

    private static void SetColumnVisible(DataGridColumn column, bool visible)
    {
        column.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplySavedGridLayout()
    {
        if (DataContext is not VulnerabilitiesViewModel vm)
        {
            return;
        }

        _isApplyingGridLayout = true;
        try
        {
            ApplySavedColumnWidths(vm.GetSavedColumnWidths());
            ApplySavedColumnDisplayIndices(vm.GetSavedColumnDisplayIndices());
        }
        finally
        {
            _isApplyingGridLayout = false;
        }
    }

    private void ApplySavedColumnWidths(IReadOnlyDictionary<string, double> widths)
    {
        if (widths.Count == 0)
        {
            return;
        }

        foreach (var (column, id) in GetColumnMap())
        {
            if (widths.TryGetValue(id, out var width)
                && width >= column.MinWidth
                && !double.IsNaN(width))
            {
                column.Width = new DataGridLength(width);
            }
        }
    }

    private void ApplySavedColumnDisplayIndices(IReadOnlyDictionary<string, int> displayIndices)
    {
        if (displayIndices.Count == 0)
        {
            return;
        }

        var map = GetColumnMap().ToList();
        var columnCount = map.Count;
        if (columnCount == 0)
        {
            return;
        }

        var orderedColumns = map
            .Select((entry, ordinal) =>
            {
                var index = ordinal;
                if (displayIndices.TryGetValue(entry.Id, out var saved) && saved >= 0)
                {
                    index = Math.Min(saved, columnCount - 1);
                }

                return (entry.Column, index, ordinal);
            })
            .OrderBy(x => x.index)
            .ThenBy(x => x.ordinal)
            .Select(x => x.Column)
            .ToList();

        for (var i = 0; i < orderedColumns.Count; i++)
        {
            orderedColumns[i].DisplayIndex = i;
        }
    }

    private void SaveGridLayout()
    {
        if (_isApplyingGridLayout || DataContext is not VulnerabilitiesViewModel vm)
        {
            return;
        }

        var widths = new Dictionary<string, double>(StringComparer.Ordinal);
        var displayIndices = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (column, id) in GetColumnMap())
        {
            displayIndices[id] = column.DisplayIndex;
            if (column.Visibility == Visibility.Visible && column.ActualWidth > 0)
            {
                widths[id] = column.ActualWidth;
            }
        }

        vm.SaveGridLayout(widths, displayIndices);
    }

    private IEnumerable<(DataGridColumn Column, string Id)> GetColumnMap()
    {
        yield return (SeverityColumn, VulnerabilityFindingsColumnIds.Severity);
        yield return (ScannerColumn, VulnerabilityFindingsColumnIds.Scanner);
        yield return (TargetColumn, VulnerabilityFindingsColumnIds.Target);
        yield return (FindingsAsOfColumn, VulnerabilityFindingsColumnIds.FindingsAsOf);
        yield return (RuleColumn, VulnerabilityFindingsColumnIds.Rule);
        yield return (FindingColumn, VulnerabilityFindingsColumnIds.Finding);
        yield return (LocationColumn, VulnerabilityFindingsColumnIds.Location);
        yield return (FileChangeColumn, VulnerabilityFindingsColumnIds.FileChange);
        yield return (PackageCveColumn, VulnerabilityFindingsColumnIds.PackageCve);
        yield return (AutoFixColumn, VulnerabilityFindingsColumnIds.AutoFix);
        yield return (ReviewStatusColumn, VulnerabilityFindingsColumnIds.Review);
        yield return (HowToFixColumn, VulnerabilityFindingsColumnIds.HowToFix);
    }
}
