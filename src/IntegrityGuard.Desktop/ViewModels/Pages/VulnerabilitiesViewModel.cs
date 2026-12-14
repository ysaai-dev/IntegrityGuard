using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Recommendations;
using IntegrityGuard.Application.Remediation;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Reporting;
using Microsoft.Extensions.Options;
using Microsoft.Win32;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class VulnerabilitiesViewModel : ViewModelBase
{
    private readonly AskAiWindowService _askAiWindows;
    private readonly IRestoreService _restoreService;
    private readonly IMonitoredTargetService _monitoredTargets;
    private readonly ILicenseWorkGate _licenseWork;
    private IReadOnlyList<IntegrityGuard.Domain.Entities.MonitoredTarget> _scanTargets = [];
    [RelayCommand(CanExecute = nameof(HasSelectedFinding))]
    private async Task AskSelectedFindingAsync()
    {
        if (SelectedFinding is not { } f) return;
        if (f.IsLikelyMalicious || PlantedFile(f))
        {
            await ContainMaliciousFileAsync(f);
            return;
        }
        await FindingRepairRouting.OpenAsync(f.SupportsAutoFix,
            () => ApplyFindingFixAsync(f),
            () => FindingRepairRouting.NeedsCurrentCheck(LastWriteUtc(f.FullPath), f.FindingsAsOfUtc)
                ? CheckFindingBeforeProposalAsync(f)
                : OpenUnchangedFindingProposal(f));
    }

    private async Task ContainMaliciousFileAsync(VulnerabilityFindingRowViewModel f)
    {
        var revert = f.CorrelatedFileChangeId is not null;
        var action = revert ? "Revert file change" : "Quarantine file";
        var detail = revert
            ? $"Revert file change undoes the recorded change to {f.RelativePath}: an added file is removed, a modified file gets its baseline version back. The current file is backed up first."
            : $"Quarantine file moves {f.RelativePath} out of the monitored folder into IntegrityGuard's restore backups and records it in Restore history.";
        var choice = AppMessageBox.Choose(
            $"{f.Title} ({f.RuleId})\n\n"
            + "This finding indicates planted code such as a web shell, backdoor or obfuscated loader. The whole file is suspect, so IntegrityGuard does not propose a code fix: editing the flagged line would leave the rest in place.\n\n"
            + detail + "\n\n"
            + "Afterwards: review other changes from the same scan to find how it was added, rotate credentials the site uses, and run the security scanners again.\n\n"
            + "Explain with yAI opens Ask yAI with this finding so it can describe what the code does. Nothing is changed.",
            "Likely malicious file", action, "Explain with yAI");
        if (choice == MessageBoxResult.No)
        {
            OpenFindingProposal(f, "Not rescanned: likely malicious file, explanation only.");
            return;
        }
        if (choice != MessageBoxResult.Yes) return;

        try
        {
            IsBusy = true;
            var result = revert
                ? await _restoreService.RestoreFileChangeAsync(f.CorrelatedFileChangeId!.Value)
                : await _restoreService.QuarantineFileAsync(f.ScanId, f.ContentRelativePath, $"{f.Title} ({f.Scanner} {f.RuleId})");
            StatusMessage = result.Status == OperationStatus.Completed
                ? $"{action} completed for {f.RelativePath}. A backup copy is listed in Restore history. Run the security scanners again to confirm."
                : $"{action} did not complete for {f.RelativePath}. See Restore history for details.";
            await RefreshAfterSecurityWorkAsync(f.ScanId, showCurrent: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or KeyNotFoundException)
        {
            StatusMessage = $"{action} failed: {ex.Message}";
            AppMessageBox.Show(StatusMessage, "Likely malicious file", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsBusy = false; }
    }

    private Task OpenUnchangedFindingProposal(VulnerabilityFindingRowViewModel f)
    {
        var status = $"Not rescanned: the file is unchanged since the scanner reported this finding ({f.ScanStartedDisplay}).";
        StatusMessage = status;
        OpenFindingProposal(f, status);
        return Task.CompletedTask;
    }

    private static DateTime? LastWriteUtc(string path)
    {
        try { return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private async Task CheckFindingBeforeProposalAsync(VulnerabilityFindingRowViewModel finding)
    {
        SecurityScanProgressWindow? window=null;
        try
        {
            IsBusy=true;
            StatusMessage="Checking the recorded finding against current files before requesting a replacement…";
            window=CreateSecurityScanProgressWindow(finding.TargetName,[finding.Scanner],StatusMessage);
            window.Title="Check current finding";window.Show();
            var status=await _verification.VerifyAsync(finding.Id,window.Progress,window.CancellationToken);
            window.ShowVerificationOutcome(status,finding.Scanner,finding.RuleId,finding.RelativePath);
            await RefreshAfterSecurityWorkAsync(finding.ScanId,showCurrent:true);
            await window.WaitUntilClosedAsync();
            switch(FindingRepairRouting.AfterVerification(status))
            {
                case FindingRepairVerification.NotDetected:
                    StatusMessage="The reporting scanner no longer detects this recorded finding in current files. No AI replacement was requested. This result is limited to that scanner/check and is not proof of overall security.";
                    return;
                case FindingRepairVerification.Cancelled:
                    StatusMessage="Current-finding check cancelled. No AI request or file change was made.";return;
                case FindingRepairVerification.StillDetected:
                    var matches=_allFindings.Where(f=>f.ScanId==finding.ScanId && f.Scanner==finding.Scanner && f.RuleId==finding.RuleId && f.RelativePath==finding.RelativePath && f.Cve==finding.Cve && f.PackageName==finding.PackageName).ToArray();
                    if(matches.Length!=1){StatusMessage="The scanner refreshed this finding. Select the exact current row before requesting a proposal.";return;}
                    OpenFindingProposal(matches[0],status);return;
                default:
                    StatusMessage="The reporting scanner could not confirm whether this finding still applies. No fix is assumed.";
                    if(AppMessageBox.Show(StatusMessage+"\n\nOpen an unverified yAI suggestion using the recorded finding and current code? Review included evidence before sending it.","Current finding not verified",MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes)
                        OpenFindingProposal(finding,status);
                    return;
            }
        }
        catch(Exception error)
        {
            StatusMessage="Current-finding check stopped: "+error.Message+" No AI request was started.";
            if(window!=null && window.IsVisible)window.Close();
        }
        finally {IsBusy=false;}
    }

    [RelayCommand(CanExecute = nameof(HasSelectedFinding))]
    private void ExplainSelectedFinding()
    {
        if (SelectedFinding is not { } finding) return;

        _askAiWindows.ShowFinding(CreateFindingSnapshot(finding),
            initialQuestion: "Explain this selected finding in plain English. Include the scanner's recorded fix and how to verify it. Distinguish recorded evidence from what still needs to be checked.",
            showReviewedExplanation: true);
    }

    private static AiFindingContext CreateFindingSnapshot(VulnerabilityFindingRowViewModel f, string? verification = null,
        bool manualAfterUnchangedAutofix = false) =>
        AiFindingContext.Create(new[]
        {
            new AiFindingField("Title", f.Title), new("Scanner", f.Scanner), new("Rule", f.RuleId),
            new("Severity", f.SeverityDisplay), new("CVE", f.Cve ?? "Not recorded"),
            new("Package", f.PackageName ?? "Not recorded"), new("Installed version", f.InstalledVersion ?? "Not recorded"),
            new("Fixed version", f.FixedVersion ?? "Not recorded"), new("Description", f.Description)
        }.Concat(ScannerEvidenceFields(f, f.IsLikelyMalicious || PlantedFile(f))).Concat(new AiFindingField[]
        {
            new("Recommendation", f.Recommendation ?? "Not recorded"), new("Relative path", f.RelativePath),
            new("Line", f.LineNumber?.ToString() ?? "Not recorded"), new("Recorded at", f.ScanStartedDisplay),
            new("Last verification", verification ?? f.VerificationStatus),
            new("Automatic fix", manualAfterUnchangedAutofix ? "Manual" : f.AutoFixDisplay)
        }));
    private void OpenFindingProposal(VulnerabilityFindingRowViewModel f, string? verification = null, bool manualAfterUnchangedAutofix = false)
    {
        _askAiWindows.ShowFinding(CreateFindingSnapshot(f, verification, manualAfterUnchangedAutofix), f.TargetRootPath, f.ContentRelativePath, f.LineNumber,findingId:f.Id,refreshFindings:()=>RefreshAfterSecurityWorkAsync(f.ScanId,showCurrent:true),
            initialQuestion: manualAfterUnchangedAutofix ? "Explain this finding and propose replacement code if a reviewed pattern fits." : null);
    }

    private static IReadOnlyList<AiFindingField> ScannerEvidenceFields(VulnerabilityFindingRowViewModel f, bool planted) =>
        (planted ? [new AiFindingField(MaliciousCodeIndicator.HandlingField, MaliciousCodeIndicator.HandlingText)] : Array.Empty<AiFindingField>())
            .Concat(FindingScannerDetails.Fields(f.Cwe, f.RuleId, f.Title, f.Description, f.PackageName, f.ScannerEvidence)).ToArray();
    private readonly IFindingReviewService _findingReviews;
    public IReadOnlyList<string> ReviewFilters { get; } = ["All review statuses", "Open", "Accepted risk", "False positive", "Review due", "Needs re-review"];
    [ObservableProperty] private string _selectedReviewFilter = "All review statuses";
    partial void OnSelectedReviewFilterChanged(string value) { FindingsPager.PrepareForNewFilter(); ApplyFindingsFilters(); ClearTableFiltersCommand.NotifyCanExecuteChanged(); }
    [ObservableProperty] private bool _showAutoFixCandidatesOnly;

    partial void OnShowAutoFixCandidatesOnlyChanged(bool value)
    {
        FindingsPager.PrepareForNewFilter();
        ApplyFindingsFilters();
        ClearTableFiltersCommand.NotifyCanExecuteChanged();
    }
    [RelayCommand(CanExecute = nameof(HasSelectedFinding))]
    private async Task ReviewFindingAsync()
    {
        if (SelectedFinding is not { } finding) return;
        var dialog = new FindingReviewDialog(finding) { Owner = DialogOwnerHelper.GetDefaultOwner() };
        if (dialog.ShowDialog() != true) return;
        try
        {
            IsBusy = true;
            await _findingReviews.SetDecisionAsync(finding.Id, dialog.ReviewStatus, dialog.Reason, dialog.ReviewDate);
            await LoadFindingsAsync();
            StatusMessage = "Review decision saved. Scanner findings, severity and baseline remain unchanged.";
        }
        catch (Exception ex) { StatusMessage = ex.Message; AppMessageBox.Show(ex.Message, "Manual review", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { IsBusy = false; }
    }
    private bool CanMarkFalsePositives(System.Collections.IList? selection) =>
        !IsBusy && selection is { Count: > 1 };

    [RelayCommand(CanExecute = nameof(CanMarkFalsePositives))]
    private async Task MarkFalsePositivesAsync(System.Collections.IList? selection)
    {
        if (!CanMarkFalsePositives(selection)) return;
        var ids = selection!.OfType<VulnerabilityFindingRowViewModel>().Select(row => row.Id).ToArray();
        var dialog = new FindingReviewDialog(ids.Length) { Owner = DialogOwnerHelper.GetDefaultOwner() };
        if (dialog.ShowDialog() != true) return;

        try
        {
            IsBusy = true;
            await _findingReviews.MarkFalsePositivesAsync(ids, dialog.Reason);
            await LoadFindingsAsync();
            StatusMessage = $"Marked {ids.Length} selected findings as false positives.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Mark false positives", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { IsBusy = false; }
    }

    private readonly IFindingVerificationService _verification;
    [RelayCommand(CanExecute = nameof(HasSelectedFinding))]
    private async Task VerifyManualFixAsync()
    {
        if (SelectedFinding is not { } finding) return;
        SecurityScanProgressWindow? window = null;
        string? verificationStatus = null;
        try
        {
            IsBusy = true;
            StatusMessage = $"Checking the selected issue using {finding.Scanner}. This reruns the scanner against current files; it does not apply a fix.";
            window = CreateSecurityScanProgressWindow(finding.TargetName, [finding.Scanner], StatusMessage);
            window.Title = "Verify fix";
            window.Show();
            var status = await _verification.VerifyAsync(finding.Id, window.Progress, window.CancellationToken);
            verificationStatus = status;
            window.ShowVerificationOutcome(status, finding.Scanner, finding.RuleId, finding.RelativePath);
            await RefreshAfterSecurityWorkAsync(finding.ScanId, showCurrent: true);
            StatusMessage = $"{finding.Scanner}: {status}. " + (status == "Not detected in successful rescan" ? "Removed from Current findings and recorded in Fix history. Review integrity changes before creating a baseline." : "No fix confirmed. Review the result and try again after correcting the issue.");
            if (status == "Not detected in successful rescan")
            {
                _baselineReviewPath = finding.TargetRootPath;
                ShowBaselineReviewReminder = true;
            }
            await window.WaitUntilClosedAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = verificationStatus is null ? ex.Message : $"Verification result: {verificationStatus}. Refresh the findings list to reload its display: {ex.Message}";
            if (window is not null)
            {
                window.ShowVerificationOutcome(verificationStatus ?? "Verification failed - not confirmed", finding.Scanner, finding.RuleId, finding.RelativePath);
                await window.WaitUntilClosedAsync();
            }
        }
        finally { if (window?.IsVisible == true) window.Close(); IsBusy = false; }
    }
    private readonly INavigationService _navigation;
    private readonly ScanNavigationState _baselineNavigation;
    [ObservableProperty] private bool _showBaselineReviewReminder;
    private string? _baselineReviewPath;
    private bool CanReviewFixedFolder() => !IsBusy && !string.IsNullOrWhiteSpace(_baselineReviewPath);

    [RelayCommand(CanExecute = nameof(CanReviewFixedFolder))]
    private void ReviewFixedFolder()
    {
        _baselineNavigation.PendingTargetRootPath = _baselineReviewPath;
        _baselineNavigation.PendingBaselineReview = true;
        _navigation.NavigateTo("MonitoredFolders");
    }
    private readonly IVulnerabilityFindingService _findingService;
    private readonly ISecurityScannerDiscoveryService _scannerDiscoveryService;
    private readonly IFindingRemediationService _remediationService;
    private readonly ISecurityCorrelationService _correlationService;
    private readonly IRemediationRecommendationService _recommendationService;
    private readonly IRemediationHistoryService _remediationHistoryService;
    private readonly IPathSafetyService _pathSafetyService;
    private readonly IFolderExplorerService _folderExplorerService;
    private readonly IReportLauncherService _reportLauncherService;
    private readonly IntegrityGuardOptions _appOptions;
    private readonly ISecurityUserSettingsStore _securityUserSettingsStore;
    private readonly VulnerabilitiesNavigationState _vulnerabilitiesNavigationState;
    private List<VulnerabilityFindingRowViewModel> _allFindings = [];

    private List<VulnerabilityFindingRowViewModel> _filteredFindings = [];
    internal IReadOnlyList<SortDescription> FindingsSort { get; private set; } =
        [new(nameof(VulnerabilityFindingRowViewModel.SeverityRiskSortOrder), ListSortDirection.Ascending)];
    private Severity? _severitySelectionFromNavigation;
    private readonly List<VulnerabilityFindingDetailDialog> _openFindingDetailWindows = [];

    public VulnerabilitiesViewModel(
        IVulnerabilityFindingService findingService,
        ISecurityScannerDiscoveryService scannerDiscoveryService,
        IFindingRemediationService remediationService,
        ISecurityCorrelationService correlationService,
        IRemediationRecommendationService recommendationService,
        IRemediationHistoryService remediationHistoryService,
        IPathSafetyService pathSafetyService,
        IFolderExplorerService folderExplorerService,
        IReportLauncherService reportLauncherService,
        IOptions<IntegrityGuardOptions> appOptions,
        ISecurityUserSettingsStore securityUserSettingsStore,
        INavigationService navigationService,
        VulnerabilitiesNavigationState vulnerabilitiesNavigationState,
        IVulnerabilityFindingsGridPreferencesStore gridPreferencesStore,
        ScanNavigationState baselineNavigation,
        IFindingVerificationService verification,
        IFindingReviewService findingReviews, AskAiWindowService askAiWindows, IRestoreService restoreService,
        IMonitoredTargetService monitoredTargets, ILicenseWorkGate licenseWork)
    {
        _restoreService = restoreService;
        _monitoredTargets = monitoredTargets;
        _licenseWork = licenseWork;
        _askAiWindows = askAiWindows;
        _findingReviews = findingReviews;
        _verification = verification;
        _navigation = navigationService;
        _baselineNavigation = baselineNavigation;
        _findingService = findingService;
        _scannerDiscoveryService = scannerDiscoveryService;
        _appOptions = appOptions.Value;
        _securityUserSettingsStore = securityUserSettingsStore;
        _vulnerabilitiesNavigationState = vulnerabilitiesNavigationState;
        _remediationService = remediationService;
        _correlationService = correlationService;
        _recommendationService = recommendationService;
        _remediationHistoryService = remediationHistoryService;
        _pathSafetyService = pathSafetyService;
        _folderExplorerService = folderExplorerService;
        _reportLauncherService = reportLauncherService;
        navigationService.NavigationRequested += OnNavigationRequested;
        _gridPreferencesStore = gridPreferencesStore;
        InitializeGridColumnPreferences();
        FindingsPager.PageChanged += OnFindingsPageChanged;
        _ = LoadAsync();
    }

    public GridPaginationViewModel FindingsPager { get; } = new();

    public ObservableCollection<VulnerabilityScanFilterItem> ScanFilters { get; } = [];
    public ObservableCollection<VulnerabilityFindingRowViewModel> Findings { get; } = [];
    public ObservableCollection<SecurityScanRerunItem> ScansForRerun { get; } = [];
    public ObservableCollection<ScannerFilterItem> ScannerFilters { get; } = [];
    public ObservableCollection<SeverityFilterItem> SeverityFilters { get; } = [];
    public ObservableCollection<SecurityRerunScannerOptionViewModel> RerunScannerOptions { get; } = [];

    private readonly Dictionary<string, bool> _scannerSelections = new(StringComparer.OrdinalIgnoreCase);

    [RelayCommand]
    private void OpenScannerSettings()
    {
        SettingsViewModel.ShowSecurityOnNextVisit();
        _navigation.NavigateTo("Settings");
    }


    [ObservableProperty]
    private VulnerabilityScanFilterItem? _selectedScanFilter;

    [ObservableProperty]
    private ScannerFilterItem? _selectedScannerFilter;

    [ObservableProperty]
    private SeverityFilterItem? _selectedSeverityFilter;

    [ObservableProperty]
    private SecurityScanRerunItem? _selectedScanForRerun;

    [ObservableProperty]
    private VulnerabilityFindingRowViewModel? _selectedFinding;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _hasFindings;

    [ObservableProperty]
    private string _findingSearchText = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _showTargetColumn;

    [ObservableProperty]
    private int _summaryDistinctFindingsCount;

    [ObservableProperty]
    private int _summaryLatestScanFindingsCount;

    [ObservableProperty]
    private int _summaryScannersSelectedCount;

    [ObservableProperty]
    private int _summaryCriticalCount;

    [ObservableProperty]
    private int _summaryHighCount;

    [ObservableProperty]
    private int _summaryMediumCount;

    [ObservableProperty]
    private int _summaryLowCount;

    [ObservableProperty]
    private int _summaryInformationalCount;

    [ObservableProperty]
    private bool _summaryShowMergedNote;

    [ObservableProperty]
    private string _summaryFilterNote = string.Empty;

    [ObservableProperty]
    private bool _showFindingsSummary;

    [ObservableProperty]
    private bool _isFindingsTableExpanded;

    [ObservableProperty]
    private string _summaryLatestScanMetricLabel = "Latest Scan";

    public string FindingsExpandButtonLabel =>
        IsFindingsTableExpanded ? "Collapse" : "Expand";

    public string FindingsExpandButtonTooltip =>
        IsFindingsTableExpanded
            ? "Return to the full Vulnerabilities page (filters, summary, and header)"
            : "Expand the findings table to use the full page";

    public string FindingsExpandIconSource =>
        IsFindingsTableExpanded
            ? "pack://application:,,,/Assets/chevron_left.svg"
            : "pack://application:,,,/Assets/chevron_right.svg";

    public string SummaryScopeDisplay =>
        SelectedScanFilter?.Display ?? "Current findings — latest successful checks";

    public bool IsSummaryCriticalFilterActive => SelectedSeverityFilter?.Severity == Severity.Critical;

    public bool IsSummaryHighFilterActive => SelectedSeverityFilter?.Severity == Severity.High;

    public bool IsSummaryMediumFilterActive => SelectedSeverityFilter?.Severity == Severity.Medium;

    public bool IsSummaryLowFilterActive => SelectedSeverityFilter?.Severity == Severity.Low;

    public ObservableCollection<SecurityScanFolderOption> ScanFolders { get; } = [];
    public ObservableCollection<SecurityScanRerunItem> FolderScanRecords { get; } = [];
    [ObservableProperty] private SecurityScanFolderOption? _selectedScanFolder;
    [ObservableProperty] private int _selectedVulnerabilityTab;
    [ObservableProperty] private string _lastScanOutcome = string.Empty;
    [ObservableProperty] private bool _isFolderScanRunning;
    [ObservableProperty] private bool _isLoadingScannerChoices;
    [ObservableProperty] private bool _isLoadingSavedFindings;
    [ObservableProperty] private bool _hasLoadedSavedFindings;
    private Guid? _lastCompletedSecurityScanId;
    public bool IsBrowsingFindings => SelectedVulnerabilityTab == 0;
    public bool IsScanningFolder => SelectedVulnerabilityTab == 1;
    public bool CanChangeScanSelection => !IsBusy;
    public bool HasCompletedSecurityScan => _lastCompletedSecurityScanId.HasValue;
    public string ScanFolderPath => SelectedScanFolder?.RootPath ?? string.Empty;

    private SecurityScanRerunItem? ResultScan => ScansForRerun.FirstOrDefault(s => s.ScanId == SelectedScanFilter?.ScanId);
    public bool HasSelectedScanResult => ResultScan is not null;
    public bool SelectedScanHasFindings => ResultScan?.ExistingFindingCount > 0;
    public bool ShowResultNextSteps => IsBrowsingFindings && !IsFindingsTableExpanded && HasSelectedScanResult;
    public string ResultNextStepsTitle => ResultScan is { } scan ? $"Security scan results for {scan.TargetName}" : string.Empty;
    public string ResultFolderPath => ResultScan?.TargetRootPath ?? string.Empty;
    public string ResultCoverageSummary => ResultScan is { } scan
        ? $"{scan.Status} · {scan.ExistingFindingCount} {(scan.ExistingFindingCount == 1 ? "finding" : "findings")} · {scan.SecurityCoverage.Summary}"
        : string.Empty;
    public string ResultNextStepsDescription => ResultScan is { } scan ? SecurityScanNextSteps.Describe(scan) : string.Empty;
    private bool CanUseResultNextSteps() => !IsBusy && ResultScan is not null;

    private void NotifyResultNextSteps()
    {
        OnPropertyChanged(nameof(HasSelectedScanResult));
        OnPropertyChanged(nameof(SelectedScanHasFindings));
        OnPropertyChanged(nameof(ShowResultNextSteps));
        OnPropertyChanged(nameof(ResultNextStepsTitle));
        OnPropertyChanged(nameof(ResultFolderPath));
        OnPropertyChanged(nameof(ResultCoverageSummary));
        OnPropertyChanged(nameof(ResultNextStepsDescription));
        ReviewResultFindingsCommand.NotifyCanExecuteChanged();
        ScanResultFolderAgainCommand.NotifyCanExecuteChanged();
        CreateBaselineFromResultsCommand.NotifyCanExecuteChanged();
        OpenResultFolderInMonitoringCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanUseResultNextSteps))]
    private async Task ReviewResultFindingsAsync()
    {
        try
        {
            IsBusy = true;
            ClearTableFilters();
            SelectedVulnerabilityTab = 0;
            await LoadFindingsAsync();
        }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanUseResultNextSteps))]
    private void ScanResultFolderAgain()
    {
        if (ResultScan is not { } scan) return;
        var folder = ScanFolders.FirstOrDefault(f => f.TargetId == scan.TargetId);
        if (folder is null)
        {
            StatusMessage = "This folder is disabled or no longer available. Enable it in Monitored Folders before scanning again.";
            return;
        }
        SelectedScanFolder = folder;
        SelectedVulnerabilityTab = 1;
    }

    [RelayCommand]
    private void OpenScanFolderNow() => SelectedVulnerabilityTab = 1;

    [RelayCommand(CanExecute = nameof(CanUseResultNextSteps))]
    private void OpenResultFolderInMonitoring()
    {
        if (ResultScan is not { } scan) return;
        _baselineNavigation.PendingTargetRootPath = scan.TargetRootPath;
        _navigation.NavigateTo("MonitoredFolders");
    }

    [RelayCommand(CanExecute = nameof(CanUseResultNextSteps))]
    private void CreateBaselineFromResults()
    {
        if (ResultScan is not { } scan) return;
        _baselineNavigation.PendingCreateBaselineTargetId = scan.TargetId;
        _baselineNavigation.PendingTargetRootPath = scan.TargetRootPath;
        _navigation.NavigateTo("MonitoredFolders");
    }

    partial void OnSelectedVulnerabilityTabChanged(int value)
    {
        if (value == 1) IsFindingsTableExpanded = false;
        OnPropertyChanged(nameof(IsBrowsingFindings));
        OnPropertyChanged(nameof(IsScanningFolder));
        NotifyResultNextSteps();
    }

    partial void OnSelectedScanFolderChanged(SecurityScanFolderOption? value)
    {
        FolderScanRecords.Clear();
        foreach (var record in ScansForRerun.Where(s => s.TargetId == value?.TargetId)) FolderScanRecords.Add(record);
        SelectedScanForRerun = FolderScanRecords.FirstOrDefault();
        OnPropertyChanged(nameof(ScanFolderPath));
        ReRunSecurityScanCommand.NotifyCanExecuteChanged();
    }

    private void RefreshScanFolders(Guid? preferredScanId = null)
    {
        var selectedId = SelectedScanFolder?.TargetId;
        var preferred = ScansForRerun.FirstOrDefault(s => s.ScanId == preferredScanId);
        ScanFolders.Clear();
        foreach (var target in _scanTargets.Where(t => t.IsEnabled).OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase))
        {
            ScanFolders.Add(new(target.Id, target.Name, target.RootPath));
        }
        SelectedScanFolder = ScanFolders.FirstOrDefault(f => f.TargetId == (preferred?.TargetId ?? selectedId)) ?? ScanFolders.FirstOrDefault();
        if (preferred is not null) SelectedScanForRerun = FolderScanRecords.FirstOrDefault(s => s.ScanId == preferred.ScanId);
        NotifyResultNextSteps();
    }

    [RelayCommand]
    private async Task ViewLastScanResultsAsync()
    {
        if (_lastCompletedSecurityScanId is not Guid scanId) return;
        SelectedScanFilter = ScanFilters.FirstOrDefault(f => f.ScanId == scanId) ?? ScanFilters.FirstOrDefault();
        ClearTableFilters();
        SelectedVulnerabilityTab = 0;
        await LoadFindingsAsync();
    }


    partial void OnIsFindingsTableExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(FindingsExpandButtonLabel));
        OnPropertyChanged(nameof(FindingsExpandButtonTooltip));
        OnPropertyChanged(nameof(FindingsExpandIconSource));
        NotifyResultNextSteps();
    }

    [RelayCommand]
    private void ToggleFindingsTableExpanded() =>
        IsFindingsTableExpanded = !IsFindingsTableExpanded;

    partial void OnSelectedScanFilterChanged(VulnerabilityScanFilterItem? value)
    {
        OnPropertyChanged(nameof(SummaryScopeDisplay));
        NotifyResultNextSteps();

        if (value is null || IsBusy)
        {
            return;
        }

        _ = LoadFindingsAsync();
    }

    partial void OnFindingSearchTextChanged(string value)
    {
        if (!IsBusy && _allFindings.Count > 0)
        {
            FindingsPager.PrepareForNewFilter();
            ApplyFindingsFilters();
        }

        ClearTableFiltersCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedScannerFilterChanged(ScannerFilterItem? value)
    {
        if (value is not null && !IsBusy && _allFindings.Count > 0)
        {
            FindingsPager.PrepareForNewFilter();
            ApplyFindingsFilters();
        }

        ClearTableFiltersCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedSeverityFilterChanged(SeverityFilterItem? value)
    {
        NotifySummarySeverityFilterActiveChanged();

        if (value is not null && !IsBusy && _allFindings.Count > 0)
        {
            FindingsPager.PrepareForNewFilter();
            ApplyFindingsFilters();
        }

        ClearTableFiltersCommand.NotifyCanExecuteChanged();
    }

    private void OnFindingsPageChanged() =>
        GridPaginationApplier.Apply(Findings, _filteredFindings, FindingsPager);

    internal void SetFindingsSort(IReadOnlyList<SortDescription> sort)
    {
        FindingsSort = sort;
        FindingsPager.PrepareForNewFilter();
        ApplyFindingsFilters();
    }

    [RelayCommand(CanExecute = nameof(CanClearTableFilters))]
    private void ClearTableFilters()
    {
        ShowAutoFixCandidatesOnly = false;
        SelectedReviewFilter = "All review statuses";
        FindingSearchText = string.Empty;
        SelectedSeverityFilter = SeverityFilters.FirstOrDefault(f => f.Severity is null)
            ?? SeverityFilters.FirstOrDefault();
        SelectedScannerFilter = ScannerFilters.FirstOrDefault(f => f.ScannerName is null)
            ?? ScannerFilters.FirstOrDefault();
    }

    private bool CanClearTableFilters() =>
        ShowAutoFixCandidatesOnly || SelectedReviewFilter != "All review statuses" ||
        !string.IsNullOrWhiteSpace(FindingSearchText)
        || SelectedSeverityFilter?.Severity is not null
        || SelectedScannerFilter?.ScannerName is not null;

    [RelayCommand(CanExecute = nameof(CanToggleSeveritySummaryFilter))]
    private void ToggleSeveritySummaryFilter(Severity severity)
    {
        if (SelectedSeverityFilter?.Severity == severity)
        {
            SelectedSeverityFilter = SeverityFilters.FirstOrDefault(f => f.Severity is null)
                ?? SeverityFilters.FirstOrDefault();
            return;
        }

        var match = SeverityFilters.FirstOrDefault(f => f.Severity == severity);
        if (match is not null)
        {
            SelectedSeverityFilter = match;
        }
    }

    private bool CanToggleSeveritySummaryFilter() => !IsBusy && _allFindings.Count > 0;

    private void NotifySummarySeverityFilterActiveChanged()
    {
        OnPropertyChanged(nameof(IsSummaryCriticalFilterActive));
        OnPropertyChanged(nameof(IsSummaryHighFilterActive));
        OnPropertyChanged(nameof(IsSummaryMediumFilterActive));
        OnPropertyChanged(nameof(IsSummaryLowFilterActive));
        ToggleSeveritySummaryFilterCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync(forceScannerRefresh: true);

    [RelayCommand(CanExecute = nameof(CanExportFindings))]
    private async Task ExportFindingsPdfAsync()
    {
        if (_filteredFindings.Count == 0)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export vulnerability findings (PDF)",
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = $"vulnerabilities_{DateTime.Now:yyyyMMdd_HHmmss}.pdf",
            AddExtension = true,
            DefaultExt = ".pdf"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var findings = _filteredFindings.ToArray();
            var filterSummary = BuildExportFilterSummary();
            var summary = BuildPdfSummary();
            var actions = await _remediationHistoryService.GetFindingActionSummariesAsync(findings.Select(row => row.Id).ToArray());
            var rows = findings.Select(row => ToReportFindingRow(row, actions.GetValueOrDefault(row.Id))).ToList();
            var pdf = VulnerabilitiesFindingsExportBuilder.BuildPdf(
                filterSummary,
                rows,
                DateTime.UtcNow,
                summary);
            File.WriteAllBytes(dialog.FileName, pdf);
            StatusMessage = $"PDF saved: {Path.GetFileName(dialog.FileName)}";
            _reportLauncherService.OpenReport(dialog.FileName);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Export PDF", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanExportFindings))]
    private async Task ExportFindingsCsvAsync()
    {
        if (_filteredFindings.Count == 0)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export vulnerability findings (Excel)",
            Filter = "CSV for Excel (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"vulnerabilities_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
            AddExtension = true,
            DefaultExt = ".csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var findings = _filteredFindings.ToArray();
            var actions = await _remediationHistoryService.GetFindingActionSummariesAsync(findings.Select(row => row.Id).ToArray());
            var rows = findings.Select(row => ToCsvRow(row, actions.GetValueOrDefault(row.Id))).ToList();
            var csv = VulnerabilitiesFindingsExportBuilder.BuildCsv(rows);
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            StatusMessage = $"CSV saved: {Path.GetFileName(dialog.FileName)} (open in Excel)";
            _reportLauncherService.OpenReport(dialog.FileName);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Export CSV", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally { IsBusy = false; }
    }

    private bool CanExportFindings() => _filteredFindings.Count > 0 && !IsBusy;

    private void NotifyExportCommandsChanged()
    {
        ExportFindingsPdfCommand.NotifyCanExecuteChanged();
        ExportFindingsCsvCommand.NotifyCanExecuteChanged();
    }

    private static ScanReportFindingRow ToReportFindingRow(VulnerabilityFindingRowViewModel row, string? actions) =>
        new()
        {
            Scanner = row.Scanner,
            Severity = row.SeverityDisplay,
            RuleId = row.RuleId,
            Title = row.Title,
            Description = row.Description,
            RelativePath = row.RelativePath,
            LineNumber = row.LineNumber,
            Cve = row.Cve,
            PackageName = row.PackageName,
            Recommendation = row.HowToFixDisplay,
            ReviewStatus = row.ReviewStatus,
            ReviewReason = row.Review.Decision?.Reason,
            ActionsTaken = actions,
            VerificationDetails = row.VerificationStatus
        };

    private static VulnerabilityFindingCsvRow ToCsvRow(VulnerabilityFindingRowViewModel row, string? actions) =>
        new()
        {
            Severity = row.SeverityDisplay,
            Scanner = row.Scanner,
            TargetName = row.TargetName,
            IntegrityScanDisplay = row.ScanStartedDisplay,
            RuleId = row.RuleId,
            Title = row.Title,
            RelativePath = row.RelativePath,
            LineNumber = row.LineNumber,
            Cve = row.Cve,
            PackageName = row.PackageName,
            InstalledVersion = row.InstalledVersion,
            FixedVersion = row.FixedVersion,
            HowToFix = row.HowToFixDisplay,
            Description = row.Description,
            ReviewStatus = row.ReviewStatus,
            ReviewReason = row.Review.Decision?.Reason,
            ActionsTaken = actions,
            LatestVerification = row.VerificationStatus
        };

    [RelayCommand(CanExecute = nameof(HasSelectedFinding))]
    private void ViewFindingDetails()
    {
        if (SelectedFinding is { } finding)
            ShowFindingDetails(finding);
    }

    private void ShowFindingDetails(VulnerabilityFindingRowViewModel finding)
    {
        PruneClosedFindingDetailWindows();

        var existing = _openFindingDetailWindows.FirstOrDefault(w => w.FindingId == finding.Id);
        if (existing is not null)
        {
            if (existing.WindowState == WindowState.Minimized)
            {
                existing.WindowState = WindowState.Normal;
            }

            existing.Activate();
            return;
        }

        var dialog = new VulnerabilityFindingDetailDialog(
            finding,
            _folderExplorerService,
            _recommendationService);

        DialogOwnerHelper.ApplyOwner(dialog);
        PositionFindingDetailWindow(dialog);

        dialog.Closed += (_, _) => _openFindingDetailWindows.Remove(dialog);
        _openFindingDetailWindows.Add(dialog);
        dialog.Show();
    }

    private void PruneClosedFindingDetailWindows() =>
        _openFindingDetailWindows.RemoveAll(w => !w.IsLoaded);

    private static void PositionFindingDetailWindow(VulnerabilityFindingDetailDialog dialog)
    {
        // Let WPF use the owner's visible bounds, including maximized windows.
        // Left/Top can retain the restored position while the owner is maximized.
        dialog.WindowStartupLocation = dialog.Owner is not null
            ? WindowStartupLocation.CenterOwner
            : WindowStartupLocation.CenterScreen;
    }

    [RelayCommand]
    private async Task ViewFixHistoryAsync()
    {
        var items = await _remediationHistoryService.GetRecentAsync();
        var dialog = new RemediationHistoryDialog(
            items,
            _folderExplorerService,
            _pathSafetyService,
            _reportLauncherService)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };
        dialog.ShowDialog();
    }

    [RelayCommand(CanExecute = nameof(HasSelectedFinding))]
    private void RevealSelectedInExplorer()
    {
        if (SelectedFinding is null)
        {
            return;
        }

        try
        {
            _folderExplorerService.RevealFile(SelectedFinding.FullPath);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Reveal in Explorer", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    private bool HasSelectedFinding() => SelectedFinding is not null && !IsBusy;

    private bool _selectedFilePlanted;

    public string SelectedFixActionLabel => SelectedFinding?.IsLikelyMalicious == true || _selectedFilePlanted ? "Contain malicious file…"
        : SelectedFinding?.SupportsAutoFix == true ? "Check and apply" : "Suggest fix with yAI";

    public string SelectedFixActionIcon => SelectedFixActionLabel == "Check and apply"
        ? "pack://application:,,,/Assets/apply_fix.svg" : "pack://application:,,,/Assets/ask_ai_white.svg";

    private static bool PlantedFile(VulnerabilityFindingRowViewModel finding)
    {
        try
        {
            if (!File.Exists(finding.FullPath)) return false;
            if (new FileInfo(finding.FullPath).Length > MaliciousContentHeuristics.MaxFileBytes) return false;
            return MaliciousContentHeuristics.Inspect(File.ReadAllText(finding.FullPath)).Count > 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    partial void OnSelectedFindingChanged(VulnerabilityFindingRowViewModel? value)
    {
        _selectedFilePlanted = value is { IsLikelyMalicious: false } && PlantedFile(value);
        OnPropertyChanged(nameof(SelectedFixActionLabel));
        OnPropertyChanged(nameof(SelectedFixActionIcon));
        AskSelectedFindingCommand.NotifyCanExecuteChanged();
        ExplainSelectedFindingCommand.NotifyCanExecuteChanged();
        ViewFindingDetailsCommand.NotifyCanExecuteChanged();
        RevealSelectedInExplorerCommand.NotifyCanExecuteChanged();
        VerifyManualFixCommand.NotifyCanExecuteChanged();
        ReviewFindingCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanReRunSecurityScan))]
    private async Task ReRunSecurityScanAsync()
    {
        if (SelectedScanFolder is null)
        {
            return;
        }
        try { _licenseWork.ThrowIfNewWorkBlocked(); }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Scan a folder now", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var folder = SelectedScanFolder;
        var scannerNames = GetSelectedRerunScannerNames();
        if (scannerNames.Count == 0)
        {
            AppMessageBox.Show(
                "Select at least one installed scanner to run.",
                "Run scanners",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
            return;
        }

        var integrityScanDisplay = "New dated security-scan record";
        var targetName = folder.Name;
        var confirmDialog = new RunSecurityScannersDialog(
            targetName,
            integrityScanDisplay,
            0,
            scannerNames)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (confirmDialog.ShowDialog() != true)
        {
            return;
        }

        SecurityScanProgressWindow? progress = null;
        var awaitUserDismiss = false;
        try
        {
            IsBusy = true;
            IsFolderScanRunning = true;
            LastScanOutcome = $"Scanning {targetName}…";
            ReRunSecurityScanCommand.NotifyCanExecuteChanged();

            progress = CreateSecurityScanProgressWindow(
                targetName,
                scannerNames,
                "Results will be saved in a new record. Previous scans remain unchanged.");

            using (new OwnerModalScope(progress.Owner))
            {
                progress.Show();
                progress.Activate();

                var result = await _findingService.RunNewSecurityScanAsync(
                    folder.TargetId,
                    scannerNames,
                    progress.Progress,
                    progress.CancellationToken);
                IsFolderScanRunning = false;
                await RefreshAfterSecurityWorkAsync(result.ScanId);

                var finish = FormatRerunFinish(result);
                StatusMessage = finish;
                LastScanOutcome = $"{targetName}: {finish}";
                _lastCompletedSecurityScanId = result.ScanId;
                OnPropertyChanged(nameof(HasCompletedSecurityScan));
                await ViewLastScanResultsAsync();
                awaitUserDismiss = true;
                await progress.WaitUntilClosedAsync();
            }
        }
        catch (OperationCanceledException)
        {
            progress?.MarkCancelled();
            StatusMessage = "Security scan cancelled.";
            LastScanOutcome = $"{targetName}: scan cancelled. Results may be incomplete.";
            if (progress is not null)
            {
                awaitUserDismiss = true;
                await progress.WaitUntilClosedAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            LastScanOutcome = $"{targetName}: scan failed. {ex.Message}";
            AppMessageBox.Show(ex.Message, "Security scan", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            if (!awaitUserDismiss)
            {
                progress?.Close();
            }

            IsFolderScanRunning = false;
            IsBusy = false;
            ReRunSecurityScanCommand.NotifyCanExecuteChanged();
        }
    }

    private bool CanReRunSecurityScan() =>
        SelectedScanFolder is not null
        && !IsBusy
        && RerunScannerOptions.Any(o => o is { IsSelected: true, IsEnabled: true });

    private IReadOnlyList<string> GetSelectedRerunScannerNames() =>
        RerunScannerOptions
            .Where(o => o is { IsSelected: true, IsEnabled: true })
            .Select(o => o.ScannerName)
            .ToList();

    private async Task<IReadOnlyList<string>> GetFixVerificationScannerNamesAsync(string findingScanner)
    {
        // Verify with the scanner that reported the finding; unrelated selected tools belong to an explicit rerun.
        var candidates = new[] { findingScanner };
        var selected = GetSelectedRerunScannerNames().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var statuses = await _scannerDiscoveryService.GetScannerStatusesAsync();
        return statuses
            .Where(status => candidates.Contains(status.Name, StringComparer.OrdinalIgnoreCase)
                && selected.Contains(status.Name)
                && SecurityScannerVisibility.CanSelectForRerun(status, _appOptions, _securityUserSettingsStore))
            .Select(status => status.Name)
            .ToList();
    }
    internal void NotifyRerunScannerSelectionChanged()
    {
        ReRunSecurityScanCommand.NotifyCanExecuteChanged();
        SummaryScannersSelectedCount = RerunScannerOptions.Count(o => o.IsSelected);
    }

    partial void OnSelectedScanForRerunChanged(SecurityScanRerunItem? value)
    {
        ReRunSecurityScanCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        MarkFalsePositivesCommand.NotifyCanExecuteChanged();
        ReviewFixedFolderCommand.NotifyCanExecuteChanged();
        NotifyResultNextSteps();
        OnPropertyChanged(nameof(CanChangeScanSelection));
        AskSelectedFindingCommand.NotifyCanExecuteChanged();
        ExplainSelectedFindingCommand.NotifyCanExecuteChanged();
        ReRunSecurityScanCommand.NotifyCanExecuteChanged();
        ViewFindingDetailsCommand.NotifyCanExecuteChanged();
        RevealSelectedInExplorerCommand.NotifyCanExecuteChanged();
        VerifyManualFixCommand.NotifyCanExecuteChanged();
        ReviewFindingCommand.NotifyCanExecuteChanged();
        ToggleSeveritySummaryFilterCommand.NotifyCanExecuteChanged();
        ClearTableFiltersCommand.NotifyCanExecuteChanged();
        NotifyExportCommandsChanged();
    }

    private async Task ApplyFindingFixAsync(VulnerabilityFindingRowViewModel finding)
    {
        if (IsBusy || !finding.SupportsAutoFix) return;
        try
        {
            IsBusy = true;
            var plan = await _remediationService.GetPlanAsync(finding.Id);
            if (!plan.CanApply)
            {
                ShowManualFixReview(finding, plan.Summary);
                return;
            }

            var confirm = new FindingRemediationConfirmDialog(plan)
            {
                Owner = DialogOwnerHelper.GetDefaultOwner()
            };
            if (confirm.ShowDialog() != true)
            {
                return;
            }

            IndeterminateProgressWindow? applyProgress = null;
            SecurityScanProgressWindow? scanProgress = null;
            var awaitScanDismiss = false;
            string? fixFailureMessage = null;
            var unchangedAutofix = false;
            var blockedBeforeApply = false;
            try
            {
                applyProgress = CreateProgressWindow(
                    "Applying fix",
                    $"{finding.Scanner} · {finding.LocationDisplay}",
                    plan.Summary);

                using (new OwnerModalScope(applyProgress.Owner))
                {
                    applyProgress.Show();
                    applyProgress.Activate();

                    var result = await _remediationService.ApplyAsync(finding.Id);
                    if (!result.Success)
                    {
                        unchangedAutofix = result.AutofixLeftFileUnchanged;
                        blockedBeforeApply = result.BlockedBeforeApply;
                        applyProgress.SetStatus(unchangedAutofix || blockedBeforeApply ? "No changes made." : "Failed.");
                        fixFailureMessage = result.Message;
                    }
                    else
                    {
                    if (result.ModifiedRelativePaths.Count > 0)
                    {
                        _baselineReviewPath = plan.TargetRootPath;
                        ShowBaselineReviewReminder = true;
                    }
                    applyProgress.Close();
                    applyProgress = null;

                    var scanItem = ScansForRerun.FirstOrDefault(s => s.ScanId == finding.ScanId);
                    SelectedScanForRerun = scanItem ?? SelectedScanForRerun;

                    var rescanNames = await GetFixVerificationScannerNamesAsync(finding.Scanner);
                    if (rescanNames.Count == 0)
                    {
                        await _remediationHistoryService.RecordRecheckAsync(result.HistoryEntryId, FixRecheckOutcome.ScannerDidNotRun);
                        await RefreshAfterSecurityWorkAsync(finding.ScanId);
                        StatusMessage = $"Fix applied. {finding.Scanner} is not selected and available; select it and open Scan a folder now to run it again, or use Verify fix on this finding.";
                        return;
                    }
                    scanProgress = CreateSecurityScanProgressWindow(
                        scanItem?.Display ?? finding.TargetName,
                        rescanNames,
                        $"Fix applied. Verifying with {finding.Scanner} to refresh its findings...");
                    scanProgress.Show();
                    scanProgress.Activate();

                    var recheck = await RecheckAppliedFixAsync(finding, rescanNames, scanProgress);
                    await _remediationHistoryService.RecordRecheckAsync(result.HistoryEntryId, recheck);
                    await RefreshAfterSecurityWorkAsync(finding.ScanId);
                    StatusMessage = $"Fix applied. Recheck: {RemediationHistoryListItem.DescribeRecheck(recheck)}. See Fix history for the edit and backup.";
                    if (recheck != FixRecheckOutcome.CouldNotConfirm)
                    {
                        awaitScanDismiss = true;
                        await scanProgress.WaitUntilClosedAsync();
                    }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                scanProgress?.MarkCancelled();
                StatusMessage = "Security scan cancelled.";
                if (scanProgress is not null)
                {
                    awaitScanDismiss = true;
                    await scanProgress.WaitUntilClosedAsync();
                }
            }
            finally
            {
                applyProgress?.Close();
                if (!awaitScanDismiss)
                {
                    scanProgress?.Close();
                }
            }

            if (fixFailureMessage is not null)
            {
                StatusMessage = fixFailureMessage;
                if (blockedBeforeApply)
                    ShowManualFixReview(finding, fixFailureMessage);
                else if (unchangedAutofix)
                {
                    if (AppMessageBox.Choose(fixFailureMessage, "No changes made", "Review manual fix", "Close") == System.Windows.MessageBoxResult.Yes)
                        OpenFindingProposal(finding, manualAfterUnchangedAutofix: true);
                }
                else
                    AppMessageBox.Show(fixFailureMessage, "Fix failed", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Fix", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
        VerifyManualFixCommand.NotifyCanExecuteChanged();
        ReviewFindingCommand.NotifyCanExecuteChanged();
        }
    }

    private void ShowManualFixReview(VulnerabilityFindingRowViewModel finding, string reason)
    {
        var answer = AppMessageBox.Choose(reason + "\n\nNo files were changed.", "Manual review needed",
            "View finding details", "Close");
        if (answer == MessageBoxResult.Yes)
            ShowFindingDetails(finding);
    }

    private async Task<FixRecheckOutcome> RecheckAppliedFixAsync(VulnerabilityFindingRowViewModel finding,
        IReadOnlyList<string> scannerNames, SecurityScanProgressWindow progressWindow)
    {
        var token = progressWindow.CancellationToken;
        try
        {
            var key = FindingVerificationIdentity.Key(finding.TargetRootPath, finding.Scanner, finding.RuleId,
                finding.RelativePath, finding.Cve, finding.PackageName);
            var rerun = await _findingService.ReRunSecurityScannersAsync(finding.ScanId, scannerNames, progressWindow.Progress, token);
            return await FindingVerificationIdentity.AssessRescanAsync(_findingService, rerun, finding.Scanner, key, token);
        }
        catch (OperationCanceledException)
        {
            progressWindow.MarkCancelled();
            return FixRecheckOutcome.Cancelled;
        }
        catch (Exception)
        {
            return FixRecheckOutcome.CouldNotConfirm;
        }
    }

    private void OnNavigationRequested(string viewKey)
    {
        if (string.Equals(viewKey, "Vulnerabilities", StringComparison.Ordinal))
        {
            _ = LoadAsync();
        }
    }

    private async Task LoadAsync(bool forceScannerRefresh = false)
    {
        Task scannerRefresh = Task.CompletedTask;
        try
        {
            IsBusy = true;
            IsLoadingSavedFindings = true;
            var cachedStatuses = _vulnerabilitiesNavigationState.LastScannerStatuses;
            IsLoadingScannerChoices = cachedStatuses is null || forceScannerRefresh;
            if (cachedStatuses is not null && RerunScannerOptions.Count == 0)
                ApplyRerunScannerOptions(cachedStatuses);
            if (_vulnerabilitiesNavigationState.PendingScanTargetId.HasValue)
                SelectedVulnerabilityTab = 1;
            if (forceScannerRefresh || _vulnerabilitiesNavigationState.ScannerStatusesNeedRefresh)
                scannerRefresh = RefreshCachedScannerChoicesAsync();

            var filters = await _findingService.GetScanFiltersAsync();
            ScanFilters.Clear();
            foreach (var filter in filters)
            {
                ScanFilters.Add(filter);
            }

            SelectedScanFilter = ScanFilters.FirstOrDefault();

            var reruns = await _findingService.GetScansForSecurityRerunAsync();
            _scanTargets = await _monitoredTargets.GetAllAsync();
            ScansForRerun.Clear();
            foreach (var scan in reruns)
            {
                ScansForRerun.Add(scan);
            }

            RefreshScanFolders(SelectedScanForRerun?.ScanId);
            if (_vulnerabilitiesNavigationState.PendingScanTargetId is Guid scanTargetId)
            {
                _vulnerabilitiesNavigationState.PendingScanTargetId = null;
                SelectedScanFolder = ScanFolders.FirstOrDefault(f => f.TargetId == scanTargetId) ?? SelectedScanFolder;
                SelectedVulnerabilityTab = 1;
            }

            _severitySelectionFromNavigation = _vulnerabilitiesNavigationState.TakePendingSeverityFilter();

            await LoadFindingsAsync();
            IsLoadingSavedFindings = false;

            if (ScanFilters.Any(filter => filter.ScanId.HasValue))
            {
                await RefreshCorrelationsAsync();
                await LoadFindingsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsLoadingSavedFindings = false;
            IsBusy = false;
        }

        await scannerRefresh;
    }

    private async Task RefreshCachedScannerChoicesAsync()
    {
        try
        {
            var statuses = await _vulnerabilitiesNavigationState.RefreshScannerStatusesAsync(_scannerDiscoveryService);
            ApplyRerunScannerOptions(statuses);
        }
        catch (Exception ex)
        {
            if (!IsBusy) StatusMessage = $"Could not refresh scanner availability. Use Refresh to try again. {ex.Message}";
        }
        finally
        {
            IsLoadingScannerChoices = false;
        }
    }

    private void ApplyRerunScannerOptions(IReadOnlyList<ScannerStatusItem> statuses)
    {
        foreach (var option in RerunScannerOptions.Where(option => option.IsEnabled))
            _scannerSelections[option.ScannerName] = option.IsSelected;

        RerunScannerOptions.Clear();

        foreach (var status in statuses.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (!SecurityScannerVisibility.IncludeInUi(status, _appOptions))
            {
                continue;
            }

            var isEnabled = SecurityScannerVisibility.CanSelectForRerun(status, _appOptions, _securityUserSettingsStore);
            var isSelected = isEnabled && _scannerSelections.GetValueOrDefault(status.Name, true);

            RerunScannerOptions.Add(new SecurityRerunScannerOptionViewModel(
                this,
                status.Name,
                isEnabled,
                isSelected,
                status.IsInstalled ? null : status.StatusMessage ?? "Set up this scanner in Settings → Security."));
        }

        NotifyRerunScannerSelectionChanged();
    }

    private static string FormatRerunFinish(SecurityScanRerunResult result)
    {
        if (result.ScannerRuns.Count > 0)
        {
            var parts = result.ScannerRuns.Select(FormatScannerRunSummary);
            var detail = string.Join(" ", parts);
            return result.FindingCount > 0
                ? $"Done — {result.FindingCount} finding(s) for this scan. {detail}"
                : $"Done — 0 findings for this scan. {detail}";
        }

        return result.FindingCount > 0
            ? $"Done — {result.FindingCount} finding(s) stored for this scan."
            : FormatRerunStatus(result);
    }

    private static string FormatScannerRunSummary(ScannerRunSummary summary)
    {
        if (!summary.Ran)
        {
            var reason = string.IsNullOrWhiteSpace(summary.Message) ? "not available" : summary.Message;
            return $"{summary.ScannerName}: skipped ({reason}).";
        }

        if (!string.IsNullOrWhiteSpace(summary.Message))
        {
            return $"{summary.ScannerName}: failed ({summary.Message}).";
        }

        return $"{summary.ScannerName}: {summary.FindingCount} finding(s).";
    }

    private static string FormatRerunStatus(SecurityScanRerunResult result)
    {
        var d = result.Diagnostic;
        if (result.FindingCount > 0)
        {
            return $"Stored {result.FindingCount} finding(s) from {d.TargetRootPath}.";
        }

        return
            "0 findings saved. Check Settings → Security scanners (installed tools and paths). " +
            $"Target: {d.TargetRootPath}. SecurityScans={d.SecurityScansEnabled}.";
    }

    private async Task RefreshCorrelationsAsync()
    {
        foreach (var filter in ScanFilters)
        {
            if (filter.ScanId is Guid scanId)
            {
                await _correlationService.CorrelateFindingsForScanAsync(scanId);
                await _recommendationService.EnrichFindingsForScanAsync(scanId);
            }
        }
    }

    private async Task LoadFindingsAsync()
    {
        try
        {
            var scanId = SelectedScanFilter?.ScanId;
            var items = SelectedScanFilter?.IsCurrent==true
                ? await _findingService.GetCurrentFindingsAsync()
                : await _findingService.GetFindingsAsync(scanId);
            var verificationStatuses = await _verification.GetStatusesAsync();
            var reviews = await _findingReviews.EvaluateAsync(items);
            var maliciousFiles = items.Where(VulnerabilityFindingRowViewModel.ReportsMaliciousFile)
                .Select(VulnerabilityFindingRowViewModel.FileKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            _allFindings = items
                .Select(item => new VulnerabilityFindingRowViewModel(item, _pathSafetyService, maliciousFiles.Contains(VulnerabilityFindingRowViewModel.FileKey(item)))
                { VerificationStatus = verificationStatuses.GetValueOrDefault(FindingVerificationIdentity.Key(item.TargetRootPath, item.Scanner, item.RuleId, item.RelativePath, item.Cve, item.PackageName), "Not verified"), Review = reviews.GetValueOrDefault(item.Id) ?? new() })
                .ToList();

            RebuildScannerFilters();
            RebuildSeverityFilters();
            FindingsPager.PrepareForNewFilter();
            ApplyFindingsFilters();

            HasFindings = _allFindings.Count > 0;
            HasLoadedSavedFindings = true;
            UpdateFindingsSummary();
            NotifySummarySeverityFilterActiveChanged();
            ToggleSeveritySummaryFilterCommand.NotifyCanExecuteChanged();
            NotifyExportCommandsChanged();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            HasLoadedSavedFindings = false;
            HasFindings = false;
            ShowFindingsSummary = false;
            SummaryFilterNote = string.Empty;
            ToggleSeveritySummaryFilterCommand.NotifyCanExecuteChanged();
            NotifyExportCommandsChanged();
        }
    }

    private void RebuildScannerFilters()
    {
        var previous = SelectedScannerFilter?.ScannerName;
        ScannerFilters.Clear();
        foreach (var item in ScannerFilterBuilder.FromScannerNames(_allFindings.Select(f => f.Scanner)))
        {
            ScannerFilters.Add(item.ScannerName==null?new ScannerFilterItem{ScannerName=null,Display="All scanners"}:item);
        }

        SelectedScannerFilter = ScannerFilters.FirstOrDefault(f => f.ScannerName == previous)
            ?? ScannerFilters.FirstOrDefault();
    }

    private void RebuildSeverityFilters()
    {
        var previous = SelectedSeverityFilter?.Severity ?? _severitySelectionFromNavigation;
        _severitySelectionFromNavigation = null;

        SeverityFilters.Clear();
        foreach (var item in SeverityFilterBuilder.FromSeverities(_allFindings.Select(f => f.Severity)))
        {
            SeverityFilters.Add(item);
        }

        SelectedSeverityFilter = SeverityFilters.FirstOrDefault(f => f.Severity == previous)
            ?? SeverityFilters.FirstOrDefault();
    }

    private void ApplyFindingsFilters()
    {
        IEnumerable<VulnerabilityFindingRowViewModel> visible = _allFindings.Where(f=>FindingEvidenceOrigin.IncludeInResults(f.Scanner,SelectedScannerFilter?.ScannerName));
        if (ShowAutoFixCandidatesOnly)
            visible = visible.Where(f => f.SupportsAutoFix);
        if (SelectedReviewFilter != "All review statuses")
            visible = visible.Where(f => SelectedReviewFilter == "Open" ? f.Review.IsOpen : f.ReviewStatus == SelectedReviewFilter);
        if (SelectedScannerFilter?.ScannerName is { } scannerName)
        {
            visible = visible.Where(f =>
                string.Equals(f.Scanner, scannerName, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedSeverityFilter?.Severity is { } severity)
        {
            visible = visible.Where(f => f.Severity == severity);
        }

        if (!string.IsNullOrWhiteSpace(FindingSearchText))
        {
            var term = FindingSearchText.Trim();
            visible = visible.Where(f => MatchesFindingSearch(f, term));
        }

        var sorted = new ListCollectionView(visible.ToList());
        using (sorted.DeferRefresh())
        {
            foreach (var description in FindingsSort)
                sorted.SortDescriptions.Add(description);
        }
        _filteredFindings = sorted.Cast<VulnerabilityFindingRowViewModel>().ToList();
        GridPaginationApplier.Apply(Findings, _filteredFindings, FindingsPager);

        HasFindings = _allFindings.Count > 0;
        UpdateTargetColumnVisibility();
        UpdateFindingsSummary();
        NotifyExportCommandsChanged();
    }

    private void UpdateTargetColumnVisibility()
    {
        ShowTargetColumn = _filteredFindings
            .Select(f => f.TargetName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .Count() > 1;
    }

    private async Task RefreshAfterSecurityWorkAsync(Guid scanId, bool showCurrent = false)
    {
        var previousFilter = SelectedScanFilter;
        var filters = await _findingService.GetScanFiltersAsync();
        ScanFilters.Clear();
        foreach (var filter in filters)
        {
            ScanFilters.Add(filter);
        }

        var reruns = await _findingService.GetScansForSecurityRerunAsync();
        ScansForRerun.Clear();
        foreach (var scan in reruns)
        {
            ScansForRerun.Add(scan);
        }

        RefreshScanFolders(scanId);

        SelectedScanFilter = null;
        SelectedScanFilter = showCurrent || previousFilter is null || previousFilter.IsCurrent
            ? ScanFilters.FirstOrDefault(f => f.IsCurrent)
            : ScanFilters.FirstOrDefault(f => !f.IsCurrent && f.ScanId == previousFilter.ScanId);
        SelectedScanFilter ??= ScanFilters.FirstOrDefault();

        await LoadFindingsAsync();
    }

    private static IndeterminateProgressWindow CreateProgressWindow(
        string title,
        string? detail,
        string? status = null) =>
        new(title, detail, status)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

    private static (string TargetName, string IntegrityScanDisplay) ParseScanRerunDisplay(SecurityScanRerunItem item)
    {
        var parts = item.Display.Split('·', StringSplitOptions.TrimEntries);
        if (parts.Length >= 3
            && parts[0].Contains("Integrity scan", StringComparison.OrdinalIgnoreCase))
        {
            return (parts[1], parts[2]);
        }

        return (item.Display, "—");
    }

    private static SecurityScanProgressWindow CreateSecurityScanProgressWindow(
        string targetDisplay,
        IReadOnlyList<string> scannerNames,
        string? subtitle = null)
    {
        var targetName = targetDisplay.Split('·', 2, StringSplitOptions.TrimEntries)[0];
        return new SecurityScanProgressWindow(
            targetName,
            scannerNames,
            subtitle ?? "Scanning selected target for security vulnerabilities")
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };
    }

    private string BuildExportFilterSummary()
    {
        if (_allFindings.Count == 0)
        {
            return string.Empty;
        }

        var parts = new List<string> { $"Table export: {_filteredFindings.Count} row(s)", $"Review filter: {SelectedReviewFilter}" };
        if (!string.IsNullOrWhiteSpace(SummaryFilterNote))
        {
            parts.Add(SummaryFilterNote);
        }

        return string.Join(" · ", parts);
    }

    private VulnerabilityFindingsPdfSummary BuildPdfSummary()
    {
        var scope = SummaryScopeDisplay;
        if (SummaryShowMergedNote && !scope.Contains("combined findings", StringComparison.OrdinalIgnoreCase))
        {
            scope = $"{scope} — combined findings";
        }

        return new VulnerabilityFindingsPdfSummary
        {
            ScopeDisplay = scope,
            DistinctIssuesCount = SummaryDistinctFindingsCount,
            LatestScanCount = SummaryLatestScanFindingsCount,
            LatestScanLabel = SummaryLatestScanMetricLabel,
            ScannersSelectedCount = SummaryScannersSelectedCount,
            CriticalCount = SummaryCriticalCount,
            HighCount = SummaryHighCount,
            MediumCount = SummaryMediumCount,
            LowCount = SummaryLowCount,
            InformationalCount = SummaryInformationalCount,
            ShowMergedNote = SummaryShowMergedNote,
            TableFilterNote = string.IsNullOrWhiteSpace(SummaryFilterNote) ? null : SummaryFilterNote
        };
    }

    private void UpdateFindingsSummary()
    {
        var realFindings=_allFindings.ToList();
        if (realFindings.Count == 0)
        {
            ShowFindingsSummary = false;
            SummaryFilterNote = string.Empty;
            return;
        }

        ShowFindingsSummary = true;
        SummaryDistinctFindingsCount = realFindings.Count;

        var isAllScans = SelectedScanFilter?.ScanId is null;
        SummaryShowMergedNote = isAllScans && SelectedScanFilter?.IsCurrent!=true;
        SummaryLatestScanMetricLabel = SelectedScanFilter?.IsCurrent==true?"Current matches":isAllScans ? "Latest Scan" : "This scan";
        SummaryLatestScanFindingsCount = SelectedScanFilter?.IsCurrent==true?realFindings.Count:isAllScans
            ? (ScansForRerun.FirstOrDefault()?.ExistingFindingCount ?? 0)
            : realFindings.Count;

        SummaryScannersSelectedCount = RerunScannerOptions.Count(o => o.IsSelected);

        var severitySource = realFindings;
        SummaryCriticalCount = severitySource.Count(f => f.Severity == Severity.Critical);
        SummaryHighCount = severitySource.Count(f => f.Severity == Severity.High);
        SummaryMediumCount = severitySource.Count(f => f.Severity == Severity.Medium);
        SummaryLowCount = severitySource.Count(f => f.Severity == Severity.Low);
        SummaryInformationalCount = severitySource.Count(f => f.Severity == Severity.Informational);

        var noTableFilters = SelectedScannerFilter?.ScannerName is null
            && SelectedSeverityFilter?.Severity is null
            && string.IsNullOrWhiteSpace(FindingSearchText)
            && !ShowAutoFixCandidatesOnly;

        if (_filteredFindings.Count == realFindings.Count && noTableFilters)
        {
            SummaryFilterNote = string.Empty;
            return;
        }

        var filterParts = new List<string>();
        if (ShowAutoFixCandidatesOnly)
            filterParts.Add("auto-fix candidates only");
        if (!string.IsNullOrWhiteSpace(FindingSearchText))
        {
            filterParts.Add($"search \"{FindingSearchText.Trim()}\"");
        }

        if (SelectedScannerFilter?.ScannerName is not null)
        {
            filterParts.Add(SelectedScannerFilter.Display);
        }

        if (SelectedSeverityFilter?.Severity is { } severityFilter)
        {
            filterParts.Add($"{severityFilter} severity");
        }

        var filterLabel = string.Join(", ", filterParts);
        var tableScope = _filteredFindings.Count == realFindings.Count
            ? $"{_filteredFindings.Count:N0} matching rows"
            : $"{_filteredFindings.Count:N0} of {realFindings.Count:N0} rows";

        SummaryFilterNote = string.IsNullOrWhiteSpace(filterLabel)
            ? $"Table: {tableScope} ({FindingsPager.RangeDisplay})."
            : $"Table: {tableScope} ({filterLabel}). {FindingsPager.RangeDisplay}.";
    }

    private static bool MatchesFindingSearch(VulnerabilityFindingRowViewModel finding, string term)
    {
        static bool Contains(string? value, string t) =>
            !string.IsNullOrEmpty(value)
            && value.Contains(t, StringComparison.OrdinalIgnoreCase);

        return Contains(finding.RuleId, term)
            || Contains(finding.Title, term)
            || Contains(finding.RelativePath, term)
            || Contains(finding.LocationDisplay, term)
            || Contains(finding.Cve, term)
            || Contains(finding.PackageName, term)
            || Contains(finding.CvePackageDisplay, term)
            || Contains(finding.Scanner, term)
            || Contains(finding.TargetName, term);
    }
}

public sealed partial class SecurityRerunScannerOptionViewModel : ObservableObject
{
    private readonly VulnerabilitiesViewModel _owner;

    public SecurityRerunScannerOptionViewModel(
        VulnerabilitiesViewModel owner,
        string scannerName,
        bool isEnabled,
        bool isSelected,
        string? unavailableReason)
    {
        _owner = owner;
        ScannerName = scannerName;
        IsEnabled = isEnabled;
        _isSelected = isSelected;
        ScannerLabel = isEnabled ? scannerName : $"{scannerName} ({(unavailableReason is null ? "disabled" : "not ready")})";
        ScannerToolTip = unavailableReason ?? SecurityScannerVisibility.DescribeSelection(scannerName, isEnabled);
    }

    public string ScannerName { get; }

    public string ScannerLabel { get; }

    public string ScannerToolTip { get; }

    public bool IsEnabled { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value) => _owner.NotifyRerunScannerSelectionChanged();
}

public sealed class VulnerabilityFindingRowViewModel(VulnerabilityFindingListItem item, IPathSafetyService pathSafetyService, bool fileReportedMalicious = false)
{
    public static bool ReportsMaliciousFile(VulnerabilityFindingListItem item) => string.IsNullOrWhiteSpace(item.PackageName)
        && MaliciousCodeIndicator.IsLikelyMalicious(item.RuleId, item.Title, item.ScannerEvidence.VulnerabilityClass);

    public static string FileKey(VulnerabilityFindingListItem item) =>
        item.TargetRootPath.TrimEnd('\\', '/') + "|" + item.RelativePath.Replace('\\', '/').TrimStart('.', '/');

    public FindingReviewEvaluation Review { get; init; } = new();
    public string ReviewStatus => Review.DisplayStatus;
    public string ReviewDetails => Review.Details;
    public string VerificationStatus { get; init; } = "Not verified";
    public Guid Id { get; } = item.Id;
    public Guid ScanId { get; } = item.ScanId;
    public string TargetName { get; } = item.TargetName;
    public string TargetRootPath { get; } = item.TargetRootPath;
    public string RelativePath { get; } = item.RelativePath;

    public string ContentRelativePath { get; } = DependencyManifestPaths.ResolvePhysicalContentRelativePath(
        item.RelativePath,
        item.TargetRootPath);

    public string FullPath { get; } = pathSafetyService.GetSafeFullPath(
        item.TargetRootPath,
        DependencyManifestPaths.ResolvePhysicalContentRelativePath(item.RelativePath, item.TargetRootPath));
    public int? LineNumber { get; } = item.LineNumber;
    public DateTime FindingsAsOfUtc { get; } = item.FindingsAsOfUtc;
    public string ScanStartedDisplay { get; } = item.FindingsAsOfUtc.ToLocalTime().ToString("g");
    public string Scanner { get; } = item.Scanner;
    public Severity Severity { get; } = item.Severity;

    public string SeverityDisplay => Severity.ToString();

    public string SeverityBadgeLabel => Severity.ToString().ToUpperInvariant();

    /// <summary>Lower values sort ahead (Critical first).</summary>
    public int SeverityRiskSortOrder => MapSeverityRiskSortOrder(Severity);
    public string RuleId { get; } = item.RuleId;
    public string Title { get; } = item.Title;
    public string Description { get; } = item.Description;
    public string? Recommendation { get; } = item.Recommendation;
    public string LocationDisplay { get; } = item.LineNumber is int line
        ? $"{item.RelativePath}:{line}"
        : item.RelativePath;
    public string? Cve { get; } = item.Cve;
    public string? Cwe { get; } = item.Cwe;
    public ScannerEvidence ScannerEvidence { get; } = item.ScannerEvidence;
    /// <summary>True when this finding, or any other finding on the same file, says the file looks planted.</summary>
    public bool IsLikelyMalicious { get; } = string.IsNullOrWhiteSpace(item.PackageName)
        && (fileReportedMalicious || ReportsMaliciousFile(item));
    public string? PackageName { get; } = item.PackageName;
    public string? InstalledVersion { get; } = item.InstalledVersion;
    public string? FixedVersion { get; } = item.FixedVersion;
    public string CvePackageDisplay { get; } = BuildCvePackageDisplay(item);
    public string HowToFixDisplay { get; } = BuildHowToFixDisplay(item);

    public Guid? CorrelatedFileChangeId { get; } = item.CorrelatedFileChangeId;

    public string CorrelationDisplay { get; } = BuildCorrelationDisplay(item);

    public bool SupportsAutoFix => !IsLikelyMalicious && _supportsAutoFix;
    private readonly bool _supportsAutoFix = EvaluateSupportsAutoFix(item);

    public string AutoFixDisplay => IsLikelyMalicious ? "Contain" : SupportsAutoFix ? "Yes" :
        string.Equals(item.Scanner, "Semgrep", StringComparison.OrdinalIgnoreCase) && item.SemgrepHasFix is null ? "Unknown" : "Manual";

    public string AutoFixStatus => SupportsAutoFix ? "Check required" : AutoFixDisplay;

    public string AutoFixToolTip => IsLikelyMalicious
        ? "Likely malicious file: contain it (quarantine or revert) instead of fixing individual lines."
        : _autoFixToolTip;
    private readonly string _autoFixToolTip = BuildAutoFixToolTip(item);

    public RemediationRecommendationRequest ToRecommendationRequest() => BuildRecommendationRequest(item);

    private static RemediationRecommendationRequest BuildRecommendationRequest(VulnerabilityFindingListItem item)
    {
        var correlationDisplay = BuildCorrelationDisplay(item);
        return new RemediationRecommendationRequest
        {
            ScannerName = item.Scanner,
            SemgrepHasFix = item.SemgrepHasFix,
            RuleId = item.RuleId,
            Title = item.Title,
            Description = item.Description,
            Severity = item.Severity,
            RelativePath = item.RelativePath,
            LineNumber = item.LineNumber,
            PackageName = item.PackageName,
            InstalledVersion = item.InstalledVersion,
            FixedVersion = item.FixedVersion,
            Cve = item.Cve,
            Cwe = item.Cwe,
            HasCorrelatedFileChange = item.CorrelatedFileChangeId is not null,
            CorrelatedChangeSummary = item.CorrelatedFileChangeId is null || correlationDisplay == "—"
                ? null
                : correlationDisplay,
            ScannerRecommendation = RemediationRecommendationEngine.ScannerGuidance(item.Recommendation)
        };
    }

    private static bool EvaluateSupportsAutoFix(VulnerabilityFindingListItem item)
    {
        var recommendation = RemediationRecommendationEngine.Evaluate(BuildRecommendationRequest(item));
        return recommendation.SuggestedAutomation != FindingRemediationKind.None;
    }

    private static string BuildAutoFixToolTip(VulnerabilityFindingListItem item)
    {
        if (string.Equals(item.Scanner, "Semgrep", StringComparison.OrdinalIgnoreCase) && item.SemgrepHasFix is null)
            return "Fix availability was not recorded. Run Semgrep again to check.";
        var recommendation = RemediationRecommendationEngine.Evaluate(BuildRecommendationRequest(item));
        return recommendation.SuggestedAutomation switch
        {
            FindingRemediationKind.DependencyVersionBump =>
                "A dependency update is available to check. Check and apply validates the current manifest and any supported lockfile.",
            FindingRemediationKind.SemgrepAutofix =>
                "Semgrep recorded an autofix. Check and apply checks the scanner and target file before asking for approval.",
            _ => "Manual remediation only — use Details for recommended actions."
        };
    }

    private static string BuildCorrelationDisplay(VulnerabilityFindingListItem item)
    {
        if (item.CorrelatedFileChangeId is null || item.CorrelatedChangeType is null)
        {
            return "—";
        }

        var path = item.CorrelatedChangePath ?? item.RelativePath;
        return $"{item.CorrelatedChangeType}: {path}";
    }

    private static string BuildCvePackageDisplay(VulnerabilityFindingListItem item)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(item.PackageName))
        {
            parts.Add(item.PackageName);
        }

        if (!string.IsNullOrWhiteSpace(item.Cve))
        {
            parts.Add(item.Cve);
        }

        return parts.Count == 0 ? "—" : string.Join(" · ", parts);
    }

    private static string BuildHowToFixDisplay(VulnerabilityFindingListItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.Recommendation))
        {
            var firstLine = item.Recommendation
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault()
                ?.Trim();
            if (!string.IsNullOrWhiteSpace(firstLine))
            {
                return firstLine;
            }
        }

        var fixedVersion = item.FixedVersion
            ?? DependencyUpgradeVersionHints.TryExtractFromText(item.Description)
            ?? DependencyUpgradeVersionHints.TryExtractFromText(item.Recommendation);

        if (!string.IsNullOrWhiteSpace(fixedVersion) && !string.IsNullOrWhiteSpace(item.PackageName))
        {
            var manifest = DependencyManifestPaths.ResolveManifestRelativePath(item.RelativePath);
            var from = string.IsNullOrWhiteSpace(item.InstalledVersion)
                ? item.PackageName
                : $"{item.PackageName} {item.InstalledVersion}";
            return $"Upgrade {from} to {fixedVersion} or later in {manifest}. Use Fix to update the manifest automatically when supported.";
        }

        if (!string.IsNullOrWhiteSpace(item.Recommendation))
        {
            return item.Recommendation;
        }

        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            return item.Description;
        }

        return "—";
    }

    private static int MapSeverityRiskSortOrder(Severity severity) =>
        severity switch
        {
            Severity.Critical => 0,
            Severity.High => 1,
            Severity.Medium => 2,
            Severity.Low => 3,
            Severity.Informational => 4,
            _ => 5
        };
}






public sealed record SecurityScanFolderOption(Guid TargetId, string Name, string RootPath);
