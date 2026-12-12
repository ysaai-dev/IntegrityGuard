using System.Collections.ObjectModel;
using System.Windows;

using CommunityToolkit.Mvvm.ComponentModel;

using CommunityToolkit.Mvvm.Input;

using IntegrityGuard.Application.Interfaces;

using IntegrityGuard.Application.Models;

using IntegrityGuard.Desktop.Helpers;

using IntegrityGuard.Desktop.Services;

using IntegrityGuard.Desktop.ViewModels;

using IntegrityGuard.Desktop.Views;

using IntegrityGuard.Domain.Enums;



namespace IntegrityGuard.Desktop.ViewModels.Pages;



public enum RestoreResultsFilter

{

    All,

    ChangesOnly,

    Added,

    Modified,

    Deleted,

    Renamed,

    Permissions

}



public sealed partial class RestoreViewModel : ViewModelBase

{

    private readonly IMonitoredTargetService _targetService;

    private readonly IBaselineService _baselineService;

    private readonly IRestoreService _restoreService;

    private readonly IFileDiffService _fileDiffService;

    private readonly RestoreNavigationState _restoreNavigationState;

    private IReadOnlyList<RestoreFileComparisonViewModel> _allFiles = [];
    private List<RestoreFileComparisonViewModel> _filteredFiles = [];
    private List<RestoreHistoryViewModel> _allHistory = [];
    private Guid? _pendingBaselineId;



    public RestoreViewModel(

        IMonitoredTargetService targetService,

        IBaselineService baselineService,

        IRestoreService restoreService,

        IFileDiffService fileDiffService,

        RestoreNavigationState restoreNavigationState)

    {

        _targetService = targetService;

        _baselineService = baselineService;

        _restoreService = restoreService;

        _fileDiffService = fileDiffService;

        _restoreNavigationState = restoreNavigationState;

        FileChangesPager.PageChanged += () => GridPaginationApplier.Apply(FilteredFiles, _filteredFiles, FileChangesPager);
        HistoryPager.PageChanged += () => GridPaginationApplier.Apply(History, _allHistory, HistoryPager);

        _ = InitializeAsync();

    }

    public GridPaginationViewModel FileChangesPager { get; } = new();
    public GridPaginationViewModel HistoryPager { get; } = new();

    public ObservableCollection<RestoreTargetOptionViewModel> Targets { get; } = [];

    public ObservableCollection<RestoreBaselineOptionViewModel> Baselines { get; } = [];

    public ObservableCollection<RestoreFileComparisonViewModel> FilteredFiles { get; } = [];

    public ObservableCollection<RestoreHistoryViewModel> History { get; } = [];



    [ObservableProperty]

    private RestoreTargetOptionViewModel? _selectedTarget;



    [ObservableProperty]

    private RestoreBaselineOptionViewModel? _selectedBaseline;



    [ObservableProperty]

    private RestoreResultsFilter _selectedFilter = RestoreResultsFilter.All;



    [ObservableProperty]

    private RestoreFileComparisonViewModel? _selectedFile;



    [ObservableProperty]

    private bool _removeAddedFiles;



    [ObservableProperty]

    private bool _isBusy;



    [ObservableProperty]

    private string _statusMessage = string.Empty;



    [ObservableProperty]

    private string _comparisonSummary = "Select a folder and baseline to compare the live folder against that baseline.";

    [ObservableProperty]
    private int _countAdded;

    [ObservableProperty]
    private int _countModified;

    [ObservableProperty]
    private int _countDeleted;

    [ObservableProperty]
    private int _countRenamed;

    [ObservableProperty]
    private int _countPermissions;

    [ObservableProperty]
    private int _countUnchanged;

    [ObservableProperty]
    private int _totalChangeCount;

    [ObservableProperty]
    private int _selectedChangeCount;

    [ObservableProperty]
    private int _restorableFromBaselineCount;

    [ObservableProperty]
    private int _selectedRestorableCount;

    [ObservableProperty]
    private string _footerSummary = string.Empty;

    [ObservableProperty]
    private bool _isFileChangesTableExpanded;

    public string FileChangesExpandButtonLabel =>
        IsFileChangesTableExpanded ? "Collapse" : "Expand";

    public string FileChangesExpandButtonTooltip =>
        IsFileChangesTableExpanded
            ? "Return to the full Restore page (folder, filters, and history)"
            : "Expand the file changes table to use the full page";

