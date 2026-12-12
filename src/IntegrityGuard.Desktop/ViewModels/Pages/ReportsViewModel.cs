using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class ReportsViewModel : ViewModelBase
{
    private readonly IIntegrityScanService _scanService;
    private readonly IReportService _reportService;
    private readonly IReportLauncherService _reportLauncherService;
    private List<ScanSummaryViewModel> _allScans = [];
    private List<SavedReportRowViewModel> _allSavedReports = [];
    private List<ScanSummaryViewModel> _visibleScans = [];
    private List<SavedReportRowViewModel> _visibleReports = [];

    public ReportsViewModel(
        IIntegrityScanService scanService,
        IReportService reportService,
        IReportLauncherService reportLauncherService,
        INavigationService navigationService)
    {
        _scanService = scanService;
        _reportService = reportService;
        _reportLauncherService = reportLauncherService;
        navigationService.NavigationRequested += OnNavigationRequested;
        Scans.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasScans));
        SavedReports.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasSavedReports));
        ScansPager.PageChanged += () => GridPaginationApplier.Apply(Scans, _visibleScans, ScansPager);
        SavedReportsPager.PageChanged += () => GridPaginationApplier.Apply(SavedReports, _visibleReports, SavedReportsPager);
        _ = LoadAsync();
    }

    public GridPaginationViewModel ScansPager { get; } = new();
    public GridPaginationViewModel SavedReportsPager { get; } = new();

    public bool HasScans => ScansPager.TotalCount > 0;

    public bool HasSavedReports => SavedReportsPager.TotalCount > 0;

    private void OnNavigationRequested(string viewKey)
    {
        if (string.Equals(viewKey, "Reports", StringComparison.Ordinal))
        {
            _ = LoadAsync();
        }
    }

    public ObservableCollection<ScanSummaryViewModel> Scans { get; } = [];
    public ObservableCollection<SavedReportRowViewModel> SavedReports { get; } = [];
    public ObservableCollection<TargetFilterItem> TargetFilters { get; } = [];

    [ObservableProperty]
    private TargetFilterItem? _selectedTargetFilter;

    [ObservableProperty]
    private ScanSummaryViewModel? _selectedScan;

    [ObservableProperty]
    private SavedReportRowViewModel? _selectedSavedReport;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand(CanExecute = nameof(CanGenerateReport))]
    private async Task GenerateReportAsync()
    {
        if (SelectedScan is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Generating HTML report...";
            var result = await _reportService.GenerateHtmlReportForScanAsync(SelectedScan.Id);
            StatusMessage = $"Report saved: {Path.GetFileName(result.FilePath)}";
            await RefreshSavedReportsAsync();
            _reportLauncherService.OpenReport(result.FilePath);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Generate Report", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
            GenerateReportCommand.NotifyCanExecuteChanged();
            GeneratePdfReportCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGenerateReport))]
    private async Task GeneratePdfReportAsync()
    {
        if (SelectedScan is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Generating PDF report...";
            var result = await _reportService.GeneratePdfReportForScanAsync(SelectedScan.Id);
            StatusMessage = $"PDF saved: {Path.GetFileName(result.FilePath)}";
            await RefreshSavedReportsAsync();
            _reportLauncherService.OpenReport(result.FilePath);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Generate PDF", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
            GenerateReportCommand.NotifyCanExecuteChanged();
            GeneratePdfReportCommand.NotifyCanExecuteChanged();
        }
    }

    private bool CanGenerateReport() =>
        !IsBusy && SelectedScan is { Status: ScanStatus.Completed };

    public string GeneratePdfReportIconSource =>
        SelectedScan is not null
            ? "pack://application:,,,/Assets/generate_pdf_white.svg"
            : "pack://application:,,,/Assets/export_pdf.svg";

    public bool HasSelectedSavedReport => SelectedSavedReport is not null;

    [RelayCommand(CanExecute = nameof(CanOpenSavedReportRow))]
    private void OpenSavedReport(SavedReportRowViewModel? report)
    {
        var row = report ?? SelectedSavedReport;
        if (row is null)
        {
            return;
        }

        try
        {
            _reportLauncherService.OpenReport(row.FilePath);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Open Report", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    private bool CanOpenSavedReportRow(SavedReportRowViewModel? report) =>
        (report ?? SelectedSavedReport) is not null && !IsBusy;

    [RelayCommand]
    private void OpenReportsFolder()
    {
        try
        {
            _reportLauncherService.OpenReportsFolder();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Reports Folder", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeleteSavedReportRow))]
    private async Task DeleteSavedReportAsync(SavedReportRowViewModel? report)
    {
        var row = report ?? SelectedSavedReport;
        if (row is null)
        {
            return;
        }

        var confirm = AppMessageBox.Show(
            $"Delete report for '{row.TargetName}'?",
            "Delete Report",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _reportService.DeleteSavedReportAsync(row.FilePath);
            StatusMessage = "Report deleted.";
            await RefreshSavedReportsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Delete Report", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanDeleteSavedReportRow(SavedReportRowViewModel? report) =>
        (report ?? SelectedSavedReport) is not null && !IsBusy;

    partial void OnSelectedTargetFilterChanged(TargetFilterItem? value)
    {
        ApplyTargetFilter();
    }

    partial void OnSelectedScanChanged(ScanSummaryViewModel? value)
    {
        OnPropertyChanged(nameof(GeneratePdfReportIconSource));
        GenerateReportCommand.NotifyCanExecuteChanged();
        GeneratePdfReportCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedSavedReportChanged(SavedReportRowViewModel? value)
    {
        OnPropertyChanged(nameof(HasSelectedSavedReport));
        OpenSavedReportCommand.NotifyCanExecuteChanged();
        DeleteSavedReportCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        GenerateReportCommand.NotifyCanExecuteChanged();
        GeneratePdfReportCommand.NotifyCanExecuteChanged();
        OpenSavedReportCommand.NotifyCanExecuteChanged();
        DeleteSavedReportCommand.NotifyCanExecuteChanged();
    }

    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var scans = await _scanService.GetScansAsync();
            _allScans = scans.Select(s => new ScanSummaryViewModel(s)).ToList();

            await LoadSavedReportsAsync();
            RebuildTargetFilters();
            ApplyTargetFilter();

            StatusMessage = _allScans.Count == 0
                ? "No scans yet. Run an integrity scan from Monitored Folders first."
                : _allSavedReports.Count == 0
                    ? "Scans do not create reports automatically. Select a completed scan, then Generate HTML or Generate PDF (double-click still generates HTML)."
                    : $"{SavedReports.Count} saved report(s). PDF files are suitable for future email attachments.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSavedReportsAsync()
    {
        var items = await _reportService.GetSavedReportsAsync();
        _allSavedReports = items.Select(item => new SavedReportRowViewModel(item)).ToList();
    }

    private async Task RefreshSavedReportsAsync()
    {
        await LoadSavedReportsAsync();
        RebuildTargetFilters();
        ApplyTargetFilter();
    }

    private void RebuildTargetFilters()
    {
        var previousId = SelectedTargetFilter?.TargetId;
        var targetPairs = _allScans
            .Select(s => (s.MonitoredTargetId, s.TargetName))
            .Concat(_allSavedReports
                .Where(r => r.MonitoredTargetId.HasValue)
                .Select(r => (r.MonitoredTargetId!.Value, r.TargetName)));

        TargetFilters.Clear();
        foreach (var item in TargetFilterBuilder.FromTargetNames(targetPairs))
        {
            TargetFilters.Add(item);
        }

        SelectedTargetFilter = TargetFilters.FirstOrDefault(f => f.TargetId == previousId)
            ?? TargetFilters.FirstOrDefault();
    }

    private void ApplyTargetFilter()
    {
        ScansPager.PrepareForNewFilter();
        SavedReportsPager.PrepareForNewFilter();

        IEnumerable<ScanSummaryViewModel> visibleScans = _allScans;
        IEnumerable<SavedReportRowViewModel> visibleReports = _allSavedReports;
        if (SelectedTargetFilter?.TargetId is Guid targetId)
        {
            visibleScans = _allScans.Where(s => s.MonitoredTargetId == targetId);
            visibleReports = _allSavedReports.Where(r => r.MonitoredTargetId == targetId);
        }

        _visibleScans = visibleScans.ToList();
        _visibleReports = visibleReports.ToList();
        GridPaginationApplier.Apply(Scans, _visibleScans, ScansPager);
        GridPaginationApplier.Apply(SavedReports, _visibleReports, SavedReportsPager);

        OnPropertyChanged(nameof(HasScans));
        OnPropertyChanged(nameof(HasSavedReports));

        if (SelectedScan is not null && !Scans.Contains(SelectedScan))
        {
            SelectedScan = Scans.FirstOrDefault();
        }

        if (SelectedSavedReport is not null && !SavedReports.Contains(SelectedSavedReport))
        {
            SelectedSavedReport = SavedReports.FirstOrDefault();
        }

        OnPropertyChanged(nameof(HasScans));
        OnPropertyChanged(nameof(HasSavedReports));
    }
}

public sealed class SavedReportRowViewModel(IntegrityGuard.Application.Models.SavedReportListItem item)
{
    public string FilePath { get; } = item.FilePath;
    public Guid ScanId { get; } = item.ScanId;
    public Guid? MonitoredTargetId { get; } = item.MonitoredTargetId;
    public string TargetName { get; } = item.TargetName;
    public string GeneratedDisplay { get; } = item.GeneratedUtc.ToLocalTime().ToString("g");
    public string ScanStartedDisplay { get; } = item.ScanStartedUtc.ToLocalTime().ToString("g");
    public string SizeDisplay { get; } = FormatSize(item.FileSizeBytes);
    public string FormatDisplay { get; } = item.Format == IntegrityGuard.Application.Models.ReportExportFormat.Pdf ? "PDF" : "HTML";

    private static string FormatSize(long bytes) =>
        bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            _ => $"{bytes / (1024.0 * 1024.0):F1} MB"
        };
}
