using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsSecurityViewModel(
    ISecurityScannerDiscoveryService scannerDiscoveryService,
    ITrivyDatabaseUpdateService trivyDatabaseUpdateService,
    IDependencyCheckDatabaseUpdateService dependencyCheckDatabaseUpdateService,
    IDependencyCheckNvdApiKeyProvider nvdApiKeyProvider,
    ISecurityUserSettingsStore securityUserSettingsStore,
    ISecurityScannerInstallLinkService installLinkService,
    Microsoft.Extensions.Options.IOptions<IntegrityGuardOptions> appOptions) : ViewModelBase
{
    private readonly ISecurityScannerDiscoveryService _scannerDiscoveryService = scannerDiscoveryService;
    private readonly ITrivyDatabaseUpdateService _trivyDatabaseUpdateService = trivyDatabaseUpdateService;
    private readonly IDependencyCheckDatabaseUpdateService _dependencyCheckDatabaseUpdateService =
        dependencyCheckDatabaseUpdateService;
    private readonly IDependencyCheckNvdApiKeyProvider _nvdApiKeyProvider = nvdApiKeyProvider;
    private readonly ISecurityUserSettingsStore _securityUserSettingsStore = securityUserSettingsStore;
    private readonly ISecurityScannerInstallLinkService _installLinkService = installLinkService;
    private readonly IntegrityGuardOptions _appOptions = appOptions.Value;
    private bool _dependencyCheckUpdateHooked;

    public ObservableCollection<ScannerStatusRowViewModel> Scanners { get; } = [];

    public bool IsTrivyInstalled => Scanners.Any(s =>
        s.IsInstalled && string.Equals(s.Name, "Trivy", StringComparison.OrdinalIgnoreCase));

    public bool IsDependencyCheckUpdateAvailable => _dependencyCheckDatabaseUpdateService.CanUpdateDatabase();

    public string DependencyCheckNvdKeyStatusText =>
        DependencyCheckNvdApiKeyStatus.DescribeForUi(
            _nvdApiKeyProvider.IsConfigured(),
            HasSavedNvdApiKeyInApp);

    public bool HasSavedNvdApiKeyInApp =>
        !string.IsNullOrWhiteSpace(_securityUserSettingsStore.GetDependencyCheckNvdApiKey());

    public bool HasNvdApiKey => _nvdApiKeyProvider.IsConfigured();

    private bool CanRequestNvdApiKey() => !HasSavedNvdApiKeyInApp;

    public string RequestNvdApiKeyToolTip => HasSavedNvdApiKeyInApp
        ? "A key is already saved. Remove it first if you need to request a replacement."
        : "Open the NIST website to request an NVD API key.";

    public string TrivyUpdateButtonToolTip =>
        IsTrivyInstalled
            ? "Download the latest Trivy vulnerability data."
            : "Install Trivy before updating.";

    public string DependencyCheckUpdateButtonToolTip =>
        !IsDependencyCheckInstalled
            ? "Install Dependency-Check before updating."
            : HasNvdApiKey
                ? "Download the latest NVD vulnerability data."
                : "Save an NVD API key before updating.";

    public string NvdApiKeyFieldHint =>
        DependencyCheckNvdApiKeyStatus.NvdApiKeyFieldHint(HasSavedNvdApiKeyInApp);

    public bool EnableDependencyCheckInScans
    {
        get => DependencyCheckEnablement.IsEnabledForScans(_appOptions, _securityUserSettingsStore);
        set => _ = SetEnableDependencyCheckInScansAsync(value);
    }

    private async Task SetEnableDependencyCheckInScansAsync(bool enabled)
    {
        await _securityUserSettingsStore.SaveEnableDependencyCheckScannerAsync(enabled);
        OnPropertyChanged(nameof(EnableDependencyCheckInScans));
        await LoadScannerStatusesIntoGridAsync();
    }

    public async Task SaveDependencyCheckNvdApiKeyAsync(string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (!HasSavedNvdApiKeyInApp)
            {
                DependencyCheckMaintenanceMessage = "Enter an NVD API key before saving.";
                return;
            }

            DependencyCheckMaintenanceMessage = "Leave the field blank to keep the current saved key.";
            return;
        }

        await _securityUserSettingsStore.SaveDependencyCheckNvdApiKeyAsync(apiKey.Trim());
        RefreshNvdKeyStatusProperties();
        DependencyCheckMaintenanceMessage = "NVD API key saved. The field shows •••• when a key is on file — run Update when ready.";
    }

    [RelayCommand]
    private async Task ClearSavedNvdApiKeyAsync()
    {
        await _securityUserSettingsStore.SaveDependencyCheckNvdApiKeyAsync(null);
        RefreshNvdKeyStatusProperties();
        DependencyCheckMaintenanceMessage = "Saved NVD API key removed from this PC.";
    }

    private void RefreshNvdKeyStatusProperties()
    {
        OnPropertyChanged(nameof(DependencyCheckNvdKeyStatusText));
        OnPropertyChanged(nameof(HasSavedNvdApiKeyInApp));
        OnPropertyChanged(nameof(NvdApiKeyFieldHint));
        OnPropertyChanged(nameof(HasNvdApiKey));
        OnPropertyChanged(nameof(RequestNvdApiKeyToolTip));
        OpenNvdApiKeyRequestPageCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(DependencyCheckUpdateButtonToolTip));
        OnPropertyChanged(nameof(DependencyCheckQuietStatusText));
        RefreshDependencyCheckDatabaseCommand.NotifyCanExecuteChanged();
    }

    private bool _isTrivyUpdateBusy;

    public bool IsTrivyUpdateBusy
    {
        get => _isTrivyUpdateBusy;
        private set
        {
            if (SetProperty(ref _isTrivyUpdateBusy, value))
            {
                RefreshTrivyDatabaseCommand.NotifyCanExecuteChanged();
            }
        }
    }

    private string _trivyMaintenanceMessage = string.Empty;

    public string TrivyMaintenanceMessage
    {
        get => _trivyMaintenanceMessage;
        private set => SetProperty(ref _trivyMaintenanceMessage, value);
    }

    private string _trivyDataLastUpdatedText = string.Empty;

    public string TrivyDataLastUpdatedText
    {
        get => _trivyDataLastUpdatedText;
        private set => SetProperty(ref _trivyDataLastUpdatedText, value);
    }

    private string _dependencyCheckDataLastUpdatedText = string.Empty;

    public string DependencyCheckDataLastUpdatedText
    {
        get => _dependencyCheckDataLastUpdatedText;
        private set => SetProperty(ref _dependencyCheckDataLastUpdatedText, value);
    }

    private int _scannerStatusLoadGeneration;

    public void AttachDependencyCheckUpdateSession() => HookDependencyCheckUpdateSession();

    public async Task RefreshAsync()
    {
        HookDependencyCheckUpdateSession();
        Interlocked.Increment(ref _scannerStatusLoadGeneration);
        await LoadScannerStatusesIntoGridAsync();
        RefreshVulnerabilityDataTimestamps();

        OnPropertyChanged(nameof(IsTrivyInstalled));
        OnPropertyChanged(nameof(IsDependencyCheckUpdateAvailable));
        OnPropertyChanged(nameof(EnableDependencyCheckInScans));
        RefreshNvdKeyStatusProperties();
        RefreshTrivyDatabaseCommand.NotifyCanExecuteChanged();
        RefreshDependencyCheckDatabaseCommand.NotifyCanExecuteChanged();

    }

    private async Task LoadScannerStatusesIntoGridAsync()
    {
        var generation = _scannerStatusLoadGeneration;
        var statuses = await _scannerDiscoveryService.GetScannerStatusesAsync();
        if (generation != _scannerStatusLoadGeneration) return;

        Scanners.Clear();
        foreach (var item in statuses)
        {
            if (!SecurityScannerVisibility.IncludeInUi(item, _appOptions))
            {
                continue;
            }

            var includedInScans = item.IsInstalled
                && SecurityScannerVisibility.CanSelectForRerun(item, _appOptions, _securityUserSettingsStore);
            Scanners.Add(new ScannerStatusRowViewModel(item, includedInScans));
        }

        OnPropertyChanged(nameof(InstalledScannerCount));
        OnPropertyChanged(nameof(ReadyScannerCount));
        OnPropertyChanged(nameof(IsTrivyInstalled));
        OnPropertyChanged(nameof(IsDependencyCheckInstalled));
        OnPropertyChanged(nameof(TrivyUpdateButtonToolTip));
        OnPropertyChanged(nameof(DependencyCheckUpdateButtonToolTip));
        OnPropertyChanged(nameof(DependencyCheckQuietStatusText));
        RefreshTrivyDatabaseCommand.NotifyCanExecuteChanged();
        RefreshDependencyCheckDatabaseCommand.NotifyCanExecuteChanged();
    }

    private void RefreshVulnerabilityDataTimestamps()
    {
        TrivyDataLastUpdatedText = IsTrivyInstalled
            ? ScannerDataUpdateDisplay.FormatLastVulnerabilityDataRefresh(
                _trivyDatabaseUpdateService.GetLastSuccessfulDataUpdateUtc())
            : "Install Trivy, then click Update.";
        DependencyCheckDataLastUpdatedText = ScannerDataUpdateDisplay.FormatLastVulnerabilityDataRefresh(
            _dependencyCheckDatabaseUpdateService.GetLastSuccessfulDataUpdateUtc());
        RefreshDependencyCheckUpdateBannerFromRecordedState();
        RefreshDependencyCheckUpdateBannerProperties();
        OnPropertyChanged(nameof(DependencyCheckQuietStatusText));
    }

    public int InstalledScannerCount => Scanners.Count(s => s.IsInstalled);

    public int ReadyScannerCount => Scanners.Count(s => s.IsReady);

    public bool IsDependencyCheckInstalled => Scanners.Any(s =>
        s.IsInstalled && string.Equals(s.Name, "Dependency-Check", StringComparison.OrdinalIgnoreCase));

    public string DependencyCheckQuietStatusText
    {
        get
        {
            if (!IsDependencyCheckInstalled)
            {
                return "Install Dependency-Check, then save an NVD API key and click Update.";
            }

            if (!HasNvdApiKey)
            {
                return "Save an NVD API key before updating.";
            }

            var lastUtc = _dependencyCheckDatabaseUpdateService.GetLastSuccessfulDataUpdateUtc();
            return lastUtc is null
                ? "No NVD data yet. Click Update."
                : $"NVD data updated {lastUtc.Value.ToLocalTime():g}.";
        }
    }

    [RelayCommand]
    private Task OpenSemgrepInstallPageAsync() => OpenInstallPageCoreAsync("Semgrep");

    [RelayCommand]
    private Task OpenTrivyInstallPageAsync() => OpenInstallPageCoreAsync("Trivy");

    [RelayCommand]
    private Task OpenDependencyCheckInstallPageAsync() => OpenInstallPageCoreAsync("Dependency-Check");

    [RelayCommand(CanExecute = nameof(CanRequestNvdApiKey))]
    private void OpenNvdApiKeyRequestPage()
    {
        try
        {
            _installLinkService.OpenUri(SecurityScannerInstallLinks.NvdApiKeyRequestUrl);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Open link", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task OpenScannerInstallLinkAsync(string? scannerName)
    {
        if (string.IsNullOrWhiteSpace(scannerName))
        {
            return;
        }

        await OpenInstallPageCoreAsync(scannerName);
    }

    private async Task OpenInstallPageCoreAsync(string scannerName)
    {
        try
        {
            var guide = SecurityScannerInstallGuides.TryGet(scannerName);
            if (guide is not null)
            {
                var dialog = new ScannerInstallGuideDialog(guide, _installLinkService)
                {
                    Owner = DialogOwnerHelper.GetDefaultOwner()
                };
                dialog.ShowDialog();
                if (dialog.InstallCompletion is { } completion)
                {
                    await completion;
                    await RefreshAsync();
                }
                return;
            }

            _installLinkService.OpenInstallPageForScanner(scannerName);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Install guide", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    [RelayCommand(CanExecute = nameof(CanRefreshTrivyDatabase))]
    private async Task RefreshTrivyDatabaseAsync()
    {
        try
        {
            IsTrivyUpdateBusy = true;
            TrivyMaintenanceMessage = "Updating Trivy vulnerability database…";

            var result = await _trivyDatabaseUpdateService.UpdateDatabaseAsync(force: true);

            TrivyMaintenanceMessage = result.Message ?? result.Outcome.ToString();
            RefreshVulnerabilityDataTimestamps();
            if (result.Outcome == TrivyDatabaseUpdateOutcome.Failed)
            {
                AppMessageBox.Show(
                    TrivyMaintenanceMessage,
                    "Trivy database update",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            TrivyMaintenanceMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Trivy database update", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsTrivyUpdateBusy = false;
        }
    }

    private bool CanRefreshTrivyDatabase() => IsTrivyInstalled && !IsTrivyUpdateBusy;

    private bool _isDependencyCheckUpdateBusy;

    public bool IsDependencyCheckUpdateBusy
    {
        get => _isDependencyCheckUpdateBusy;
        private set
        {
            if (SetProperty(ref _isDependencyCheckUpdateBusy, value))
            {
                RefreshDependencyCheckDatabaseCommand.NotifyCanExecuteChanged();
                RefreshDependencyCheckUpdateBannerProperties();
                OnPropertyChanged(nameof(IsDependencyCheckUpdateProgressIndeterminate));
                OnPropertyChanged(nameof(ShowDependencyCheckIdleNote));
            }
        }
    }

    public bool IsDependencyCheckUpdateProgressIndeterminate =>
        IsDependencyCheckUpdateBusy && _dependencyCheckUpdateProgressValue is null;

    private double? _dependencyCheckUpdateProgressValue;

    public double DependencyCheckUpdateProgressValue =>
        _dependencyCheckUpdateProgressValue ?? 0;

    private void SetDependencyCheckUpdateProgressValue(double? value)
    {
        if (_dependencyCheckUpdateProgressValue == value)
        {
            return;
        }

        _dependencyCheckUpdateProgressValue = value;
        OnPropertyChanged(nameof(DependencyCheckUpdateProgressValue));
        OnPropertyChanged(nameof(IsDependencyCheckUpdateProgressIndeterminate));
    }

    public bool HasRecordedDependencyCheckDataRefresh =>
        _dependencyCheckDatabaseUpdateService.GetLastSuccessfulDataUpdateUtc() is not null;

    private string _dependencyCheckDataUpdateBannerText =
        "No successful update yet. Click Update after Java and your NVD key are ready.";

    public string DependencyCheckDataUpdateBannerText
    {
        get => _dependencyCheckDataUpdateBannerText;
        private set => SetProperty(ref _dependencyCheckDataUpdateBannerText, value);
    }

    private string _dependencyCheckMaintenanceMessage = string.Empty;

    public string DependencyCheckMaintenanceMessage
    {
        get => _dependencyCheckMaintenanceMessage;
        private set
        {
            if (SetProperty(ref _dependencyCheckMaintenanceMessage, value))
            {
                OnPropertyChanged(nameof(HasDependencyCheckMaintenanceDetail));
                OnPropertyChanged(nameof(ShowDependencyCheckIdleNote));
            }
        }
    }

    public bool HasDependencyCheckMaintenanceDetail => !string.IsNullOrWhiteSpace(DependencyCheckMaintenanceMessage);

    public bool ShowDependencyCheckIdleNote =>
        !IsDependencyCheckUpdateBusy && HasDependencyCheckMaintenanceDetail;

    [RelayCommand(CanExecute = nameof(CanRefreshDependencyCheckDatabase))]
    private async Task RefreshDependencyCheckDatabaseAsync()
    {
        try
        {
            IsDependencyCheckUpdateBusy = true;
            SetDependencyCheckUpdateProgressValue(null);
            var startedUtc = DateTime.UtcNow;
            DependencyCheckDataUpdateBannerText =
                "Update in progress — the Update button stays disabled until this finishes.";
            DependencyCheckMaintenanceMessage =
                "Starting NVD data download… first run often takes 10–60 minutes (up to 1 hour max).";

            var result = await _dependencyCheckDatabaseUpdateService.UpdateDatabaseAsync(force: true);

            var elapsed = DateTime.UtcNow - startedUtc;

            RefreshVulnerabilityDataTimestamps();
            if (result.Outcome == TrivyDatabaseUpdateOutcome.Succeeded)
            {
                var completedUtc = result.CompletedUtc ?? DateTime.UtcNow;
                DependencyCheckDataUpdateBannerText =
                    $"Update succeeded — NVD data is ready on this PC ({completedUtc.ToLocalTime():g} local).";
                DependencyCheckMaintenanceMessage = elapsed.TotalMinutes >= 1
                    ? $"Finished in about {elapsed.TotalMinutes:F0} minutes."
                    : "Finished.";

                AppMessageBox.Show(
                    ScannerDataUpdateDisplay.FormatSuccessDialogMessage(completedUtc, elapsed),
                    "Dependency-Check — update succeeded",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            else
            {
                DependencyCheckDataUpdateBannerText = "Update did not complete successfully.";
                DependencyCheckMaintenanceMessage = result.Message ?? result.Outcome.ToString();
                AppMessageBox.Show(
                    UserDialogSummary.TruncateForDialog(DependencyCheckMaintenanceMessage),
                    "Dependency-Check — update failed",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            DependencyCheckDataUpdateBannerText = "Update did not complete successfully.";
            DependencyCheckMaintenanceMessage = ex.Message;
            AppMessageBox.Show(
                ex.Message,
                "Dependency-Check — update failed",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsDependencyCheckUpdateBusy = false;
            SetDependencyCheckUpdateProgressValue(null);
        }
    }

    private void ApplyDependencyCheckUpdateProgress(DependencyCheckUpdateProgress progress)
    {
        void Apply()
        {
            if (!string.IsNullOrWhiteSpace(progress.StatusLine))
            {
                DependencyCheckDataUpdateBannerText = progress.StatusLine;
            }

            if (!string.IsNullOrWhiteSpace(progress.DetailLine))
            {
                DependencyCheckMaintenanceMessage = progress.DetailLine;
            }

            SetDependencyCheckUpdateProgressValue(progress.PercentComplete);
        }

        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            Apply();
            return;
        }

        dispatcher.InvokeAsync(Apply, DispatcherPriority.Background);
    }

    private void RefreshDependencyCheckUpdateBannerFromRecordedState()
    {
        if (IsDependencyCheckUpdateBusy)
        {
            return;
        }

        var lastUtc = _dependencyCheckDatabaseUpdateService.GetLastSuccessfulDataUpdateUtc();
        DependencyCheckDataUpdateBannerText = lastUtc is null
            ? "No successful update yet. Click Update after Java and your NVD key are ready."
            : $"Update succeeded — NVD data is ready on this PC ({lastUtc.Value.ToLocalTime():g} local).";
    }

    private void RefreshDependencyCheckUpdateBannerProperties()
    {
        OnPropertyChanged(nameof(HasRecordedDependencyCheckDataRefresh));
    }

    private void HookDependencyCheckUpdateSession()
    {
        if (_dependencyCheckUpdateHooked)
        {
            if (_dependencyCheckDatabaseUpdateService.IsUpdateInProgress && !IsDependencyCheckUpdateBusy)
            {
                IsDependencyCheckUpdateBusy = true;
            }

            return;
        }

        _dependencyCheckUpdateHooked = true;
        _dependencyCheckDatabaseUpdateService.UpdateProgressChanged += (_, progress) =>
        {
            if (!_dependencyCheckDatabaseUpdateService.IsUpdateInProgress)
            {
                return;
            }

            if (!IsDependencyCheckUpdateBusy)
            {
                IsDependencyCheckUpdateBusy = true;
            }

            ApplyDependencyCheckUpdateProgress(progress);
        };
        _dependencyCheckDatabaseUpdateService.UpdateCompleted += (_, _) =>
            ApplyDependencyCheckUpdateCompleted();

        if (!_dependencyCheckDatabaseUpdateService.IsUpdateInProgress)
        {
            return;
        }

        IsDependencyCheckUpdateBusy = true;
        if (_dependencyCheckDatabaseUpdateService.CurrentUpdateProgress is { } snapshot)
        {
            ApplyDependencyCheckUpdateProgress(snapshot);
        }
        else
        {
            DependencyCheckDataUpdateBannerText = "Update still running.";
            DependencyCheckMaintenanceMessage =
                "The NVD download continues in the background. Progress stays on this page until it finishes.";
        }
    }

    private void ApplyDependencyCheckUpdateCompleted()
    {
        void Apply()
        {
            IsDependencyCheckUpdateBusy = false;
            SetDependencyCheckUpdateProgressValue(null);
            RefreshVulnerabilityDataTimestamps();
        }

        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            Apply();
            return;
        }

        dispatcher.InvokeAsync(Apply, DispatcherPriority.Background);
    }

    private bool CanRefreshDependencyCheckDatabase() =>
        IsDependencyCheckUpdateAvailable
        && HasNvdApiKey
        && !IsDependencyCheckUpdateBusy
        && !_dependencyCheckDatabaseUpdateService.IsUpdateInProgress;
}

public sealed class ScannerStatusRowViewModel(ScannerStatusItem item, bool includedInScans)
{
    public string Name { get; } = item.Name;
    public bool IsInstalled { get; } = item.IsInstalled;
    public bool IncludedInScans { get; } = includedInScans;
    public bool IsReady => IsInstalled && IncludedInScans;
    public bool ShowInstallLink =>
        !IsInstalled && SecurityScannerInstallLinks.TryGetInstallUrl(Name) is not null;
    public bool ShowIncludeInScansToggle =>
        IsInstalled && string.Equals(Name, "Dependency-Check", StringComparison.OrdinalIgnoreCase);

    public string InstallToolTip
    {
        get
        {
            var url = SecurityScannerInstallLinks.TryGetInstallUrl(Name);
            return string.IsNullOrWhiteSpace(url)
                ? "Open the install guide."
                : $"Open the install guide ({url})";
        }
    }

    public string StatusLabel =>
        !IsInstalled ? (ExecutablePath is null ? "Not installed" : "Unavailable") : IncludedInScans ? "Ready" : "Installed";

    public string? Version { get; } = item.Version;

    public string VersionDisplay =>
        string.IsNullOrWhiteSpace(Version) ? "—" : Version;

    public string? ExecutablePath { get; } = item.ExecutablePath;
    public string ExecutableLocationDisplay => !string.IsNullOrWhiteSpace(ExecutablePath)
        ? ExecutablePath
        : "No executable detected for this Windows account.";

    public string Details
    {
        get
        {
            if (!IsInstalled)
            {
                return "Click Install.";
            }

            if (!IncludedInScans)
            {
                return "Turn on Use in scans to run it during a full scan.";
            }

            var message = item.StatusMessage?.Trim();
            if (string.IsNullOrWhiteSpace(message))
            {
                return "Included in scans.";
            }

            if (!string.IsNullOrWhiteSpace(Version))
            {
                message = message.Replace($" · {Version}", string.Empty, StringComparison.Ordinal);
            }

            message = message.Trim();
            return message.Length > 96 ? "Included in scans." : message;
        }
    }
}
