using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public enum ScanResultsFilter
{
    All,
    Added,
    Modified,
    Deleted,
    Renamed,
    Permissions
}

public sealed partial class ScansViewModel : ViewModelBase
{
    private readonly AskAiWindowService _askAiWindows;
    private readonly IIntegrityScanService _scanService;
    private readonly IBaselineService _baselines;
    private readonly IFindingReviewService _findingReviews;
    private readonly IMonitoredTargetService _targets;
    private readonly ILicenseWorkGate _licenseWork;
    private readonly SemaphoreSlim _changeLoadGate = new(1, 1);
    public bool CanChangeSelection => !IsBusy;
    private bool _reviewUsesActiveBaseline;
    public bool ShowReviewedBaselineNotice => _reviewUsesActiveBaseline && _selectedScans.Count == 1 &&
        _selectedScans[0].Status == ScanStatus.Completed && _selectedScans[0].ErrorCount == 0 && _allChanges.Count > 0;
    public string BaselineReviewGuidance => _allChanges.All(c => c.IsReviewed)
        ? "Create a new baseline to trust these changes for future scans."
        : "Mark legitimate changes as Expected. Investigate or restore unexpected changes before creating a baseline.";
    public string ReviewSummary => $"{_allChanges.Count(c => c.IsReviewed)} of {_allChanges.Count} changes marked expected";
    private bool CanToggleChangeReview(FileChangeItemViewModel? row) => !IsBusy && row is not null;
    [RelayCommand(CanExecute = nameof(CanToggleChangeReview))]
    private async Task ToggleChangeReviewAsync(FileChangeItemViewModel? row)
    {
        if (row is null) return;
        try { IsBusy = true; await _scanService.SetChangesReviewedAsync([row.Id], !row.IsReviewed); await LoadChangesAsync(); }
        catch (Exception ex) { StatusMessage = ex.Message; }
        finally { IsBusy = false; }
    }
    private bool CanCreateReviewedBaseline() => !IsBusy && ShowReviewedBaselineNotice && _allChanges.All(c => c.IsReviewed);
    [RelayCommand(CanExecute = nameof(CanCreateReviewedBaseline))]
    private async Task CreateReviewedBaselineAsync()
    {
        var scan = _selectedScans.Single();
        try { _licenseWork.ThrowIfNewWorkBlocked(); }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Baseline review", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        OperationProgressWindow? progress = null;
        try
        {
            IsBusy = true;
            var target = await _targets.GetByIdAsync(scan.MonitoredTargetId) ?? throw new InvalidOperationException("Folder no longer exists.");
            var securityReview = await _findingReviews.GetBaselineSummaryAsync(target.Id);
            var confirm = new CreateBaselineDialog(new MonitoredTargetItemViewModel(target, true, target.LastScanUtc) { BaselineReviewRecommended = true }, securityReview) { Owner = DialogOwnerHelper.GetDefaultOwner() };
            if (confirm.ShowDialog() != true) return;
            progress = new OperationProgressWindow("Checking reviewed files and creating baseline") { Owner = DialogOwnerHelper.GetDefaultOwner() };
            using (new OwnerModalScope(progress.Owner))
            {
                progress.Show();
                var baseline = await _baselines.CreateBaselineAsync(target.Id, $"Reviewed scan {scan.Id}", progress.Progress, progress.CancellationToken, confirm.KeepFileCopies, scan.Id);
                _reviewUsesActiveBaseline = false;
                StatusMessage = $"New baseline created from {baseline.FileCount} reviewed files. Historical scan results remain available.";
            }
        }
        catch (OperationCanceledException) { StatusMessage = "Baseline creation cancelled."; }
        catch (Exception ex) { StatusMessage = ex.Message; AppMessageBox.Show(ex.Message, "Baseline review", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning); }
        finally { progress?.Close(); IsBusy = false; }
    }
    private readonly IFileDiffService _fileDiffService;
    private readonly IRestoreService _restoreService;
    private readonly INavigationService _navigationService;
    private readonly ScanNavigationState _scanNavigationState;
    private readonly RestoreNavigationState _restoreNavigationState;
    private IReadOnlyList<FileChangeItemViewModel> _allChanges = [];
    private IReadOnlyList<ScanSummaryViewModel> _selectedScans = [];
    private List<ScanSummaryViewModel> _allScans = [];
    private List<ScanSummaryViewModel> _visibleScans = [];
    private List<FileChangeItemViewModel> _filteredChanges = [];

