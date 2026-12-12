using System.Windows;
using System.Windows.Input;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class AgentJobDetailsDialog : Window
{
    private readonly IntegrityGuard.Application.Interfaces.IAuditLogQueryService? _history;
    private readonly Guid _jobId;
    private int _page;
    private bool _loading;
    private int _pageSize = PaginationDefaults.GridPageSize;

    public AgentJobDetailsDialog(AgentJobDraft job, IntegrityGuard.Application.Interfaces.IAuditLogQueryService? history = null)
    {
        InitializeComponent();
        DataContext = job;
        _history = history;
        _jobId = job.Id;
        HistoryPageSize.ItemsSource = PaginationDefaults.GridPageSizeOptions;
        HistoryPageSize.SelectedItem = _pageSize;
        HistoryPageSize.SelectionChanged += async (_, _) =>
        {
            if (HistoryPageSize.SelectedItem is not int size || size == _pageSize) return;
            _pageSize = size;
            _page = 0;
            await LoadHistoryAsync();
        };
        Loaded += async (_, _) => await LoadHistoryAsync();
        MaxHeight = SystemParameters.WorkArea.Height - 24;
        MaxWidth = SystemParameters.WorkArea.Width - 24;
    }

    private async Task LoadHistoryAsync()
    {
        if (_loading) return;
        if (_history is null) { HistoryStatus.Text = "History service unavailable."; return; }
        _loading = true;
        HistoryPageSize.IsEnabled = false;
        HistoryPreviousButton.IsEnabled = HistoryNextButton.IsEnabled = false;
        try
        {
            var result = await _history.QueryPageAsync(new IntegrityGuard.Application.Models.AuditLogQuery
            { AgentOnly = true, AgentJobId = _jobId, PageIndex = _page, PageSize = _pageSize });
            HistoryGrid.ItemsSource = result.Items.Select(AuditLogRowViewModel.FromDto).ToArray();
            HistoryStatus.Text = result.TotalCount == 0 ? "No history yet. Events appear after a job finishes."
                : $"Page {_page + 1} of {Math.Max(1, (result.TotalCount + _pageSize - 1) / _pageSize)} · {result.TotalCount} events";
            HistoryPreviousButton.IsEnabled = _page > 0;
            HistoryNextButton.IsEnabled = (_page + 1) * _pageSize < result.TotalCount;
        }
        catch (Exception ex) { HistoryStatus.Text = "Could not load history: " + ex.Message; }
        finally
        {
            _loading = false;
            HistoryPageSize.IsEnabled = true;
        }
    }
    private async void RefreshHistory_Click(object sender, RoutedEventArgs e) { if (_loading) return; _page = 0; await LoadHistoryAsync(); }
    private async void HistoryPrevious_Click(object sender, RoutedEventArgs e) { if (_loading || _page == 0) return; _page--; await LoadHistoryAsync(); }
    private async void HistoryNext_Click(object sender, RoutedEventArgs e) { if (_loading) return; _page++; await LoadHistoryAsync(); }
    private void HistoryGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    { if (HistoryDetailsButton is not null) HistoryDetailsButton.IsEnabled = HistoryGrid.SelectedItem is AuditLogRowViewModel; }
    private void HistoryDetails_Click(object sender, RoutedEventArgs e) => ShowHistoryDetails();
    private void HistoryGrid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && System.Windows.Controls.ItemsControl.ContainerFromElement(HistoryGrid, source) is System.Windows.Controls.DataGridRow)
            ShowHistoryDetails();
    }
    private void ShowHistoryDetails()
    {
        if (HistoryGrid.SelectedItem is not AuditLogRowViewModel row) return;
        new AuditEventDetailsDialog(row.EventTypeDisplay, AuditLogViewModel.BuildDetailsBody(row)) { Owner = this }.ShowDialog();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Close(); e.Handled = true; }
    }
}