    public string FileChangesExpandIconSource =>
        IsFileChangesTableExpanded
            ? "pack://application:,,,/Assets/chevron_left.svg"
            : "pack://application:,,,/Assets/chevron_right.svg";

    [ObservableProperty]
    private bool _isRestoreHistoryExpanded;

    public string RestoreHistoryExpandButtonLabel =>
        IsRestoreHistoryExpanded ? "Collapse" : "Expand";

    public string RestoreHistoryExpandButtonTooltip =>
        IsRestoreHistoryExpanded
            ? "Return to the full Restore page (folder, file changes, and actions)"
            : "Expand restore history to use the full page";

    public string RestoreHistoryExpandIconSource =>
        IsRestoreHistoryExpanded
            ? "pack://application:,,,/Assets/chevron_left.svg"
            : "pack://application:,,,/Assets/chevron_right.svg";

    public bool IsRestorePageChromeVisible =>
        !IsFileChangesTableExpanded && !IsRestoreHistoryExpanded;

    public double FileChangesGridMaxHeight =>
        IsFileChangesTableExpanded ? double.PositiveInfinity : 280;

    public GridLength FileChangesSectionRowLength =>
        IsRestoreHistoryExpanded ? new GridLength(0) : GridLength.Auto;

    public GridLength FileChangesGridRowLength
    {
        get
        {
            if (IsRestoreHistoryExpanded)
            {
                return new GridLength(0);
            }

            return IsFileChangesTableExpanded
                ? new GridLength(1, GridUnitType.Star)
                : GridLength.Auto;
        }
    }

    public GridLength FileChangesPagerRowLength =>
        IsRestoreHistoryExpanded ? new GridLength(0) : GridLength.Auto;

    public GridLength RestoreHistorySectionRowLength =>
        IsFileChangesTableExpanded ? new GridLength(0) : GridLength.Auto;

    public GridLength RestoreHistoryGridRowLength =>
        IsFileChangesTableExpanded ? new GridLength(0) : new GridLength(1, GridUnitType.Star);

    public GridLength RestoreHistoryPagerRowLength =>
        IsFileChangesTableExpanded ? new GridLength(0) : GridLength.Auto;

    public bool ShowUnchangedChip => SelectedFilter == RestoreResultsFilter.All;

    public double FileChangesGridMinHeight =>
        IsRestoreHistoryExpanded ? 0 : 120;

    public double RestoreHistoryGridMinHeight =>
        IsFileChangesTableExpanded ? 0 : 160;

    partial void OnIsFileChangesTableExpandedChanged(bool value)
    {
        if (value)
        {
            IsRestoreHistoryExpanded = false;
        }

        NotifyRestoreExpandLayoutChanged();
    }

    partial void OnIsRestoreHistoryExpandedChanged(bool value)
    {
        if (value)
        {
            IsFileChangesTableExpanded = false;
        }

        NotifyRestoreExpandLayoutChanged();
    }

    private void NotifyRestoreExpandLayoutChanged()
    {
        OnPropertyChanged(nameof(IsRestorePageChromeVisible));
        OnPropertyChanged(nameof(FileChangesExpandButtonLabel));
        OnPropertyChanged(nameof(FileChangesExpandButtonTooltip));
        OnPropertyChanged(nameof(FileChangesExpandIconSource));
        OnPropertyChanged(nameof(RestoreHistoryExpandButtonLabel));
        OnPropertyChanged(nameof(RestoreHistoryExpandButtonTooltip));
        OnPropertyChanged(nameof(RestoreHistoryExpandIconSource));
        OnPropertyChanged(nameof(FileChangesGridMaxHeight));
        OnPropertyChanged(nameof(FileChangesSectionRowLength));
        OnPropertyChanged(nameof(FileChangesGridRowLength));
        OnPropertyChanged(nameof(FileChangesPagerRowLength));
        OnPropertyChanged(nameof(RestoreHistorySectionRowLength));
        OnPropertyChanged(nameof(RestoreHistoryGridRowLength));
        OnPropertyChanged(nameof(RestoreHistoryPagerRowLength));
        OnPropertyChanged(nameof(FileChangesGridMinHeight));
        OnPropertyChanged(nameof(RestoreHistoryGridMinHeight));
    }

