using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Domain.Entities;
using Microsoft.Extensions.Options;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class MonitoredFoldersViewModel : ViewModelBase
{
    private readonly ITargetScannerSettingsStore _targetScanners;
    private bool _loadingScannerChoices;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScannerScopeLabel), nameof(CanChooseScanners))]
    private bool _isCheckingScannerAvailability;

    public string ScannerScopeLabel => IsCheckingScannerAvailability
        ? "Checking installed security scanners…"
        : SelectedTarget is null ? "Select a folder to choose security scanners" : $"Security scanners for: {SelectedTarget.Name}";
    public bool CanChooseScanners => SelectedTarget is not null && !IsBusy && !IsCheckingScannerAvailability;

    private readonly IMonitoredTargetService _targetService;
    private readonly IBaselineService _baselineService;
    private readonly IFindingReviewService _findingReviews;
    private readonly IRemediationHistoryService _remediationHistory;
    private readonly IIntegrityScanService _scanService;
    private readonly IFolderPickerService _folderPickerService;
    private readonly IFolderExplorerService _folderExplorerService;
    private readonly IFtpSyncService _ftpSyncService;
    private readonly IGitHubImportService _gitHubImportService;
    private readonly ISourceProfileService _sourceProfileService;
    private readonly INavigationService _navigationService;
    private readonly ScanNavigationState _scanNavigationState;
    private readonly VulnerabilitiesNavigationState _vulnerabilitiesNavigationState;
    private readonly ISecurityScannerDiscoveryService _scannerDiscoveryService;
    private readonly ISecurityUserSettingsStore _securityUserSettingsStore;
    private readonly ILicenseWorkGate _licenseWork;
    private readonly IntegrityGuardOptions _appOptions;
    private List<MonitoredTargetItemViewModel> _allTargets = [];

    public MonitoredFoldersViewModel(
        IMonitoredTargetService targetService,
        ITargetScannerSettingsStore targetScanners,
        IBaselineService baselineService,
        IIntegrityScanService scanService,
        ISecurityScannerDiscoveryService scannerDiscoveryService,
        ISecurityUserSettingsStore securityUserSettingsStore,
        IOptions<IntegrityGuardOptions> appOptions,
        IFtpSyncService ftpSyncService,
        IGitHubImportService gitHubImportService,
        ISourceProfileService sourceProfileService,
        IFolderPickerService folderPickerService,
        IFolderExplorerService folderExplorerService,
        INavigationService navigationService,
        ScanNavigationState scanNavigationState,
        IRemediationHistoryService remediationHistory, IFindingReviewService findingReviews,
        VulnerabilitiesNavigationState vulnerabilitiesNavigationState,
        ILicenseWorkGate licenseWork)
    {
        _targetService = targetService;
        _targetScanners = targetScanners;
        _baselineService = baselineService;
        _findingReviews = findingReviews;
        _remediationHistory = remediationHistory;
        _scanService = scanService;
        _scannerDiscoveryService = scannerDiscoveryService;
        _securityUserSettingsStore = securityUserSettingsStore;
        _licenseWork = licenseWork;
        _appOptions = appOptions.Value;
        _ftpSyncService = ftpSyncService;
        _gitHubImportService = gitHubImportService;
        _sourceProfileService = sourceProfileService;
        _folderPickerService = folderPickerService;
        _folderExplorerService = folderExplorerService;
        _navigationService = navigationService;
        _scanNavigationState = scanNavigationState;
        _vulnerabilitiesNavigationState = vulnerabilitiesNavigationState;
        TargetsPager.PageChanged += () => GridPaginationApplier.Apply(Targets, _allTargets, TargetsPager);
        _ = LoadAsync();
    }

    public GridPaginationViewModel TargetsPager { get; } = new();

    public ObservableCollection<MonitoredTargetItemViewModel> Targets { get; } = [];
    public ObservableCollection<MonitoredFolderSecurityScannerOptionViewModel> SecurityScannerOptions { get; } = [];

    [ObservableProperty]
    private MonitoredTargetItemViewModel? _selectedTarget;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand(CanExecute = nameof(CanDisableSelectedFolder))]
    private async Task DisableSelectedFolderAsync() => await SetSelectedFolderEnabledAsync(false);

    [RelayCommand(CanExecute = nameof(CanEnableSelectedFolder))]
    private async Task EnableSelectedFolderAsync() => await SetSelectedFolderEnabledAsync(true);

    private async Task SetSelectedFolderEnabledAsync(bool isEnabled)
    {
        if (SelectedTarget is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _targetService.SetEnabledAsync(SelectedTarget.Id, isEnabled);
            StatusMessage = isEnabled
                ? $"Enabled {SelectedTarget.Name}."
                : $"Disabled {SelectedTarget.Name} — it will be skipped by Run All Scans.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(
                ex.Message,
                isEnabled ? "Enable Folder" : "Disable Folder",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenSelectedFolder))]
    private void OpenSelectedFolder()
    {
        if (SelectedTarget is null)
        {
            return;
        }

        try
        {
            _folderExplorerService.OpenFolder(SelectedTarget.RootPath);
            StatusMessage = $"Opened folder: {SelectedTarget.Name}";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(
                ex.Message,
                "Open Folder",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
        }
    }

    private bool CanOpenSelectedFolder() => SelectedTarget is not null;

    [RelayCommand]
    private async Task AddFromGitHubAsync()
    {
        if (!AllowNewWork("GitHub Import")) return;
        var dialog = new GitHubImportDialog(_gitHubImportService, _folderPickerService, _sourceProfileService)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return;
        }

        Guid? addedTargetId = null;
        try
        {
            IsBusy = true;
            StatusMessage = "Adding monitored folder from GitHub...";
            var target = await _targetService.AddAsync(dialog.Result);
            addedTargetId = target.Id;
            if (dialog.SelectedGitHubProfileId is Guid gitHubProfileId)
            {
                await _sourceProfileService.UpdateTargetSourceLinksAsync(new UpdateMonitoredTargetSourceLinksRequest
                {
                    MonitoredTargetId = target.Id,
                    GitHubProfileId = gitHubProfileId
                });
            }

            StatusMessage = "GitHub import complete. Scan for vulnerabilities now, or create a baseline to monitor file changes.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "GitHub Import", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        }
        if (addedTargetId is Guid id)
            await OfferBaselineForAddedFolderAsync(id, dialog.Result.Name, dialog.Result.RootPath);
    }

    [RelayCommand(CanExecute = nameof(CanActOnSelectedTarget))]
    private async Task RenameFolderAsync()
    {
        if (SelectedTarget is not { } selected) return;

        IsBusy = true;
        try
        {
            var dialog = new RenameMonitoredFolderDialog(selected.Name)
                { Owner = DialogOwnerHelper.GetDefaultOwner() };
            if (dialog.ShowDialog() != true || dialog.DisplayName == selected.Name) return;

            await _targetService.RenameAsync(selected.Id, dialog.DisplayName);
            await LoadAsync();
            StatusMessage = $"Folder display name changed to '{dialog.DisplayName}'.";
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Rename monitored folder", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanActOnSelectedTarget))]
    private async Task ManageExclusionsAsync()
    {
        if (SelectedTarget is not { } selected) return;

        IsBusy = true;
        try
        {
            var target = await _targetService.GetByIdAsync(selected.Id)
                ?? throw new InvalidOperationException("This monitored folder no longer exists.");
            var dialog = new FolderExclusionsDialog(target) { Owner = DialogOwnerHelper.GetDefaultOwner() };
            if (dialog.ShowDialog() != true) return;

            await _targetService.SetExclusionsAsync(target.Id, dialog.Patterns);
            StatusMessage = $"Exclusions saved for '{target.Name}'.";
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Manage exclusions", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanActOnSelectedTarget))]
    private async Task LinkSourceProfilesAsync()
    {
        if (SelectedTarget is null)
        {
            return;
        }

        var dialog = new TargetSourceLinksDialog(_sourceProfileService, SelectedTarget.Id, SelectedTarget.Name)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() == true)
        {
            StatusMessage = $"Updated source profile links for '{SelectedTarget.Name}'.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanActOnSelectedTarget))]
    private async Task SyncFromFtpAsync()
    {
        if (SelectedTarget is not { } target)
        {
            return;
        }

        var dialog = new FtpDownloadDialog(
            _ftpSyncService,
            _folderPickerService,
            _sourceProfileService,
            new FtpSyncToMonitoredTargetOptions
            {
                MonitoredTargetId = target.Id,
                TargetDisplayName = target.Name,
                LocalRootPath = target.RootPath
            })
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() != true || dialog.SyncResult is null)
        {
            return;
        }

        var links = await _sourceProfileService.GetTargetSourceLinksAsync(target.Id);
        await _sourceProfileService.UpdateTargetSourceLinksAsync(new UpdateMonitoredTargetSourceLinksRequest
        {
            MonitoredTargetId = target.Id,
            FtpProfileId = dialog.SelectedFtpProfileId ?? links?.FtpProfileId,
            FtpRemoteRootPath = dialog.LastRemoteRoot ?? links?.FtpRemoteRootPath,
            GitHubProfileId = links?.GitHubProfileId
        });

        var downloaded = dialog.SyncResult.FilesDownloaded;
        var skipped = dialog.SyncResult.FilesSkipped;
        StatusMessage = $"FTP sync into '{target.Name}': {downloaded} file(s) downloaded"
            + (skipped > 0 ? $", {skipped} skipped." : ".")
            + " Run Scan now to compare to baseline.";

        var runScan = AppMessageBox.Show(
            $"Downloaded {downloaded} file(s) into '{target.Name}'.\n\nRun an integrity scan now to see changes vs your baseline?",
            "FTP sync complete",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);

        if (runScan == System.Windows.MessageBoxResult.Yes)
        {
            await RunIntegrityScanAsync();
        }
    }

    [RelayCommand]
    private async Task AddFromFtpAsync()
    {
        var dialog = new FtpDownloadDialog(_ftpSyncService, _folderPickerService, _sourceProfileService)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return;
        }

        Guid? addedTargetId = null;
        try
        {
            IsBusy = true;
            StatusMessage = "Adding monitored folder from FTP download...";
            var added = await _targetService.AddAsync(dialog.Result);
            addedTargetId = added.Id;
            StatusMessage = "Folder added. Scan for vulnerabilities now, or create a baseline to monitor file changes.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "FTP Download", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        }
        if (addedTargetId is Guid id)
            await OfferBaselineForAddedFolderAsync(id, dialog.Result.Name, dialog.Result.RootPath);
    }

    private async Task OfferBaselineForAddedFolderAsync(Guid id, string name, string path)
    {
        var addedIndex = _allTargets.FindIndex(t => t.Id == id);
        if (addedIndex >= 0) TargetsPager.PageIndex = addedIndex / TargetsPager.PageSize;
        SelectedTarget = _allTargets.FirstOrDefault(t => t.Id == id);
        if (SelectedTarget is null) return;
        var next = new FolderAddedDialog(name, path)
        { Owner = DialogOwnerHelper.GetDefaultOwner() };
        if (next.ShowDialog() == true)
            await CreateBaselineAsync();
        else if (next.ScanForVulnerabilitiesRequested)
            OpenVulnerabilityScan();
    }

    [RelayCommand(CanExecute = nameof(CanOpenVulnerabilityScan))]
    private void OpenVulnerabilityScan()
    {
        if (SelectedTarget is not { IsEnabled: true } target) return;
        _vulnerabilitiesNavigationState.PendingScanTargetId = target.Id;
        _navigationService.NavigateTo("Vulnerabilities");
    }

    private bool CanOpenVulnerabilityScan() => SelectedTarget is { IsEnabled: true } && !IsBusy;

    private bool AllowNewWork(string title)
    {
        try
        {
            _licenseWork.ThrowIfNewWorkBlocked();
            return true;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, title, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return false;
        }
    }

    [RelayCommand]
    private async Task AddFolderAsync()
    {
        if (!AllowNewWork("Add Folder")) return;
        var dialog = new AddMonitoredFolderDialog(_folderPickerService)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return;
        }

        Guid? addedTargetId = null;
        try
        {
            IsBusy = true;
            StatusMessage = "Adding monitored folder...";
            var target = await _targetService.AddAsync(dialog.Result);
            addedTargetId = target.Id;
            StatusMessage = "Folder added. Scan for vulnerabilities now, or create a baseline to monitor file changes.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Add Folder", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        }
        if (addedTargetId is Guid id)
            await OfferBaselineForAddedFolderAsync(id, dialog.Result.Name, dialog.Result.RootPath);
    }

    [RelayCommand(CanExecute = nameof(CanActOnSelectedTarget))]
    private async Task CreateBaselineAsync()
    {
        if (SelectedTarget is null)
        {
            return;
        }
        if (!AllowNewWork("Create Baseline")) return;

        var target = SelectedTarget;
        BaselineSecurityReviewSummary securityReview;
        try { IsBusy = true; securityReview = await _findingReviews.GetBaselineSummaryAsync(target.Id); }
        catch (Exception ex) { StatusMessage = ex.Message; return; }
        finally { IsBusy = false; }
        var confirm = new CreateBaselineDialog(target, securityReview)
        { Owner = DialogOwnerHelper.GetDefaultOwner() };
        if (confirm.ShowDialog() != true) return;
        var progressWindow = new OperationProgressWindow("Creating Baseline")
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        try
        {
            IsBusy = true;
            using (new OwnerModalScope(progressWindow.Owner))
            {
                progressWindow.Show();
                progressWindow.Activate();

                StatusMessage = $"Creating baseline for {target.Name}...";

                var baseline = await _baselineService.CreateBaselineAsync(
                    target.Id,
                    $"Baseline {DateTime.Now:g}",
                    progressWindow.Progress,
                    progressWindow.CancellationToken,
                    storeFileCopies: confirm.KeepFileCopies);

                StatusMessage = $"Baseline created: {baseline.FileCount} files. Next: choose Scan Now → Scan Selected Folder to check for changes.";
            }

            await LoadAsync();
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Baseline creation cancelled.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Create Baseline", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            progressWindow.Close();
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRunAllScans))]
    private async Task RunAllIntegrityScansAsync()
    {
        if (!AllowNewWork("Run All Scans")) return;
        var scannable = _allTargets.Where(t => t.IsEnabled && t.HasActiveBaseline).ToList();
        if (scannable.Count == 0)
        {
            AppMessageBox.Show(
                "No enabled folders have an active baseline. Enable a folder and create a baseline before scanning.",
                "Run All Scans",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
            return;
        }

        var owner = DialogOwnerHelper.GetDialogOwner();
        IntegrityScanProgressSession? session = null;
        var navigatedToResults = false;
        Scan? lastScan = null;
        var totalChanges = 0;
        var scannedCount = 0;

        try
        {
            IsBusy = true;

            using (new OwnerModalScope(owner))
            {
                for (var index = 0; index < scannable.Count; index++)
                {
                    var target = scannable[index];
                    var scanOptions = BuildIntegrityScanOptions(target);
                    session?.Dispose();
                    session = new IntegrityScanProgressSession(
                        owner,
                        $"Scanning {target.Name} ({index + 1} of {scannable.Count})",
                        target.Name,
                        scanOptions.SecurityScannerNamesToRun);
                    session.Show();
                    StatusMessage = $"Scanning {target.Name} ({index + 1}/{scannable.Count})...";

                    lastScan = await _scanService.RunScanAsync(
                        target.Id,
                        session.FileProgress,
                        scanOptions,
                        session.SecurityProgress,
                        session.CancellationToken);

                    scannedCount++;
                    totalChanges += lastScan.AddedCount + lastScan.ModifiedCount + lastScan.DeletedCount
                        + lastScan.RenamedCount + lastScan.PermissionChangedCount;

                    if (scanOptions.SecurityScannerNamesToRun is not { Count: > 0 })
                    {
                        session.MarkFilePhaseCompleted(
                            lastScan.ErrorCount > 0
                                ? $"Partial results — {lastScan.ErrorCount} file error(s) in this folder. Review scan results."
                                : index == scannable.Count - 1
                                ? $"Complete — {scannedCount} folder(s), {totalChanges} total change(s)."
                                : $"Folder complete — continuing ({index + 1}/{scannable.Count}).");
                        await Task.Delay(400);
                    }
                    else
                    {
                        await session.WaitForSecurityDismissAsync();
                    }
                }
            }

            if (lastScan is not null)
            {
                _scanNavigationState.PendingScanId = lastScan.Id;
            }

            _navigationService.NavigateTo("Scans");
            navigatedToResults = true;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = scannedCount == 0
                ? "All scans cancelled."
                : $"Cancelled after {scannedCount} of {scannable.Count} folder(s).";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Run All Scans", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            session?.Dispose();
            IsBusy = false;

            if (!navigatedToResults)
            {
                await LoadAsync();
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanRunScanOnSelectedTarget))]
    private Task RunIntegrityScanAsync() => RunIntegrityScanCoreAsync(false);

    [RelayCommand(CanExecute = nameof(CanRunScanOnSelectedTarget))]
    private Task ReviewBaselineChangesAsync() => RunIntegrityScanCoreAsync(true);

    private async Task RunIntegrityScanCoreAsync(bool reviewOnly)
    {
        if (SelectedTarget is null)
        {
            return;
        }
        if (!AllowNewWork(reviewOnly ? "Review changes" : "Scan Now")) return;

        var scanOptions = reviewOnly ? new IntegrityScanOptions() : BuildIntegrityScanOptions(SelectedTarget);
        var owner = DialogOwnerHelper.GetDialogOwner();
        IntegrityScanProgressSession? session = null;
        var navigatedToResults = false;

        try
        {
            IsBusy = true;

            Scan scan;
            using (new OwnerModalScope(owner))
            {
                session = new IntegrityScanProgressSession(
                    owner,
                    "Running Integrity Scan",
                    SelectedTarget.Name,
                    scanOptions.SecurityScannerNamesToRun);
                session.Show();

                StatusMessage = $"Scanning {SelectedTarget.Name}...";

                scan = await _scanService.RunScanAsync(
                    SelectedTarget.Id,
                    session.FileProgress,
                    scanOptions,
                    session.SecurityProgress,
                    session.CancellationToken);

                var changeCount = scan.AddedCount + scan.ModifiedCount + scan.DeletedCount
                    + scan.RenamedCount + scan.PermissionChangedCount;

                var completionMessage = scan.ErrorCount > 0
                    ? $"Partial results — {scan.ErrorCount} file error(s). Review scan results before interpreting counts."
                    : changeCount == 0
                    ? $"Complete — no changes ({scan.UnchangedCount} unchanged)."
                    : $"Complete — {changeCount} change(s) detected.";

                if (scanOptions.SecurityScannerNamesToRun is not { Count: > 0 })
                {
                    session.MarkFilePhaseCompleted(completionMessage);
                    await Task.Delay(600);
                }
                else
                {
                    await session.WaitForSecurityDismissAsync();
                }
            }

            _scanNavigationState.PendingScanId = scan.Id;
            _navigationService.NavigateTo("Scans");
            navigatedToResults = true;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Integrity scan cancelled.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Integrity Scan", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            session?.Dispose();
            IsBusy = false;

            if (!navigatedToResults)
            {
                await LoadAsync();
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanActOnSelectedTarget))]
    private async Task RemoveFolderAsync()
    {
        if (SelectedTarget is null)
        {
            return;
        }

        var confirm = AppMessageBox.Show(
            $"Remove monitored folder '{SelectedTarget.Name}'?",
            "Confirm Remove",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _targetService.RemoveAsync(SelectedTarget.Id);
            StatusMessage = "Folder removed.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Remove Folder", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedTargetChanged(MonitoredTargetItemViewModel? value)
    {
        LoadSelectedScannerChoices();
        OnPropertyChanged(nameof(ScannerScopeLabel));
        OnPropertyChanged(nameof(CanChooseScanners));
        CreateBaselineCommand.NotifyCanExecuteChanged();
        RunIntegrityScanCommand.NotifyCanExecuteChanged();
        OpenVulnerabilityScanCommand.NotifyCanExecuteChanged();
        ReviewBaselineChangesCommand.NotifyCanExecuteChanged();
        RunAllIntegrityScansCommand.NotifyCanExecuteChanged();
        RemoveFolderCommand.NotifyCanExecuteChanged();
        OpenSelectedFolderCommand.NotifyCanExecuteChanged();
        LinkSourceProfilesCommand.NotifyCanExecuteChanged();
        RenameFolderCommand.NotifyCanExecuteChanged();
        ManageExclusionsCommand.NotifyCanExecuteChanged();
        SyncFromFtpCommand.NotifyCanExecuteChanged();
        EnableSelectedFolderCommand.NotifyCanExecuteChanged();
        DisableSelectedFolderCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanChooseScanners));
        CreateBaselineCommand.NotifyCanExecuteChanged();
        RunIntegrityScanCommand.NotifyCanExecuteChanged();
        OpenVulnerabilityScanCommand.NotifyCanExecuteChanged();
        ReviewBaselineChangesCommand.NotifyCanExecuteChanged();
        RunAllIntegrityScansCommand.NotifyCanExecuteChanged();
        RemoveFolderCommand.NotifyCanExecuteChanged();
        OpenSelectedFolderCommand.NotifyCanExecuteChanged();
        LinkSourceProfilesCommand.NotifyCanExecuteChanged();
        RenameFolderCommand.NotifyCanExecuteChanged();
        ManageExclusionsCommand.NotifyCanExecuteChanged();
        SyncFromFtpCommand.NotifyCanExecuteChanged();
        EnableSelectedFolderCommand.NotifyCanExecuteChanged();
        DisableSelectedFolderCommand.NotifyCanExecuteChanged();
    }

    private bool CanActOnSelectedTarget() => SelectedTarget is not null && !IsBusy;

    private bool CanRunScanOnSelectedTarget() =>
        SelectedTarget is not null && !IsBusy && SelectedTarget.IsEnabled && SelectedTarget.HasActiveBaseline;

    private bool CanRunAllScans() =>
        !IsBusy && Targets.Any(t => t.IsEnabled && t.HasActiveBaseline);

    private bool CanEnableSelectedFolder() => SelectedTarget is { IsEnabled: false } && !IsBusy;

    private bool CanDisableSelectedFolder() => SelectedTarget is { IsEnabled: true } && !IsBusy;

    private IntegrityScanOptions BuildIntegrityScanOptions(MonitoredTargetItemViewModel target)
    {
        // Preserve requested names so unavailable scanners produce a visible skipped outcome.
        var names = target.SelectedScanners.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        return new IntegrityScanOptions
        {
            SecurityScannerNamesToRun = names.Count == 0 ? null : names
        };
    }

    private async Task LoadSecurityScannerOptionsAsync()
    {
        IsCheckingScannerAvailability = true;
        IReadOnlyList<ScannerStatusItem> statuses;
        try
        {
            statuses = await _scannerDiscoveryService.GetScannerStatusesAsync();
        }
        finally
        {
            IsCheckingScannerAvailability = false;
        }
        SecurityScannerOptions.Clear();

        foreach (var status in statuses.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (!status.IsInstalled || !SecurityScannerVisibility.IncludeInUi(status, _appOptions))
            {
                continue;
            }

            SecurityScannerOptions.Add(new MonitoredFolderSecurityScannerOptionViewModel(
                status.Name,
                SecurityScannerVisibility.CanSelectForRerun(status, _appOptions, _securityUserSettingsStore),
                isSelected: false));
        }
        foreach (var option in SecurityScannerOptions) option.SelectionChanged += SaveSelectedScannerChoices;
        LoadSelectedScannerChoices();
    }

    private void LoadSelectedScannerChoices()
    {
        _loadingScannerChoices = true;
        try
        {
            foreach (var option in SecurityScannerOptions)
                option.IsSelected = SelectedTarget?.SelectedScanners.Contains(option.ScannerName, StringComparer.OrdinalIgnoreCase) == true;
        }
        finally { _loadingScannerChoices = false; }
    }

    private void SaveSelectedScannerChoices()
    {
        if (_loadingScannerChoices || SelectedTarget is not { } target || IsBusy) return;
        var choices = SecurityScannerOptions.Where(o => o.IsSelected).Select(o => o.ScannerName).ToList();
        try
        {
            _targetScanners.Save(target.Id, choices);
            target.SelectedScanners = choices;
            target.RefreshScannersDisplay();
            StatusMessage = $"Scanner choices saved for '{target.Name}'. Manual scans and Agent jobs use these choices.";
        }
        catch (Exception ex) { StatusMessage = $"Could not save scanner choices: {ex.Message}"; LoadSelectedScannerChoices(); }
    }

    private async Task OnTargetScheduleInclusionChanged(MonitoredTargetItemViewModel vm)
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _targetService.SetIncludeInScheduledScansAsync(vm.Id, vm.IncludeInScheduledScans);
            StatusMessage = vm.IncludeInScheduledScans
                ? $"'{vm.Name}' will be included in Agent scheduled scans."
                : $"'{vm.Name}' will be excluded from Agent scheduled scans (manual scans unchanged).";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Agent schedule", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            await LoadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadAsync()
    {
        var selectedId = SelectedTarget?.Id;
        var baselineTargetId = _scanNavigationState.PendingCreateBaselineTargetId;
        _scanNavigationState.PendingCreateBaselineTargetId = null;
        var pendingPath = _scanNavigationState.PendingTargetRootPath;
        _scanNavigationState.PendingTargetRootPath = null;
        var reviewBaseline = _scanNavigationState.PendingBaselineReview;
        _scanNavigationState.PendingBaselineReview = false;
        TargetsPager.PrepareForNewFilter();
        var targets = await _targetService.GetAllAsync();
        var reviewTargets = await _remediationHistory.GetBaselineReviewTargetIdsAsync();

        _allTargets = [];
        foreach (var target in targets)
        {
            var activeBaseline = await _baselineService.GetActiveBaselineAsync(target.Id);
            var row = new MonitoredTargetItemViewModel(target, activeBaseline is not null, target.LastScanUtc)
            { BaselineReviewRecommended = activeBaseline is not null && reviewTargets.Contains(target.Id) };
            row.ScheduleInclusionChanged += vm => _ = OnTargetScheduleInclusionChanged(vm);
            row.SelectedScanners = _targetScanners.Get(target.Id);
            _allTargets.Add(row);
        }

        GridPaginationApplier.Apply(Targets, _allTargets, TargetsPager);
        var preferredTarget = _allTargets.FirstOrDefault(t => t.Id == baselineTargetId)
            ?? _allTargets.FirstOrDefault(t => pendingPath is not null && string.Equals(t.RootPath, pendingPath, StringComparison.OrdinalIgnoreCase))
            ?? _allTargets.FirstOrDefault(t => t.Id == selectedId) ?? Targets.FirstOrDefault();
        if (preferredTarget is not null)
            TargetsPager.PageIndex = _allTargets.IndexOf(preferredTarget) / TargetsPager.PageSize;
        SelectedTarget = preferredTarget;

        await LoadSecurityScannerOptionsAsync();

        CreateBaselineCommand.NotifyCanExecuteChanged();
        RunIntegrityScanCommand.NotifyCanExecuteChanged();
        RunAllIntegrityScansCommand.NotifyCanExecuteChanged();
        RemoveFolderCommand.NotifyCanExecuteChanged();
        OpenSelectedFolderCommand.NotifyCanExecuteChanged();
        LinkSourceProfilesCommand.NotifyCanExecuteChanged();
        RenameFolderCommand.NotifyCanExecuteChanged();
        ManageExclusionsCommand.NotifyCanExecuteChanged();
        SyncFromFtpCommand.NotifyCanExecuteChanged();
        if (reviewBaseline)
        {
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                if (pendingPath is not null && SelectedTarget is { } target &&
                    string.Equals(target.RootPath, pendingPath, StringComparison.OrdinalIgnoreCase) &&
                    CanRunScanOnSelectedTarget())
                {
                    await ReviewBaselineChangesAsync();
                }
                else
                {
                    StatusMessage = "Reviewing file changes requires an enabled monitored folder with an active baseline.";
                }
            }, System.Windows.Threading.DispatcherPriority.Loaded).Task.Unwrap();
            return;
        }
        if (_scanNavigationState.PendingAddLocalFolder)
        {
            _scanNavigationState.PendingAddLocalFolder = false;
            // Let navigation attach this page before opening its owned dialog.
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(
                AddFolderAsync, System.Windows.Threading.DispatcherPriority.Loaded).Task.Unwrap();
        }
        else if (baselineTargetId.HasValue && SelectedTarget?.Id == baselineTargetId.Value)
        {
            // Open the existing trust review after the destination page is attached.
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(
                async () =>
                {
                    if (SelectedTarget?.Id != baselineTargetId.Value)
                    {
                        StatusMessage = "Folder selection changed. Select the intended folder before creating a baseline.";
                        return;
                    }
                    await CreateBaselineAsync();
                }, System.Windows.Threading.DispatcherPriority.Loaded).Task.Unwrap();
        }
        else if (baselineTargetId.HasValue)
        {
            StatusMessage = "The requested folder no longer exists. No baseline review was opened.";
        }
    }
}

public sealed partial class MonitoredFolderSecurityScannerOptionViewModel : ObservableObject
{
    public MonitoredFolderSecurityScannerOptionViewModel(string scannerName, bool isEnabled, bool isSelected)
    {
        ScannerName = scannerName;
        IsEnabled = isEnabled;
        _isSelected = isSelected;
    }

    public event Action? SelectionChanged;
    partial void OnIsSelectedChanged(bool value) => SelectionChanged?.Invoke();

    public string ScannerName { get; }

    public string ScannerToolTip => SecurityScannerVisibility.DescribeSelection(ScannerName, IsEnabled);

    public bool IsEnabled { get; }

    [ObservableProperty]
    private bool _isSelected;
}



