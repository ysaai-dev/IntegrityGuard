using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IUpdateCheckService _updateCheckService;
    private readonly SemaphoreSlim _loadGate = new(1, 1);
    private readonly SemaphoreSlim _updateCheckGate = new(1, 1);
    private static string _lastSectionKey = SettingsSectionKeys.Sources;
    public static void ShowSecurityOnNextVisit() => _lastSectionKey = SettingsSectionKeys.Security;
    public static void ShowLicenseOnNextVisit() => _lastSectionKey = SettingsSectionKeys.License;

    public SettingsViewModel(
        SettingsSourcesViewModel sources,
        SettingsSecurityViewModel security,
        SettingsEmailViewModel email,
        SettingsAgentViewModel agent,
        SettingsLicenseViewModel license,
        SettingsAiAssistantViewModel aiAssistant,
        IUpdateCheckService updateCheckService,
        UpdateAvailabilityNotice updateAvailability)
    {
        _updateCheckService = updateCheckService;
        UpdateAvailability = updateAvailability;
        Sources = sources;
        Security = security;
        Email = email;
        Agent = agent;
        License = license;
        AiAssistant = aiAssistant;

        Sections =
        [
            new SettingsSectionItemViewModel(SettingsSectionKeys.Sources, "Sources", "FTP and GitHub profiles"),
            new SettingsSectionItemViewModel(SettingsSectionKeys.Security, "Security", "Scanner detection"),
            new SettingsSectionItemViewModel(SettingsSectionKeys.Agent, "Agent", "Scheduling and service status"),
            new SettingsSectionItemViewModel(SettingsSectionKeys.Email, "Email", "Notifications"),
            new SettingsSectionItemViewModel(SettingsSectionKeys.License, "License", "Activation and expiry"),
            new SettingsSectionItemViewModel(SettingsSectionKeys.AiAssistant, "Ask yAI", "Local AI setup and models"),
        ];

        SelectedSection = Sections.FirstOrDefault(s => s.Key == _lastSectionKey) ?? Sections[0];
        Security.AttachDependencyCheckUpdateSession();
        Security.PropertyChanged += OnSecurityPropertyChanged;
        AiAssistant.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsAiAssistantViewModel.IsBusy)) RefreshCommand.NotifyCanExecuteChanged();
        };
        UpdateAvailability.PropertyChanged += OnUpdateAvailabilityChanged;
        _ = LoadAsync();
        _ = QuietCheckForUpdatesAsync();
    }

    public UpdateAvailabilityNotice UpdateAvailability { get; }

    public string InstalledVersionLabel => DevelopmentAgent.IsDevelopment ? $"Development build ({AppVersionInfo.DisplayVersion})" : $"Version {AppVersionInfo.DisplayVersion}";

    public bool ReleaseUpdatesEnabled => !DevelopmentAgent.IsDevelopment;

    public string UpdateCheckButtonLabel =>
        UpdateAvailability.IsUpdateAvailable && !string.IsNullOrWhiteSpace(UpdateAvailability.LatestVersion)
            ? $"Download {UpdateAvailability.LatestVersion}"
            : UpdateAvailability.IsUpdateAvailable
                ? "Download update"
                : "Check for updates";

    public string UpdateCheckButtonToolTip =>
        UpdateAvailability.IsUpdateAvailable
            ? string.IsNullOrWhiteSpace(UpdateAvailability.Detail)
                ? "A newer version is available. Download and run the installer."
                : UpdateAvailability.Detail
            : "Compare your installed version to the online update manifest and download a verified installer when available.";

    public bool UpdateCheckButtonIsAccent => UpdateAvailability.IsUpdateAvailable;

    public bool UpdateCheckButtonIsSecondary => !UpdateAvailability.IsUpdateAvailable;

    private void OnUpdateAvailabilityChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(UpdateAvailabilityNotice.IsUpdateAvailable)
            or nameof(UpdateAvailabilityNotice.Detail)
            or nameof(UpdateAvailabilityNotice.LatestVersion))
        {
            OnPropertyChanged(nameof(UpdateCheckButtonLabel));
            OnPropertyChanged(nameof(UpdateCheckButtonToolTip));
            OnPropertyChanged(nameof(UpdateCheckButtonIsAccent));
            OnPropertyChanged(nameof(UpdateCheckButtonIsSecondary));
        }
    }

    private void OnSecurityPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsSecurityViewModel.ReadyScannerCount) && !IsBusy)
        {
            StatusMessage = FormatSettingsStatus();
        }
    }

    public SettingsSourcesViewModel Sources { get; }
    public SettingsSecurityViewModel Security { get; }
    public SettingsEmailViewModel Email { get; }
    public SettingsAgentViewModel Agent { get; }
    public SettingsLicenseViewModel License { get; }
    public SettingsAiAssistantViewModel AiAssistant { get; }

    public ObservableCollection<SettingsSectionItemViewModel> Sections { get; }

    [ObservableProperty]
    private SettingsSectionItemViewModel? _selectedSection;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ViewModelBase ActiveSectionViewModel => SelectedSection?.Key switch
    {
        SettingsSectionKeys.Security => Security,
        SettingsSectionKeys.Email => Email,
        SettingsSectionKeys.Agent => Agent,
        SettingsSectionKeys.License => License,
        SettingsSectionKeys.AiAssistant => AiAssistant,
        _ => Sources,
    };

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        if (SelectedSection?.Key == SettingsSectionKeys.AiAssistant)
        {
            await AiAssistant.RefreshCommand.ExecuteAsync(null);
            return;
        }
        await LoadAsync();
        try
        {
            IsBusy = true;
            var result = await CheckForUpdatesCoreAsync();
            StatusMessage = !string.IsNullOrWhiteSpace(result.ErrorMessage)
                ? $"Settings refreshed. Update information could not be refreshed: {result.ErrorMessage}"
                : DevelopmentAgent.IsDevelopment ? $"{FormatSettingsStatus()} Development build — release update checks are disabled." : $"{FormatSettingsStatus()} Latest published version: {result.LatestVersion ?? "unavailable"}.";
        }
        catch (Exception ex) { StatusMessage = $"Update information could not be refreshed: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private bool CanRefresh() => !IsBusy && (SelectedSection?.Key != SettingsSectionKeys.AiAssistant
        || AiAssistant.RefreshCommand.CanExecute(null));

    public string RefreshToolTip => SelectedSection?.Key == SettingsSectionKeys.AiAssistant
        ? "Refresh local AI runtime, installed models and hardware information."
        : "Refresh profiles, scanner detection, Agent status and jobs, and saved email settings.";

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task CheckForUpdatesAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Checking for updates…";
            var result = await CheckForUpdatesCoreAsync();

            if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                StatusMessage = result.ErrorMessage;
                AppMessageBox.Show(result.ErrorMessage, "Check for updates", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (!string.IsNullOrWhiteSpace(result.UserMessage) && result.Manifest is null)
            {
                StatusMessage = result.UserMessage;
                AppMessageBox.Show(result.UserMessage, "Check for updates", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            if (!result.UpdateAvailable || result.Manifest is null)
            {
                StatusMessage = result.UserMessage ?? "No updates found.";
                AppMessageBox.Show(
                    result.UserMessage ?? $"You are running {_updateCheckService.GetInstalledVersion()}.",
                    "Check for updates",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
                return;
            }

            var prompt = result.UserMessage + "\n\nDownload and run the installer now? IntegrityGuard will close when the installer starts.";
            if (result.Manifest.ReleaseNotesUrl is not null)
            {
                prompt += $"\n\nRelease notes: {result.Manifest.ReleaseNotesUrl}";
            }

            var dialog = new UpdateInstallDialog(prompt, result.Manifest, _updateCheckService)
            {
                Owner = DialogOwnerHelper.GetDefaultOwner()
            };
            dialog.ShowDialog();
            StatusMessage = dialog.ErrorMessage
                ?? (dialog.InstallerStarted
                    ? "Installer started."
                    : "Update available — download skipped.");
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Check for updates", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedSectionChanged(SettingsSectionItemViewModel? value)
    {
        if (value is not null)
        {
            _lastSectionKey = value.Key;
        }

        OnPropertyChanged(nameof(ActiveSectionViewModel));
        OnPropertyChanged(nameof(RefreshToolTip));
        RefreshCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        RefreshCommand.NotifyCanExecuteChanged();
        CheckForUpdatesCommand.NotifyCanExecuteChanged();
    }

    private async Task QuietCheckForUpdatesAsync()
    {
        try
        {
            await CheckForUpdatesCoreAsync();
        }
        catch (Exception)
        {
            // Quiet check: leave the indicator unchanged and do not surface a dialog.
        }
    }

    private async Task<UpdateCheckResult> CheckForUpdatesCoreAsync()
    {
        await _updateCheckGate.WaitAsync();
        try
        {
            var result = await _updateCheckService.CheckForUpdatesAsync();
            UpdateAvailability.Apply(result);
            return result;
        }
        finally
        {
            _updateCheckGate.Release();
        }
    }

    private async Task LoadAsync()
    {
        await _loadGate.WaitAsync();
        try
        {
            IsBusy = true;
            StatusMessage = "Loading settings…";

            await Task.WhenAll(Sources.RefreshAsync(), Security.RefreshAsync(), Agent.LoadAsync(), Email.LoadAsync());

            StatusMessage = FormatSettingsStatus();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
            _loadGate.Release();
        }
    }

    private string FormatSettingsStatus() =>
        Security.Scanners.Count == 0
            ? "No security scanners registered. Close the app, rebuild IntegrityGuard.Desktop, and run the new .exe (scanner list requires a current build)."
            : $"{Sources.FtpProfiles.Count} FTP profile(s), {Sources.GitHubProfiles.Count} GitHub profile(s), " +
              $"{Security.ReadyScannerCount}/{Security.Scanners.Count} security scanners ready.";
}



