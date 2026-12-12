using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Domain.Enums;
using Microsoft.Win32;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class AuditLogViewModel : ViewModelBase
{
    private readonly IAuditLogQueryService _auditLogQueryService;

    public AuditLogViewModel(IAuditLogQueryService auditLogQueryService, INavigationService navigationService)
    {
        _auditLogQueryService = auditLogQueryService;
        navigationService.NavigationRequested += OnNavigationRequested;
        BuildEventTypeFilters();
        EntriesPager.PageChanged += () => _ = LoadPageAsync();
        _ = LoadAsync();
    }

    public GridPaginationViewModel EntriesPager { get; } = new();

    public ObservableCollection<AuditLogRowViewModel> Entries { get; } = [];
    public ObservableCollection<AuditEventFilterItem> EventTypeFilters { get; } = [];

    [ObservableProperty]
    private AuditEventFilterItem? _selectedEventTypeFilter;

    [ObservableProperty]
    private bool _agentOnly;

    partial void OnAgentOnlyChanged(bool value) => _ = LoadAsync();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private AuditLogRowViewModel? _selectedEntry;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    partial void OnSelectedEventTypeFilterChanged(AuditEventFilterItem? value) => _ = LoadAsync();

    private void OnNavigationRequested(string viewKey)
    {
        if (string.Equals(viewKey, "AuditLog", StringComparison.Ordinal))
        {
            _ = LoadAsync();
        }
    }

    private void BuildEventTypeFilters()
    {
        EventTypeFilters.Clear();
        EventTypeFilters.Add(new AuditEventFilterItem(null, "All event types"));
        foreach (AuditEventType type in Enum.GetValues<AuditEventType>())
        {
            EventTypeFilters.Add(new AuditEventFilterItem(type, AuditEventDisplayNames.Get(type)));
        }

        SelectedEventTypeFilter = EventTypeFilters[0];
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand(CanExecute = nameof(CanShowDetails))]
    private void ShowDetails()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        var body = BuildDetailsBody(SelectedEntry);

        var dialog = new IntegrityGuard.Desktop.Views.AuditEventDetailsDialog(SelectedEntry.EventTypeDisplay, body)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };
        dialog.ShowDialog();
    }

    internal static string BuildDetailsBody(AuditLogRowViewModel entry)
    {
        var body = string.Join(Environment.NewLine,
            $"When (local): {entry.TimestampDisplay}",
            $"Event: {entry.EventTypeDisplay}",
            $"Folder: {entry.FolderName}",
            $"Job: {entry.JobName}",
            $"Entity: {entry.EntityType}",
            $"Entity id: {entry.EntityIdDisplay}",
            string.Empty, "Message", entry.Message);
        if (string.IsNullOrWhiteSpace(entry.DetailsJson)) return body;
        var details = entry.DetailsJson;
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(details);
            details = System.Text.Json.JsonSerializer.Serialize(document,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        }
        catch (System.Text.Json.JsonException) { }
        return body + Environment.NewLine + Environment.NewLine + "Additional event data" + Environment.NewLine + details;
    }

    private bool CanShowDetails() => SelectedEntry is not null;

    partial void OnSelectedEntryChanged(AuditLogRowViewModel? value) =>
        ShowDetailsCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportCsvAsync()
    {
        if (EntriesPager.TotalCount == 0)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export audit log",
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"IntegrityGuard-audit-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var query = BuildQuery();
            query = new AuditLogQuery
            {
                AgentOnly = query.AgentOnly,
                EventType = query.EventType,
                SearchText = query.SearchText,
                MaxRows = 5000
            };

            var rows = await _auditLogQueryService.QueryAsync(query);
            var exportRows = rows.Select(AuditLogRowViewModel.FromDto).ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Timestamp (local),Event type,Folder,Job,Entity type,Entity id,Message,Details JSON");
            foreach (var row in exportRows)
            {
                sb.Append(CsvEscape(row.TimestampDisplay)).Append(',');
                sb.Append(CsvEscape(row.EventTypeDisplay)).Append(',');
                sb.Append(CsvEscape(row.FolderName)).Append(',');
                sb.Append(CsvEscape(row.JobName)).Append(',');
                sb.Append(CsvEscape(row.EntityType)).Append(',');
                sb.Append(CsvEscape(row.EntityIdDisplay)).Append(',');
                sb.Append(CsvEscape(row.Message)).Append(',');
                sb.AppendLine(CsvEscape(row.DetailsJson ?? string.Empty));
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            StatusMessage = $"Exported {exportRows.Count} row(s) to {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            StatusMessage = UserFacingErrors.Format(ex);
            AppMessageBox.Show(UserFacingErrors.Format(ex), "Export audit log", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    private bool CanExport() => EntriesPager.TotalCount > 0;

    private AuditLogQuery BuildQuery() =>
        new()
        {
            AgentOnly = AgentOnly,
            EventType = SelectedEventTypeFilter?.EventType,
            SearchText = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim()
        };

    private async Task LoadAsync()
    {
        EntriesPager.PrepareForNewFilter();
        await LoadPageAsync();
    }

    private async Task LoadPageAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Loading audit events...";

            var query = BuildQuery();
            var page = await _auditLogQueryService.QueryPageAsync(new AuditLogQuery
            {
                AgentOnly = query.AgentOnly,
                EventType = query.EventType,
                SearchText = query.SearchText,
                PageIndex = EntriesPager.PageIndex,
                PageSize = EntriesPager.PageSize
            });

            EntriesPager.SetTotalCount(page.TotalCount);

            Entries.Clear();
            foreach (var row in page.Items.Select(AuditLogRowViewModel.FromDto))
            {
                Entries.Add(row);
            }

            var filterNote = SelectedEventTypeFilter?.EventType is null ? "all types" : SelectedEventTypeFilter.Display;
            if (AgentOnly) filterNote = "Agent activity; " + filterNote;
            StatusMessage = page.TotalCount == 0
                ? $"No events ({filterNote}). Log is read-only; stored locally in SQLite."
                : $"{EntriesPager.RangeDisplay} ({filterNote}). Export CSV includes up to 5,000 matching events.";
        }
        catch (Exception ex)
        {
            StatusMessage = UserFacingErrors.Format(ex);
            AppMessageBox.Show(UserFacingErrors.Format(ex), "Audit log", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
            ExportCsvCommand.NotifyCanExecuteChanged();
            ShowDetailsCommand.NotifyCanExecuteChanged();
        }
    }

    private static string CsvEscape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return value;
    }
}