    public ScansViewModel(
        IIntegrityScanService scanService,
        IFileDiffService fileDiffService,
        IRestoreService restoreService,
        INavigationService navigationService,
        ScanNavigationState scanNavigationState,
        RestoreNavigationState restoreNavigationState,
        IBaselineService baselines,
        IMonitoredTargetService targets, IFindingReviewService findingReviews, AskAiWindowService askAiWindows,
        ILicenseWorkGate licenseWork)
    {
        _askAiWindows = askAiWindows;
        _scanService = scanService;
        _baselines = baselines;
        _findingReviews = findingReviews;
        _targets = targets;
        _licenseWork = licenseWork;
        _fileDiffService = fileDiffService;
        _restoreService = restoreService;
        _navigationService = navigationService;
        _scanNavigationState = scanNavigationState;
        _restoreNavigationState = restoreNavigationState;
        ScansPager.PageChanged += () => GridPaginationApplier.Apply(Scans, _visibleScans, ScansPager);
        ChangesPager.PageChanged += () => GridPaginationApplier.Apply(FilteredChanges, _filteredChanges, ChangesPager);
    }

    private bool _initialized;

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;
        await LoadAsync();
    }

    private int _selectedChangeCount;
    public void SetSelectedChangeCount(int count)
    { _selectedChangeCount = count; AskSelectedScanCommand.NotifyCanExecuteChanged(); NotifyAskSelectionChanged(); }
    public string AskSelectionLabel => _selectedChangeCount == 1 && SelectedChange is not null
        ? "Ask about selected file" : "Ask about scan";
    public string AskSelectionHelp => _selectedScans.Count != 1
        ? "Select exactly one scan above to ask about its recorded results."
        : _selectedChangeCount > 1
            ? "Select at most one file change, or clear file selection to ask about the scan summary."
            : _selectedChangeCount == 1 && SelectedChange is not null
                ? "Review and attach the highlighted scan and selected file change to Ask yAI. A bounded before-and-after diff prepares automatically for review."
                : "Review and attach the highlighted scan and its recorded file-change list (up to 20 files). A bounded before-and-after diff prepares automatically for review.";
    private void NotifyAskSelectionChanged()
    {
        OnPropertyChanged(nameof(AskSelectionLabel));
        OnPropertyChanged(nameof(AskSelectionHelp));
    }

    private bool CanAskSelectedScan() => !IsBusy && _selectedScans.Count == 1 && _selectedChangeCount <= 1;

    [RelayCommand(CanExecute = nameof(CanAskSelectedScan))]
    private void AskSelectedScan()
    {
        if (!CanAskSelectedScan()) return;
        var scan = _selectedScans.Single();
        var fields = new List<AiFindingField>
        {
            new("Scan status", scan.StatusDisplay), new("Started at", scan.StartedDisplay),
            new("Completed at", scan.CompletedUtc?.ToLocalTime().ToString("g") ?? "Not recorded"),
            new("Trigger", scan.TriggerDisplay), new("Changes", scan.ChangesSummary),
            new("Errors", scan.ErrorCount.ToString()), new("Folder name", scan.TargetName)
        };
        if (SelectedChange is { } change && _allChanges.Contains(change))
        {
            fields.AddRange(new AiFindingField[] {
                new("Change type", change.ChangeTypeDisplay), new("Relative path", change.RelativePath),
                new("Previous relative path", change.PreviousRelativePath ?? "Not recorded"),
                new("Baseline hash", change.BaselineHash ?? "Not recorded"),
                new("Recorded current hash", change.CurrentHash ?? "Not recorded"),
                new("Baseline size", change.BaselineSize?.ToString() ?? "Not recorded"),
                new("Recorded current size", change.CurrentSize?.ToString() ?? "Not recorded"),
                new("Review status", change.ReviewStatus)
            });
        }
        else
        {
            var changes = _allChanges.Where(c => c.ChangeType != FileChangeType.Unchanged)
                .Select(c => new AiScanChange(c.RelativePath, c.PreviousRelativePath, c.ChangeTypeDisplay,
                    c.ReviewStatus, c.BaselineSize, c.CurrentSize)).ToArray();
            fields.Add(new("File changes", AiScanChangeList.Build(changes)));
        }
        var selected = SelectedChange is { } row && _allChanges.Contains(row) ? row : null;
        _askAiWindows.ShowFinding(AiFindingContext.CreateScan(fields), scanDiff: selected == null ? null : async () =>
        {
            AiScanDiffExcerpt.CheckPath(selected.RelativePath);
            if (selected.PreviousRelativePath is { } oldPath) AiScanDiffExcerpt.CheckPath(oldPath);
            return AiScanDiffExcerpt.Build(await _fileDiffService.GetDiffAsync(selected.Id));
        });
    }

    public GridPaginationViewModel ScansPager { get; } = new();
    public GridPaginationViewModel ChangesPager { get; } = new();

    public ObservableCollection<ScanSummaryViewModel> Scans { get; } = [];
    public ObservableCollection<FileChangeItemViewModel> FilteredChanges { get; } = [];
    public ObservableCollection<TargetFilterItem> TargetFilters { get; } = [];

    public event Action<IReadOnlyList<Guid>>? SelectScansRequested;

    [ObservableProperty]
    private ScanResultsFilter _selectedFilter = ScanResultsFilter.All;

    [ObservableProperty]
    private TargetFilterItem? _selectedTargetFilter;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _showTargetColumn;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _summaryLine = "Select one or more scans to view file changes.";

    [ObservableProperty]
    private FileChangeItemViewModel? _selectedChange;

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand(CanExecute = nameof(CanViewDiff))]
    private async Task ViewDiffAsync()
    {
        if (SelectedChange is null)
        {
            return;
        }

        var viewModel = new FileDiffDialogViewModel(_fileDiffService);
        await viewModel.LoadAsync(SelectedChange.Id);

        var dialog = new FileDiffDialog(viewModel)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };
        dialog.ShowDialog();
    }

    private bool CanViewDiff() => SelectedChange is not null;

    [RelayCommand(CanExecute = nameof(CanOpenInRestore))]
    private void OpenInRestore()
    {
        if (_selectedScans.Count != 1)
        {
            return;
        }

        var scan = _selectedScans[0];
        _restoreNavigationState.PendingTargetId = scan.MonitoredTargetId;
        _restoreNavigationState.PendingBaselineId = scan.BaselineId;
        _navigationService.NavigateTo("Restore");
    }

    private bool CanOpenInRestore() => !IsBusy && _selectedScans.Count == 1;

    public string SelectedScanCoverageLabel => _selectedScans.Count == 1 ? "Integrity Scan: " : string.Empty;

    public bool ShowScannerRecoveryActions => _selectedScans.Count == 1
        && (_selectedScans[0].SecurityCoverage.State == "Failed"
            || _selectedScans[0].SecurityCoverage.Scanners.Any(scanner => !scanner.Ran || !scanner.Success));

    public string SelectedScanCoverage => _selectedScans.Count == 1
        ? $"{_selectedScans[0].StatusDisplay}. "
            + (_selectedScans[0].Status == ScanStatus.Completed && _selectedScans[0].ErrorCount == 0 ? "Compared current files against the baseline. " : "")
            + $"{_selectedScans[0].CoverageDisplay}."
            + (string.IsNullOrWhiteSpace(_selectedScans[0].CoverageDetails) ? "" : $"\n{_selectedScans[0].CoverageDetails}")
            + (string.IsNullOrWhiteSpace(_selectedScans[0].IntegrityDetails) ? "" : $"\nFile errors: {_selectedScans[0].IntegrityDetails}")
            + (ShowScannerRecoveryActions ? "\nFinding counts only include completed security checks." : "")
        : "Select one scan to see its status and scanner coverage.";

    [RelayCommand(CanExecute = nameof(CanOpenInRestore))]
    private async Task OpenFolderToRetryAsync()
    {
        if (_selectedScans.Count != 1) return;
        try
        {
            var target = await _targets.GetByIdAsync(_selectedScans[0].MonitoredTargetId);
            if (target is null) { StatusMessage = "This monitored folder no longer exists."; return; }
            _scanNavigationState.PendingTargetRootPath = target.RootPath;
            _navigationService.NavigateTo("MonitoredFolders");
        }
        catch (Exception ex) { StatusMessage = $"Could not open the folder: {ex.Message}"; }
    }

    [RelayCommand]
    private void OpenScannerSettings()
    {
        SettingsViewModel.ShowSecurityOnNextVisit();
        _navigationService.NavigateTo("Settings");
    }

    [RelayCommand(CanExecute = nameof(CanUndoScanChanges))]
    private async Task UndoScanChangesAsync()
    {
        if (_selectedScans.Count != 1)
        {
            return;
        }

        var scan = _selectedScans[0];
        try
        {
            IsBusy = true;
            var preview = await _restoreService.GetScanChangeRestorePreviewAsync(scan.Id);
            var body = string.Join(Environment.NewLine, preview.PlannedActions);
            var confirm = AppMessageBox.Show(
                $"Revert all file changes from this scan on '{preview.TargetName}'?\n\n{body}\n\n"
                + "Current files are backed up under Program Data before overwrite or removal.",
                "Revert file changes",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (confirm != System.Windows.MessageBoxResult.Yes)
            {
                return;
            }

            var result = await _restoreService.RestoreScanChangesAsync(scan.Id);
            StatusMessage = RestoreOutcomePresentation.Summary(result, revert: true)
                + " Run a new scan from Monitored Folders to verify the current files. These scan results are historical.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Revert file changes", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUndoSelectedChange))]
    private async Task UndoSelectedChangeAsync()
    {
        if (SelectedChange is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var preview = await _restoreService.GetFileChangeRestorePreviewAsync(SelectedChange.Id);
            var body = string.Join(Environment.NewLine, preview.PlannedActions);
            var confirm = AppMessageBox.Show(
                $"Revert this file change on '{preview.TargetName}'?\n\n{body}\n\nCurrent files are backed up first.",
                "Revert file change",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (confirm != System.Windows.MessageBoxResult.Yes)
            {
                return;
            }

            var result = await _restoreService.RestoreFileChangeAsync(SelectedChange.Id);
            StatusMessage = RestoreOutcomePresentation.Summary(result, revert: true)
                + " Run a new scan from Monitored Folders to verify the current files. These scan results are historical.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Revert file change", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanUndoScanChanges() => !IsBusy && _selectedScans.Count == 1
        && _selectedScans[0].Status == ScanStatus.Completed && _selectedScans[0].ErrorCount == 0 && _selectedScans[0].BaselineId.HasValue;

    private bool CanUndoSelectedChange() => CanUndoScanChanges() && SelectedChange is not null;

    partial void OnSelectedChangeChanged(FileChangeItemViewModel? value)
    {
        NotifyAskSelectionChanged();
        ViewDiffCommand.NotifyCanExecuteChanged();
        UndoSelectedChangeCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        ToggleChangeReviewCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanChangeSelection));
        CreateReviewedBaselineCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowReviewedBaselineNotice));
        UndoScanChangesCommand.NotifyCanExecuteChanged();
        UndoSelectedChangeCommand.NotifyCanExecuteChanged();
        OpenInRestoreCommand.NotifyCanExecuteChanged();
        OpenFolderToRetryCommand.NotifyCanExecuteChanged();
        AskSelectedScanCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedFilterChanged(ScanResultsFilter value)
    {
        ApplyFilter();
    }

    partial void OnSelectedTargetFilterChanged(TargetFilterItem? value)
    {
        ApplyTargetFilterToScans();
    }

    public void ReplaceSelectedScans(IReadOnlyList<ScanSummaryViewModel> selectedScans)
    {
        SelectedChange = null;
        _allChanges = [];
        _selectedScans = selectedScans;
        OnPropertyChanged(nameof(SelectedScanCoverageLabel));
        OnPropertyChanged(nameof(SelectedScanCoverage));
        OnPropertyChanged(nameof(ShowScannerRecoveryActions));
        OpenFolderToRetryCommand.NotifyCanExecuteChanged();
        NotifyAskSelectionChanged();
        ShowTargetColumn = selectedScans.Count > 1;
        UndoScanChangesCommand.NotifyCanExecuteChanged();
        UndoSelectedChangeCommand.NotifyCanExecuteChanged();
        OpenInRestoreCommand.NotifyCanExecuteChanged();
        AskSelectedScanCommand.NotifyCanExecuteChanged();
        _ = LoadChangesAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var scans = await _scanService.GetScansAsync();
            _allScans = scans.Select(s => new ScanSummaryViewModel(s)).ToList();
            var pendingScanId = _scanNavigationState.TakePendingScanId();
            var pendingScan = _allScans.FirstOrDefault(s => s.Id == pendingScanId);
            RebuildTargetFilters();
            if (pendingScan is not null)
            {
                SelectedTargetFilter = TargetFilters.First(f => f.TargetId == pendingScan.MonitoredTargetId);
            }
            ApplyTargetFilterToScans();

            StatusMessage = _allScans.Count == 0
                ? "No scans yet. Run an integrity scan from Monitored Folders."
                : $"{_allScans.Count} scan(s) loaded.";

            if (pendingScan is not null)
            {
                ScansPager.PageIndex = _visibleScans.IndexOf(pendingScan) / ScansPager.PageSize;
                SelectScansRequested?.Invoke([pendingScan.Id]);
                StatusMessage = "Showing saved scan results. Check status and coverage before interpreting counts.";
            }
            else if (Scans.Count > 0)
            {
                SelectScansRequested?.Invoke([Scans[0].Id]);
            }
            else
            {
                ReplaceSelectedScans([]);
            }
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

    private async Task LoadChangesAsync()
    {
        await _changeLoadGate.WaitAsync();
        try { await LoadChangesCoreAsync(); }
        finally { _changeLoadGate.Release(); }
    }

    private async Task LoadChangesCoreAsync()
    {
        SelectedChange = null;
        FilteredChanges.Clear();
        _allChanges = [];
        _reviewUsesActiveBaseline = false;
        OnPropertyChanged(nameof(ReviewSummary));
        CreateReviewedBaselineCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowReviewedBaselineNotice));

        if (_selectedScans.Count == 0)
        {
            SummaryLine = "Select one or more scans to view file changes.";
            return;
        }

        try
        {
            IsBusy = true;
            // All selected scans share one scoped database context.
            var changeSets = new List<IEnumerable<FileChangeItemViewModel>>();
            foreach (var scan in _selectedScans)
            {
                var changes = await _scanService.GetFileChangesAsync(scan.Id);
                changeSets.Add(changes.Select(c => new FileChangeItemViewModel(c, scan.TargetName)));
            }

            _allChanges = changeSets
                .SelectMany(set => set)
                .OrderBy(c => c.TargetName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (_selectedScans.Count == 1)
            {
                var selectedScan = _selectedScans[0];
                var activeBaseline = await _baselines.GetActiveBaselineAsync(selectedScan.MonitoredTargetId);
                _reviewUsesActiveBaseline = activeBaseline?.Id == selectedScan.BaselineId;
            }
            SummaryLine = BuildSelectionSummary(_selectedScans);
            OnPropertyChanged(nameof(ReviewSummary));
            OnPropertyChanged(nameof(BaselineReviewGuidance));
            OnPropertyChanged(nameof(ShowReviewedBaselineNotice));
            ApplyFilter();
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

    private static string BuildSelectionSummary(IReadOnlyList<ScanSummaryViewModel> selectedScans)
    {
        if (selectedScans.Count == 1)
        {
            return selectedScans[0].ChangesSummary;
        }

        var added = selectedScans.Sum(s => s.AddedCount);
        var modified = selectedScans.Sum(s => s.ModifiedCount);
        var deleted = selectedScans.Sum(s => s.DeletedCount);
        var renamed = selectedScans.Sum(s => s.RenamedCount);
        var permissions = selectedScans.Sum(s => s.PermissionChangedCount);
        var unchanged = selectedScans.Sum(s => s.UnchangedCount);
        var errors = selectedScans.Sum(s => s.ErrorCount);

        var summary = ScanSummaryViewModel.DescribeChanges(
            added,
            modified,
            deleted,
            renamed,
            permissions,
            unchanged,
            errors);

        return $"{selectedScans.Count} scans selected — {summary}";
    }

    private void ApplyFilter()
    {
        ChangesPager.PrepareForNewFilter();

        var filtered = SelectedFilter switch
        {
            ScanResultsFilter.Added => _allChanges.Where(c => c.ChangeType == FileChangeType.Added),
            ScanResultsFilter.Modified => _allChanges.Where(c => c.ChangeType == FileChangeType.Modified),
            ScanResultsFilter.Deleted => _allChanges.Where(c => c.ChangeType == FileChangeType.Deleted),
            ScanResultsFilter.Renamed => _allChanges.Where(c => c.ChangeType == FileChangeType.Renamed),
            ScanResultsFilter.Permissions => _allChanges.Where(c => c.ChangeType == FileChangeType.PermissionChanged),
            _ => _allChanges
        };

        _filteredChanges = filtered.ToList();
        GridPaginationApplier.Apply(FilteredChanges, _filteredChanges, ChangesPager);
    }

    private void RebuildTargetFilters()
    {
        var previousId = SelectedTargetFilter?.TargetId;
        TargetFilters.Clear();
        foreach (var item in TargetFilterBuilder.FromTargetNames(
                     _allScans.Select(s => (s.MonitoredTargetId, s.TargetName))))
        {
            TargetFilters.Add(item);
        }

        SelectedTargetFilter = TargetFilters.FirstOrDefault(f => f.TargetId == previousId)
            ?? TargetFilters.FirstOrDefault();
    }

    private void ApplyTargetFilterToScans()
    {
        ScansPager.PrepareForNewFilter();

        IEnumerable<ScanSummaryViewModel> visible = _allScans;
        if (SelectedTargetFilter?.TargetId is Guid targetId)
        {
            visible = _allScans.Where(s => s.MonitoredTargetId == targetId);
        }

        _visibleScans = visible.ToList();
        GridPaginationApplier.Apply(Scans, _visibleScans, ScansPager);

        if (_visibleScans.Count > 0)
        {
            SelectScansRequested?.Invoke([_visibleScans[0].Id]);
        }
        else
        {
            ReplaceSelectedScans([]);
        }
    }
}
