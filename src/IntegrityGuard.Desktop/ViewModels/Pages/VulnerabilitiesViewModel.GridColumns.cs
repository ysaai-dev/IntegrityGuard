using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Desktop.Models;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class VulnerabilitiesViewModel
{
    private readonly IVulnerabilityFindingsGridPreferencesStore _gridPreferencesStore;
    private VulnerabilityFindingsGridPreferences _gridPreferences = new();

    [ObservableProperty]
    private bool _showTargetColumnPreference;

    [ObservableProperty]
    private bool _showLocationColumnPreference;

    [ObservableProperty]
    private bool _showFileChangeColumnPreference;

    [ObservableProperty]
    private bool _showHowToFixColumnPreference;

    [ObservableProperty]
    private bool _showFindingsAsOfColumnPreference = true;

    [ObservableProperty]
    private bool _showRuleColumnPreference = true;

    [ObservableProperty]
    private bool _showFindingColumnPreference = true;

    [ObservableProperty]
    private bool _showPackageCveColumnPreference = true;

    [ObservableProperty]
    private bool _showAutoFixColumnPreference = true;

    [ObservableProperty]
    private bool _showReviewColumnPreference = true;

    partial void OnShowTargetColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowLocationColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowFileChangeColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowHowToFixColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowFindingsAsOfColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowRuleColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowFindingColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowPackageCveColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    partial void OnShowAutoFixColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();
    partial void OnShowReviewColumnPreferenceChanged(bool value) => OnGridColumnPreferenceChanged();

    private void InitializeGridColumnPreferences()
    {
        _gridPreferences = _gridPreferencesStore.Load();
        ShowTargetColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.Target);
        ShowLocationColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.Location);
        ShowFileChangeColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.FileChange);
        ShowHowToFixColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.HowToFix);
        ShowFindingsAsOfColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.FindingsAsOf);
        ShowRuleColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.Rule);
        ShowFindingColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.Finding);
        ShowPackageCveColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.PackageCve);
        ShowAutoFixColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.AutoFix);
        ShowReviewColumnPreference = GetPreference(VulnerabilityFindingsColumnIds.Review);
    }

    public IReadOnlyDictionary<string, double> GetSavedColumnWidths() =>
        new Dictionary<string, double>(_gridPreferences.ColumnWidths, StringComparer.Ordinal);

    public IReadOnlyDictionary<string, int> GetSavedColumnDisplayIndices() =>
        new Dictionary<string, int>(_gridPreferences.ColumnDisplayIndices, StringComparer.Ordinal);

    public void SaveGridLayout(
        IReadOnlyDictionary<string, double> widths,
        IReadOnlyDictionary<string, int> displayIndices)
    {
        _gridPreferences.ColumnWidths = new Dictionary<string, double>(widths, StringComparer.Ordinal);
        _gridPreferences.ColumnDisplayIndices = new Dictionary<string, int>(displayIndices, StringComparer.Ordinal);
        _gridPreferences.Version = VulnerabilityFindingsGridPreferences.CurrentVersion;
        _gridPreferencesStore.Save(_gridPreferences);
    }

    private bool GetPreference(string columnId) =>
        _gridPreferences.ColumnVisibility.TryGetValue(columnId, out var visible)
            ? visible
            : VulnerabilityFindingsColumnIds.DefaultVisibility[columnId];

    private void OnGridColumnPreferenceChanged()
    {
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.Target] = ShowTargetColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.Location] = ShowLocationColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.FileChange] = ShowFileChangeColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.HowToFix] = ShowHowToFixColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.FindingsAsOf] = ShowFindingsAsOfColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.Rule] = ShowRuleColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.Finding] = ShowFindingColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.PackageCve] = ShowPackageCveColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.AutoFix] = ShowAutoFixColumnPreference;
        _gridPreferences.ColumnVisibility[VulnerabilityFindingsColumnIds.Review] = ShowReviewColumnPreference;

        _gridPreferences.Version = VulnerabilityFindingsGridPreferences.CurrentVersion;
        _gridPreferencesStore.Save(_gridPreferences);
        GridColumnPreferencesChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? GridColumnPreferencesChanged;
}