public sealed class AuditLogRowViewModel
{
    public required Guid Id { get; init; }

    public required string TimestampDisplay { get; init; }

    public required string EventTypeDisplay { get; init; }

    public required string EntityType { get; init; }

    public required string EntityIdDisplay { get; init; }

    public string FolderName { get; init; } = "";
    public string JobName { get; init; } = "";

    public required string Message { get; init; }

    public string? DetailsJson { get; init; }

    public static AuditLogRowViewModel FromDto(AuditLogEntryDto dto)
    {
        var local = dto.TimestampUtc.ToLocalTime();
        return new AuditLogRowViewModel
        {
            Id = dto.Id,
            TimestampDisplay = local.ToString("g", CultureInfo.CurrentCulture),
            EventTypeDisplay = dto.EventType == AuditEventType.ScannerExecuted ? dto.ExecutionSource switch
            {
                "ManualRerun" => "Manual scanner rerun",
                "Agent" => "Agent scanner run",
                "ManualScan" => "Manual scanner run",
                _ => AuditEventDisplayNames.Get(dto.EventType)
            } : AuditEventDisplayNames.Get(dto.EventType),
            EntityType = dto.EntityType,
            EntityIdDisplay = dto.EntityId?.ToString() ?? "\u2014",
            FolderName = dto.FolderName,
            JobName = dto.JobName,
            Message = dto.Message,
            DetailsJson = dto.DetailsJson
        };
    }
}

public sealed class AuditEventFilterItem(AuditEventType? eventType, string display)
{
    public AuditEventType? EventType { get; } = eventType;

    public string Display { get; } = display;
}
