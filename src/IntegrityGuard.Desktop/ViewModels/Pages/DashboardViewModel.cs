using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Licensing;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class DashboardViewModel : ViewModelBase
{
    private readonly IDashboardService _dashboardService;
    private readonly INavigationService _navigationService;
    private readonly VulnerabilitiesNavigationState _vulnerabilitiesNavigationState;
    private readonly ScanNavigationState _scanNavigationState;
    private readonly ProductLicenseStore _licenseStore;
    private readonly IExternalUriLauncherService _uriLauncher;
    private string? _setupTargetPath;
    private bool _licenseBlocksNewWork;

    public DashboardViewModel(
        IDashboardService dashboardService,
        INavigationService navigationService,
        VulnerabilitiesNavigationState vulnerabilitiesNavigationState,
        ScanNavigationState scanNavigationState,
        ProductLicenseStore licenseStore,
        IExternalUriLauncherService uriLauncher)
    {
        _dashboardService = dashboardService;
        _navigationService = navigationService;
        _vulnerabilitiesNavigationState = vulnerabilitiesNavigationState;
        _scanNavigationState = scanNavigationState;
        _licenseStore = licenseStore;
        _uriLauncher = uriLauncher;
        RecentChangesPager.PageChanged += () => GridPaginationApplier.Apply(RecentActivity, _filteredRecentActivity, RecentChangesPager);
        _ = LoadAsync();
    }

    [ObservableProperty]
    private int _monitoredFolderCount;

    public bool HasMonitoredFolders => MonitoredFolderCount > 0;
    public bool ShowSetupVulnerabilityScan => HasMonitoredFolders && !_licenseBlocksNewWork;
    partial void OnMonitoredFolderCountChanged(int value)
    {
        OnPropertyChanged(nameof(HasMonitoredFolders));
        OnPropertyChanged(nameof(ShowSetupVulnerabilityScan));
    }

    [ObservableProperty]
    private string _lastScanDisplay = "Never";

    [ObservableProperty]
    private int _changedFileCount;

    [ObservableProperty]
    private int _criticalFindingCount;

    [ObservableProperty]
    private int _highFindingCount;

    [ObservableProperty]
    private string _baselineAgeDisplay = "No baseline";

    private List<RecentActivityItemViewModel> _allRecentActivity = [];
    private IReadOnlyList<RecentActivityItemViewModel> _filteredRecentActivity = [];

    public ObservableCollection<DashboardTargetSummaryViewModel> TargetSummaries { get; } = [];
    public ObservableCollection<RecentActivityItemViewModel> RecentActivity { get; } = [];
    public GridPaginationViewModel RecentChangesPager { get; } = new();

    public sealed record RecentChangeFilter(string Label, FileChangeType? ChangeType);

    public IReadOnlyList<RecentChangeFilter> RecentChangeFilters { get; } =
    [
        AllChanges, new("Added", FileChangeType.Added), new("Modified", FileChangeType.Modified),
        new("Deleted", FileChangeType.Deleted), new("Renamed", FileChangeType.Renamed),
        new("Permissions changed", FileChangeType.PermissionChanged)
    ];

    private static readonly RecentChangeFilter AllChanges = new("All changes", null);

    [ObservableProperty]
    private RecentChangeFilter _selectedRecentChangeFilter = AllChanges;

    partial void OnSelectedRecentChangeFilterChanged(RecentChangeFilter value) => ApplyRecentActivityFilter();

    [ObservableProperty]
    private bool _hasRecentActivity;

    [ObservableProperty]
    private DashboardTargetSummaryViewModel? _selectedTargetSummary;

    [ObservableProperty]
    private string _recentChangesCaption = "All monitored folders";

    [ObservableProperty]
    private bool _showRecentChangesEmptyMessage;

    [ObservableProperty]
    private string _recentChangesEmptyMessage = string.Empty;

    [ObservableProperty] private bool _showSetupGuidance;
    [ObservableProperty] private string _setupTitle = string.Empty;
    [ObservableProperty] private string _setupDescription = string.Empty;
    [ObservableProperty] private bool _showRegistrationLink;
    [ObservableProperty] private string _registrationLinkFeedback = string.Empty;

    [RelayCommand]
    private void OpenRegistration()
    {
        try
        {
            _uriLauncher.OpenHttpsUri(HelpAboutViewModel.RegisterUrl);
            RegistrationLinkFeedback = string.Empty;
        }
        catch (Exception)
        {
            RegistrationLinkFeedback = $"Could not open your browser. Visit {HelpAboutViewModel.RegisterUrl}.";
        }
    }
    [ObservableProperty] private string _setupProgress = string.Empty;
    [ObservableProperty] private string _setupActionLabel = string.Empty;

    [RelayCommand]
    private void ContinueSetup()
    {
        if (_licenseBlocksNewWork)
        {
            SettingsViewModel.ShowLicenseOnNextVisit();
            _navigationService.NavigateTo("Settings");
            return;
        }
        _scanNavigationState.PendingAddLocalFolder = MonitoredFolderCount == 0;
        _scanNavigationState.PendingTargetRootPath = _setupTargetPath;
        _navigationService.NavigateTo("MonitoredFolders");
    }

    [RelayCommand(CanExecute = nameof(IsFolderFilterActive))]
    private void OpenSelectedFolder()
    {
        if (SelectedTargetSummary is null) return;
        _scanNavigationState.PendingTargetRootPath = SelectedTargetSummary.RootPath;
        _navigationService.NavigateTo("MonitoredFolders");
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadAsync();
    }

    [RelayCommand]
    private void OpenMonitoredFolders()
    {
        _navigationService.NavigateTo("MonitoredFolders");
    }

    [RelayCommand]
    private void OpenScanResults()
    {
        _navigationService.NavigateTo("Scans");
    }

    [RelayCommand]
    private void ScanForVulnerabilities()
    {
        if (_licenseBlocksNewWork) { ContinueSetup(); return; }
        var target = TargetSummaries.FirstOrDefault(t => t.IsEnabled);
        if (target is null) { ContinueSetup(); return; }
        _vulnerabilitiesNavigationState.PendingScanTargetId = target.MonitoredTargetId;
        _navigationService.NavigateTo("Vulnerabilities");
    }

    [RelayCommand]
    private void OpenCriticalVulnerabilities()
    {
        _vulnerabilitiesNavigationState.PendingSeverityFilter = Severity.Critical;
        _navigationService.NavigateTo("Vulnerabilities");
    }

    [RelayCommand]
    private void OpenHighVulnerabilities()
    {
        _vulnerabilitiesNavigationState.PendingSeverityFilter = Severity.High;
        _navigationService.NavigateTo("Vulnerabilities");
    }

    [RelayCommand(CanExecute = nameof(IsFolderFilterActive))]
    private void ClearRecentChangesFilter()
    {
        SelectedTargetSummary = null;
    }

    public bool IsFolderFilterActive => SelectedTargetSummary is not null;

    private async Task LoadAsync()
    {
        var summary = await _dashboardService.GetSummaryAsync();

        MonitoredFolderCount = summary.MonitoredFolderCount;
        ChangedFileCount = summary.ChangedFileCount;
        CriticalFindingCount = summary.CriticalFindingCount;
        HighFindingCount = summary.HighFindingCount;
        LastScanDisplay = summary.LastScanUtc?.ToLocalTime().ToString("g") ?? "Never";
        BaselineAgeDisplay = summary.ActiveBaselineUtc?.ToLocalTime().ToString("g") ?? "No baseline";

        TargetSummaries.Clear();
        foreach (var target in summary.TargetSummaries)
        {
            TargetSummaries.Add(new DashboardTargetSummaryViewModel(target));
        }
        UpdateSetupGuidance(summary.TargetSummaries);

        _allRecentActivity = summary.RecentActivity
            .Select(item => new RecentActivityItemViewModel(item))
            .ToList();

        SelectedTargetSummary = null;
        ApplyRecentActivityFilter();
    }

    partial void OnSelectedTargetSummaryChanged(DashboardTargetSummaryViewModel? value)
    {
        ApplyRecentActivityFilter();
        ClearRecentChangesFilterCommand.NotifyCanExecuteChanged();
        OpenSelectedFolderCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsFolderFilterActive));
    }

    private void UpdateSetupGuidance(IReadOnlyList<DashboardTargetSummary> targets)
    {
        var license = ReadLicenseStatus();
        _licenseBlocksNewWork = !LicenseWorkPolicy.Decide(license, DateTime.UtcNow).AllowNewWork;
        ShowRegistrationLink = _licenseBlocksNewWork && (license.Status is "Not activated" or "Invalid");
        OnPropertyChanged(nameof(ShowSetupVulnerabilityScan));
        if (_licenseBlocksNewWork)
        {
            ShowSetupGuidance = true;
            _setupTargetPath = null;
            SetupProgress = "A valid license is required before adding a folder, creating a baseline, or running a scan.";
            if (ShowRegistrationLink)
            {
                SetupTitle = "IntegrityGuard is free";
                SetupDescription = "Register for a free license and confirm the link in your email. Paste the key into Settings → License, then choose Activate license. Use Renew free license in Settings → License when your key is due for renewal.";
                SetupActionLabel = "Activate your free license";
            }
            else
            {
                SetupTitle = "Renew your free license";
                SetupDescription = LicenseWorkPolicy.Decide(license, DateTime.UtcNow).BlockMessage
                    ?? "Use Settings → License → Renew free license (https://integrityguard.ysaai.com/Renew), then paste the emailed key. Buy me a coffee does not renew a license.";
                SetupActionLabel = "Open License to renew";
            }
            return;
        }

        var missingBaseline = targets.FirstOrDefault(t => t.IsEnabled && !t.HasActiveBaseline);
        var unscanned = targets.FirstOrDefault(t => t.IsEnabled && t.HasActiveBaseline && t.LastScanUtc is null);
        var next = missingBaseline ?? unscanned;
        _setupTargetPath = next?.RootPath;
        ShowSetupGuidance = targets.Count == 0 || next is not null || targets.All(t => !t.IsEnabled);
        SetupProgress = $"1. Folders added: {targets.Count}   ·   2. Active baselines: {targets.Count(t => t.HasActiveBaseline)}   ·   3. Folders with a completed integrity scan: {targets.Count(t => t.LastScanUtc is not null)}";
        if (targets.Count == 0)
        {
            SetupTitle = "Start monitoring your first folder";
            SetupDescription = "Add a folder, then choose: scan its current files for vulnerabilities without a baseline, or create a trusted baseline to monitor future file changes.";
            SetupActionLabel = "Add your first folder";
        }
        else if (missingBaseline is not null)
        {
            SetupTitle = $"Create a baseline for {missingBaseline.TargetName}";
            SetupDescription = $"{targets.Count(t => t.IsEnabled && !t.HasActiveBaseline)} enabled folder(s) need a baseline to monitor file changes. You can scan for vulnerabilities first without creating a baseline. Create a baseline only after reviewing the files you intend to trust.";
            SetupActionLabel = "Open folder setup";
        }
        else if (unscanned is not null)
        {
            SetupTitle = $"Run the first scan for {unscanned.TargetName}";
            SetupDescription = $"{targets.Count(t => t.IsEnabled && t.HasActiveBaseline && t.LastScanUtc is null)} enabled folder(s) have a baseline but no completed integrity scan. Choose Scan Now → Scan Selected Folder.";
            SetupActionLabel = "Open folder to scan";
        }
        else
        {
            SetupTitle = "Your monitored folders are disabled";
            SetupDescription = "Enable a folder in Monitored Folders when you are ready to continue monitoring.";
            SetupActionLabel = "Manage folders";
        }
    }

    private ProductLicenseStatus ReadLicenseStatus()
    {
        try { return _licenseStore.Load(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return new ProductLicenseStatus("Unreadable", "The saved license could not be read.");
        }
    }

    private void ApplyRecentActivityFilter()
    {
        var targetName = SelectedTargetSummary?.TargetName;
        var changeType = SelectedRecentChangeFilter.ChangeType;
        _filteredRecentActivity = _allRecentActivity.Where(item =>
            (targetName is null || string.Equals(item.TargetName, targetName, StringComparison.OrdinalIgnoreCase))
            && (changeType is null || item.ChangeType == changeType)).ToList();
        RecentChangesPager.PrepareForNewFilter();
        GridPaginationApplier.Apply(RecentActivity, _filteredRecentActivity, RecentChangesPager);

        RecentChangesCaption = SelectedTargetSummary is null
            ? "All monitored folders"
            : $"Folder: {SelectedTargetSummary.TargetName}";

        HasRecentActivity = RecentActivity.Count > 0;
        ShowRecentChangesEmptyMessage = !HasRecentActivity;
        RecentChangesEmptyMessage = changeType is not null
            ? "No recent changes match this type. Choose All changes to clear the filter."
            : SelectedTargetSummary is null
            ? MonitoredFolderCount == 0
                ? _licenseBlocksNewWork
                    ? "Next: activate your free license (Settings → License), or renew at https://integrityguard.ysaai.com/Renew if it expired."
                    : "Next: use the setup button above to add your first folder."
                : LastScanDisplay == "Never"
                    ? "No completed integrity scans yet. Next: follow the setup steps above, then Scan Now → Scan Selected Folder."
                    : "No file changes reported in the latest completed integrity scans. To check for vulnerabilities without waiting for file changes, open Vulnerabilities → Scan a folder now."
            : SelectedTargetSummary.LastScanUtc is null
                ? $"No completed integrity scan for '{SelectedTargetSummary.TargetName}' yet. Next: {SelectedTargetSummary.SetupStatus}."
                : $"No changes for '{SelectedTargetSummary.TargetName}' in its latest completed integrity scan.";
    }

    public static string GetChangeTypeDisplay(FileChangeType changeType) => changeType switch
    {
        FileChangeType.Added => "ADDED",
        FileChangeType.Modified => "MODIFIED",
        FileChangeType.Deleted => "DELETED",
        FileChangeType.Renamed => "RENAMED",
        FileChangeType.PermissionChanged => "PERMISSIONS",
        _ => changeType.ToString().ToUpperInvariant()
    };
}
