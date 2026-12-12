using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _serviceProvider;

    public MainViewModel(
        INavigationService navigationService,
        IServiceProvider serviceProvider,
        UpdateAvailabilityNotice updateAvailability)
    {
        _navigationService = navigationService;
        _serviceProvider = serviceProvider;
        UpdateAvailability = updateAvailability;
        _navigationService.NavigationRequested += OnNavigationRequested;
        CurrentPage = _serviceProvider.GetRequiredService<DashboardViewModel>();
    }

    public UpdateAvailabilityNotice UpdateAvailability { get; }

    public string WindowTitle => $"IntegrityGuard by YSAAI {AppVersionInfo.DisplayVersion}";

    public NavigationItemViewModel DashboardItem { get; } =
        new(
            "Dashboard",
            "Dashboard",
            "Overview of monitored folders, recent scans, and quick actions.",
            string.Empty,
            "pack://application:,,,/Assets/01_dashboard.svg");

    public ObservableCollection<NavigationGroupViewModel> NavigationGroups { get; } =
    [
        new("MONITORING",
        [
            new(
                "Monitored Folders",
                "MonitoredFolders",
                "Add sites, create baselines, and run integrity scans.",
                string.Empty,
                "pack://application:,,,/Assets/monitored_folders.svg"),
            new(
                "Baselines",
                "Baselines",
                "Stored snapshots of file metadata; scans compare live files to the active baseline.",
                string.Empty,
                "pack://application:,,,/Assets/03_baseline_library.svg"),
            new(
                "Scan Results",
                "Scans",
                "History of integrity scans, file changes, diff, and revert actions.",
                string.Empty,
                "pack://application:,,,/Assets/scan_results.svg")
        ]),
        new("SECURITY & RECOVERY",
        [
            new(
                "Vulnerabilities",
                "Vulnerabilities",
                "Security findings from Semgrep, Trivy, and Dependency-Check.",
                string.Empty,
                "pack://application:,,,/Assets/vulnerabilities.svg"),
            new(
                "Restore",
                "Restore",
                "Compare a folder to a baseline and restore or remove files with backups.",
                string.Empty,
                "pack://application:,,,/Assets/06_restore_history.svg")
        ]),
        new("ACTIVITY",
        [
            new(
                "Reports",
                "Reports",
                "Generate HTML/PDF reports from completed scans.",
                string.Empty,
                "pack://application:,,,/Assets/07_reports.svg"),
            new(
                "Audit Log",
                "AuditLog",
                "Recorded actions such as scans, baselines, and configuration changes.",
                string.Empty,
                "pack://application:,,,/Assets/08_activity.svg")
        ])
    ];

    public NavigationItemViewModel HelpItem { get; } =
        new(
            "Help",
            "Help",
            "Search help topics, about, and version information.",
            string.Empty,
            "pack://application:,,,/Assets/help.svg");

    public NavigationItemViewModel AskAiItem { get; } =
        new("Ask yAI", "AskAi", "Open local product help in a separate window while you work.",
            string.Empty, "pack://application:,,,/Assets/ask_ai_white.svg");

    public NavigationItemViewModel SettingsItem { get; } =
        new(
            "Settings",
            "Settings",
            "FTP/GitHub source profiles and security scanner paths.",
            string.Empty,
            "pack://application:,,,/Assets/09_settings.svg");

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private string _selectedNavigationKey = "Dashboard";

    [ObservableProperty]
    private bool _isSidebarExpanded = false;

    public string SidebarToggleToolTip =>
        IsSidebarExpanded ? "Collapse navigation" : "Expand navigation";

    partial void OnIsSidebarExpandedChanged(bool value) =>
        OnPropertyChanged(nameof(SidebarToggleToolTip));

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private void Navigate(string viewKey)
    {
        if (viewKey == "AskAi")
        {
            _serviceProvider.GetRequiredService<AskAiWindowService>().Show();
            return;
        }
        SelectedNavigationKey = viewKey;
        _navigationService.NavigateTo(viewKey);
    }

    private void OnNavigationRequested(string viewKey)
    {
        if (viewKey == "AskAi")
        {
            _serviceProvider.GetRequiredService<AskAiWindowService>().Show();
            return;
        }
        SelectedNavigationKey = viewKey;
        CurrentPage = viewKey switch
        {
            "Dashboard" => _serviceProvider.GetRequiredService<DashboardViewModel>(),
            "MonitoredFolders" => _serviceProvider.GetRequiredService<MonitoredFoldersViewModel>(),
            "Baselines" => _serviceProvider.GetRequiredService<BaselinesViewModel>(),
            "Scans" => _serviceProvider.GetRequiredService<ScansViewModel>(),
            "Vulnerabilities" => _serviceProvider.GetRequiredService<VulnerabilitiesViewModel>(),
            "Restore" => _serviceProvider.GetRequiredService<RestoreViewModel>(),
            "Reports" => _serviceProvider.GetRequiredService<ReportsViewModel>(),
            "AuditLog" => _serviceProvider.GetRequiredService<AuditLogViewModel>(),
            "Settings" => _serviceProvider.GetRequiredService<SettingsViewModel>(),
            "Help" => _serviceProvider.GetRequiredService<HelpViewModel>(),
            _ => _serviceProvider.GetRequiredService<DashboardViewModel>()
        };
    }
}