    [RelayCommand]
    private void ToggleFileChangesTableExpanded() =>
        IsFileChangesTableExpanded = !IsFileChangesTableExpanded;

    [RelayCommand]
    private void ToggleRestoreHistoryExpanded() =>
        IsRestoreHistoryExpanded = !IsRestoreHistoryExpanded;

    public string SelectionSummaryLine =>
        TotalChangeCount == 0
            ? "No changes detected"
            : $"{SelectedChangeCount} of {TotalChangeCount} changes selected";

    public string RestorableSummaryLine =>
        $"{SelectedRestorableCount} restorable from baseline copies";

    public string ActionBarSummaryLine =>
        TotalChangeCount == 0
            ? "No changes detected"
            : $"{SelectedChangeCount} of {TotalChangeCount} changes selected · {SelectedRestorableCount} will be restored";

    [RelayCommand]
    private void ShowRestoreHelp()
    {
        var dialog = new HelpTopicDialog(
            "How restore works",
            "Compare the monitored folder with a baseline, select changes to restore, then review before applying.\n\n"
            + "Rows with baseline copies (modified, renamed, deleted, permissions) can be restored from stored copies. "
            + "Added files stay unchecked unless you enable removing files not in the baseline.\n\n"
            + "Use Refresh to re-run the compare after disk changes. "
            + "To revert every change from one integrity scan, use Scan results.")
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };
        dialog.ShowDialog();
    }

    [RelayCommand]
    private void SetResultsFilter(RestoreResultsFilter filter) => SelectedFilter = filter;

    [RelayCommand]
    private async Task ViewHistoryDetailsAsync(RestoreHistoryViewModel? entry)
    {
        if (entry is null)
        {
            return;
        }

        try
        {
            var detail = await _restoreService.GetRestoreHistoryDetailAsync(entry.Id);
            if (detail is null)
            {
                AppMessageBox.Show(
                    "This restore record could not be loaded. It may have been removed.",
                    "Restore details",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var dialog = new RestoreHistoryDetailDialog(RestoreHistoryDetailFormatter.Format(detail))
            {
                Owner = DialogOwnerHelper.GetDefaultOwner()
            };
            dialog.ShowDialog();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(
                ex.Message,
                "Restore details",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    public bool CanChangeRestoreContext => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanChangeRestoreContext))]
    private async Task RefreshAsync() => await LoadContextAsync();



    [RelayCommand(CanExecute = nameof(HasComparisonRows))]

    private void ClearSelection()

    {

        foreach (var file in _allFiles)

        {

            file.IsSelected = false;

        }

        UpdateSelectionSummary();

    }



    [RelayCommand(CanExecute = nameof(HasComparisonRows))]

    private void SelectRecommended()

    {

        foreach (var file in _allFiles)

        {

            file.IsSelected = file.RecommendSelect;

        }

        UpdateSelectionSummary();

    }



    [RelayCommand(CanExecute = nameof(CanViewDiff))]

    private async Task ViewDiffAsync()

    {

        if (SelectedFile is null || SelectedTarget is null || SelectedBaseline is null)

        {

            return;

        }



        if (SelectedFile.ChangeType == FileChangeType.Unchanged)

        {

            AppMessageBox.Show(

                "This file matches the baseline. There is nothing to diff.",

                "View diff",

                System.Windows.MessageBoxButton.OK,

                System.Windows.MessageBoxImage.Information);

            return;

        }



        var viewModel = new FileDiffDialogViewModel(_fileDiffService);

        await viewModel.LoadComparisonAsync(

            SelectedTarget.Id,

            SelectedBaseline.Id,

            SelectedFile.ToComparisonEntry());



        var dialog = new FileDiffDialog(viewModel)

        {

            Owner = DialogOwnerHelper.GetDefaultOwner()

        };

        dialog.ShowDialog();

    }



    [RelayCommand(CanExecute = nameof(CanRestore))]

    private async Task RestoreSelectedAsync()

    {

        var selectedPaths = _filteredFiles

            .Where(f => f.IsSelected && f.CanRestoreFromBaseline)

            .Select(f => f.RestoreRelativePath)

            .Distinct(StringComparer.OrdinalIgnoreCase)

            .ToList();



        if (selectedPaths.Count == 0)

        {

            AppMessageBox.Show(

                "Select one or more changed files that have baseline copies. "

                + "Added files are removed with “Remove files not in baseline”, or undo them from Scan results.",

                "Restore",

                System.Windows.MessageBoxButton.OK,

                System.Windows.MessageBoxImage.Information);

            return;

        }



        await ExecuteRestoreAsync(restoreAll: false, selectedPaths);

    }



    [RelayCommand(CanExecute = nameof(CanRestore))]

    private async Task RestoreAllAsync()

    {

        var restorableCount = _allFiles.Count(f => f.CanRestoreFromBaseline);

        if (restorableCount == 0)

        {

            AppMessageBox.Show(

                "No files with baseline copies are available to restore.",

                "Restore All",

                System.Windows.MessageBoxButton.OK,

                System.Windows.MessageBoxImage.Information);

            return;

        }



        var confirm = AppMessageBox.Show(

            $"Restore all {restorableCount} baseline file(s) with copies for '{SelectedTarget!.Name}'?",

            "Restore All",

            System.Windows.MessageBoxButton.YesNo,

            System.Windows.MessageBoxImage.Warning);



        if (confirm != System.Windows.MessageBoxResult.Yes)

        {

            return;

        }



        await ExecuteRestoreAsync(restoreAll: true, []);

    }



    partial void OnSelectedTargetChanged(RestoreTargetOptionViewModel? value)
    {
        if (CanChangeRestoreContext) _ = OnTargetChangedAsync();
    }



    partial void OnSelectedBaselineChanged(RestoreBaselineOptionViewModel? value)
    {
        if (CanChangeRestoreContext) _ = LoadComparisonAsync();
    }



    partial void OnSelectedFilterChanged(RestoreResultsFilter value)
    {
        ApplyFilter();
        OnPropertyChanged(nameof(ShowUnchangedChip));
    }

    partial void OnSelectedChangeCountChanged(int value)
    {
        OnPropertyChanged(nameof(SelectionSummaryLine));
        OnPropertyChanged(nameof(RestorableSummaryLine));
        OnPropertyChanged(nameof(ActionBarSummaryLine));
    }

    partial void OnTotalChangeCountChanged(int value)
    {
        OnPropertyChanged(nameof(SelectionSummaryLine));
        OnPropertyChanged(nameof(ActionBarSummaryLine));
    }

    partial void OnSelectedRestorableCountChanged(int value)
    {
        OnPropertyChanged(nameof(RestorableSummaryLine));
        OnPropertyChanged(nameof(ActionBarSummaryLine));
    }

    partial void OnSelectedFileChanged(RestoreFileComparisonViewModel? value) =>

        ViewDiffCommand.NotifyCanExecuteChanged();



    partial void OnIsBusyChanged(bool value)

    {
        OnPropertyChanged(nameof(CanChangeRestoreContext));
        RefreshCommand.NotifyCanExecuteChanged();

        RestoreSelectedCommand.NotifyCanExecuteChanged();

        RestoreAllCommand.NotifyCanExecuteChanged();

        ViewDiffCommand.NotifyCanExecuteChanged();

    }



    private async Task InitializeAsync() => await LoadContextAsync();



    private async Task LoadContextAsync()

    {

        try

        {

            IsBusy = true;

            Targets.Clear();

            var targets = await _targetService.GetAllAsync();

            foreach (var target in targets.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase))

            {

                Targets.Add(new RestoreTargetOptionViewModel(target.Id, target.Name));

            }



            var pending = _restoreNavigationState.TakePending();
            _pendingBaselineId = null;

            if (pending is not null)
            {
                _pendingBaselineId = pending.BaselineId;
                SelectedTarget = Targets.FirstOrDefault(t => t.Id == pending.MonitoredTargetId) ?? Targets.FirstOrDefault();
            }
            else
            {
                SelectedTarget = Targets.FirstOrDefault();
            }



            await LoadTargetContextAsync();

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



    private async Task OnTargetChangedAsync()
    {
        try
        {
            IsBusy = true;
            await LoadTargetContextAsync();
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

    private async Task LoadTargetContextAsync()
    {
        SelectedBaseline = null;
        Baselines.Clear();
        FilteredFiles.Clear();
        _allFiles = [];
        ResetComparisonCounts();
        ComparisonSummary = "Select a baseline to compare the live folder.";

        if (SelectedTarget is { } target)
        {
            var baselines = await _baselineService.GetBaselinesAsync(target.Id);
            foreach (var baseline in baselines.OrderByDescending(b => b.CreatedUtc))
            {
                Baselines.Add(new RestoreBaselineOptionViewModel(
                    baseline.Id,
                    baseline.CreatedUtc.ToLocalTime().ToString("g"),
                    baseline.IsActive,
                    baseline.FileCount));
            }

            var pendingBaselineId = _pendingBaselineId;
            _pendingBaselineId = null;

            SelectedBaseline = pendingBaselineId.HasValue
                ? Baselines.FirstOrDefault(b => b.Id == pendingBaselineId.Value)
                : Baselines.FirstOrDefault(b => b.IsActive) ?? Baselines.FirstOrDefault();

            await LoadComparisonAsync();
        }

        await LoadHistoryAsync();
    }



    private async Task LoadComparisonAsync(string? restoreSummary = null)

    {

        var wasBusy = IsBusy;
        FilteredFiles.Clear();

        _allFiles = [];

        ResetComparisonCounts();

        if (SelectedTarget is null || SelectedBaseline is null)

        {

            ComparisonSummary = "Select a folder and baseline to compare the live folder against that baseline.";

            return;

        }



        try

        {

            IsBusy = true;

            var comparison = await _restoreService.CompareFolderToBaselineAsync(

                SelectedTarget.Id,

                SelectedBaseline.Id);



            ComparisonSummary = comparison.SummaryLine;

            UpdateComparisonCounts(comparison);

            _allFiles = comparison.Items

                .Select(item => new RestoreFileComparisonViewModel(item))

                .ToList();

            foreach (var file in _allFiles)
            {
                file.PropertyChanged += OnComparisonFilePropertyChanged;
            }

            SelectedFilter = RestoreResultsFilter.ChangesOnly;

            foreach (var file in _allFiles)

            {

                file.IsSelected = file.RecommendSelect;

            }

            ApplyFilter();

            UpdateSelectionSummary();

            ClearSelectionCommand.NotifyCanExecuteChanged();

            SelectRecommendedCommand.NotifyCanExecuteChanged();



            var comparisonMessage = RestoreOutcomePresentation.Comparison(comparison);
            StatusMessage = restoreSummary is null ? comparisonMessage : $"{restoreSummary} {comparisonMessage}";

        }

        catch (Exception ex)

        {

            StatusMessage = restoreSummary is null ? ex.Message
                : $"{restoreSummary} Verification could not be completed: {ex.Message}";

        }

        finally

        {

            IsBusy = wasBusy;

            RestoreSelectedCommand.NotifyCanExecuteChanged();

            RestoreAllCommand.NotifyCanExecuteChanged();

            ViewDiffCommand.NotifyCanExecuteChanged();

        }

    }



    private void ApplyFilter()

    {

        FileChangesPager.PrepareForNewFilter();

        _filteredFiles = FilterFiles(_allFiles, SelectedFilter).ToList();

        GridPaginationApplier.Apply(FilteredFiles, _filteredFiles, FileChangesPager);

    }



    private static IEnumerable<RestoreFileComparisonViewModel> FilterFiles(

        IReadOnlyList<RestoreFileComparisonViewModel> files,

        RestoreResultsFilter filter) =>

        filter switch

        {

            RestoreResultsFilter.ChangesOnly => files.Where(f => f.ChangeType != FileChangeType.Unchanged),

            RestoreResultsFilter.Added => files.Where(f => f.ChangeType == FileChangeType.Added),

            RestoreResultsFilter.Modified => files.Where(f => f.ChangeType == FileChangeType.Modified),

            RestoreResultsFilter.Deleted => files.Where(f => f.ChangeType == FileChangeType.Deleted),

            RestoreResultsFilter.Renamed => files.Where(f => f.ChangeType == FileChangeType.Renamed),

            RestoreResultsFilter.Permissions => files.Where(f => f.ChangeType == FileChangeType.PermissionChanged),

            _ => files

        };



    private async Task LoadHistoryAsync(bool preserveStatus = false)

    {

        HistoryPager.PrepareForNewFilter();

        try

        {

            var history = await _restoreService.GetRestoreHistoryAsync(SelectedTarget?.Id);

            _allHistory = history.Select(entry => new RestoreHistoryViewModel(entry)).ToList();

            GridPaginationApplier.Apply(History, _allHistory, HistoryPager);

        }

        catch (Exception ex)

        {

            StatusMessage = preserveStatus
                ? $"{StatusMessage} Restore history could not be refreshed: {ex.Message}"
                : ex.Message;

        }

    }



    private bool CanRestore() =>

        !IsBusy && SelectedTarget is not null && SelectedBaseline is not null;



    private bool HasComparisonRows() => !IsBusy && _allFiles.Count > 0;



    private bool CanViewDiff() =>
        !IsBusy
        && SelectedFile is { } file
        && file.ChangeType is FileChangeType.Modified
            or FileChangeType.Renamed
            or FileChangeType.Deleted
            or FileChangeType.PermissionChanged;

    private void OnComparisonFilePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RestoreFileComparisonViewModel.IsSelected))
        {
            UpdateSelectionSummary();
        }
    }

    private void ResetComparisonCounts()
    {
        CountAdded = 0;
        CountModified = 0;
        CountDeleted = 0;
        CountRenamed = 0;
        CountPermissions = 0;
        CountUnchanged = 0;
        TotalChangeCount = 0;
        SelectedChangeCount = 0;
        RestorableFromBaselineCount = 0;
        SelectedRestorableCount = 0;
        FooterSummary = string.Empty;
        OnPropertyChanged(nameof(SelectionSummaryLine));
        OnPropertyChanged(nameof(RestorableSummaryLine));
        OnPropertyChanged(nameof(ActionBarSummaryLine));
    }

    private void UpdateComparisonCounts(RestoreFolderComparisonResult comparison)
    {
        CountAdded = comparison.AddedCount;
        CountModified = comparison.ModifiedCount;
        CountDeleted = comparison.DeletedCount;
        CountRenamed = comparison.RenamedCount;
        CountPermissions = comparison.PermissionChangedCount;
        CountUnchanged = comparison.UnchangedCount;
    }

    private void UpdateSelectionSummary()
    {
        TotalChangeCount = _allFiles.Count(f => f.ChangeType != FileChangeType.Unchanged);
        SelectedChangeCount = _allFiles.Count(f =>
            f.IsSelected && f.ChangeType != FileChangeType.Unchanged);
        RestorableFromBaselineCount = _allFiles.Count(f => f.CanRestoreFromBaseline);
        SelectedRestorableCount = _allFiles.Count(f => f.IsSelected && f.CanRestoreFromBaseline);
        FooterSummary = TotalChangeCount == 0
            ? "Live folder matches the baseline"
            : RestorableFromBaselineCount == 0
                ? $"{TotalChangeCount} changes detected"
                : $"{TotalChangeCount} changes detected · {RestorableFromBaselineCount} files have a baseline copy";
        OnPropertyChanged(nameof(SelectionSummaryLine));
        OnPropertyChanged(nameof(RestorableSummaryLine));
        OnPropertyChanged(nameof(ActionBarSummaryLine));
    }

    private async Task ExecuteRestoreAsync(bool restoreAll, IReadOnlyList<string> relativePaths)

    {

        if (SelectedTarget is null || SelectedBaseline is null)

        {

            return;

        }



        var message = restoreAll

            ? $"Restore all files with copies from the selected baseline for '{SelectedTarget.Name}'?"

            : $"Restore {relativePaths.Count} selected file(s) for '{SelectedTarget.Name}'?";



        if (RemoveAddedFiles)

        {

            message += "\n\nFiles not in the baseline will be removed from the monitored folder (backed up first).";

        }



        message += "\n\nCurrent files will be backed up under Program Data before overwrite.";

        message += "\n\nRenamed files: restoring the baseline path does not remove the new name unless you enable remove extras or use Scan results → Revert.";



        var confirm = AppMessageBox.Show(

            message,

            "Confirm Restore",

            System.Windows.MessageBoxButton.YesNo,

            System.Windows.MessageBoxImage.Warning);



        if (confirm != System.Windows.MessageBoxResult.Yes)

        {

            return;

        }



        try

        {

            IsBusy = true;

            StatusMessage = "Restore in progress...";



            var result = await _restoreService.RestoreFilesAsync(new RestoreRequest

            {

                MonitoredTargetId = SelectedTarget.Id,

                BaselineId = SelectedBaseline.Id,

                RestoreAll = restoreAll,

                RelativePaths = relativePaths,

                RemoveAddedFiles = RemoveAddedFiles

            });



            var restoreSummary = RestoreOutcomePresentation.Summary(result);
            StatusMessage = restoreSummary;
            await LoadComparisonAsync(restoreSummary);
            await LoadHistoryAsync(preserveStatus: true);

        }

        catch (Exception ex)

        {

            StatusMessage = ex.Message;

            AppMessageBox.Show(ex.Message, "Restore", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);

        }

        finally

        {

            IsBusy = false;

        }

    }

}



public sealed class RestoreTargetOptionViewModel(Guid id, string name)

{

    public Guid Id { get; } = id;

    public string Name { get; } = name;

}



public sealed class RestoreBaselineOptionViewModel(Guid id, string label, bool isActive, int fileCount)

{

    public Guid Id { get; } = id;

    public string Label { get; } = label;

    public bool IsActive { get; } = isActive;

    public int FileCount { get; } = fileCount;

    public string Display => IsActive ? $"{Label} (Active, {FileCount} files)" : $"{Label} ({FileCount} files)";

}



public sealed partial class RestoreFileComparisonViewModel : ObservableObject

{

    public RestoreFileComparisonViewModel(RestoreFileComparisonItem item)

    {

        ChangeType = item.ChangeType;

        RelativePath = item.RelativePath;

        PreviousRelativePath = item.PreviousRelativePath;

        RestoreRelativePath = item.RestoreRelativePath;

        PathDisplay = item.PathDisplay;

        FileSize = item.FileSize;

        HasBackupCopy = item.HasBackupCopy;

        CanRestoreFromBaseline = item.CanRestoreFromBaseline;

        RecommendSelect = item.RecommendSelect;

        BaselineHash = item.BaselineHash;

        CurrentHash = item.CurrentHash;

        BaselineSize = item.BaselineSize;

        CurrentSize = item.CurrentSize;

    }



    public FileChangeType ChangeType { get; }

    public string RelativePath { get; }

    public string? PreviousRelativePath { get; }

    public string RestoreRelativePath { get; }

    public string PathDisplay { get; }

    public long FileSize { get; }

    public bool HasBackupCopy { get; }

    public bool CanRestoreFromBaseline { get; }

    public bool RecommendSelect { get; }

    public string? BaselineHash { get; }

    public string? CurrentHash { get; }

    public long? BaselineSize { get; }

    public long? CurrentSize { get; }



    public string ChangeTypeDisplay => DashboardViewModel.GetChangeTypeDisplay(ChangeType);



    public string SizeDisplay => FileSize switch

    {

        < 1024 => $"{FileSize} B",

        < 1024 * 1024 => $"{FileSize / 1024.0:0.##} KB",

        _ => $"{FileSize / (1024.0 * 1024):0.##} MB"

    };



    public string BackupDisplay => HasBackupCopy ? "Yes" : "No";



    [ObservableProperty]

    private bool _isSelected;



    public IntegrityComparisonEntry ToComparisonEntry() => new()

    {

        ChangeType = ChangeType,

        RelativePath = RelativePath,

        PreviousRelativePath = PreviousRelativePath,

        BaselineHash = BaselineHash,

        CurrentHash = CurrentHash,

        BaselineSize = BaselineSize,

        CurrentSize = CurrentSize

    };

}



public sealed class RestoreHistoryViewModel(RestoreHistoryItem item)

{

    public Guid Id { get; } = item.Id;

    public string TargetName { get; } = item.TargetName;

    public string StartedDisplay { get; } = item.StartedUtc.ToLocalTime().ToString("g");

    public string StatusDisplay { get; } = item.StatusDisplay;

    public string Summary { get; } = $"{item.FilesRestored} of {item.FilesRequested} restored";

    public string DetailsBody =>
        $"Target: {item.TargetName}\n"
        + $"Started: {item.StartedUtc.ToLocalTime():g}\n"
        + (item.CompletedUtc is DateTime completed
            ? $"Completed: {completed.ToLocalTime():g}\n"
            : string.Empty)
        + $"Status: {item.StatusDisplay}\n"
        + $"Result: {item.FilesRestored} of {item.FilesRequested} file(s) restored"
        + (item.RemoveAddedFiles ? "\nRemoved files not in baseline (with backup)." : string.Empty);

}


