using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Infrastructure.Services;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Views;
using System.Windows;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsAgentViewModel(ISourceProfileService sourceProfiles, IMonitoredTargetService targetService, IUpdateCheckService updateCheckService, Microsoft.Extensions.Options.IOptions<IntegrityGuardOptions> appOptions, ILicenseWorkGate licenseWork, ITargetScannerSettingsStore? scannerSettings = null, IAuditLogQueryService? auditHistory = null) : ViewModelBase
{
    private AgentScheduleStore Store => DevelopmentAgent.Store;
    [ObservableProperty] private string _serviceStatus = "Checking...";
    [ObservableProperty] private string _nextRunDisplay = "Not loaded";
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _isBusy;

    partial void OnIsBusyChanged(bool value)
    {
        AddJobCommand.NotifyCanExecuteChanged();
        ViewJobDetailsCommand.NotifyCanExecuteChanged();
        RefreshCommand.NotifyCanExecuteChanged();
        RunJobNowCommand.NotifyCanExecuteChanged();
        EditJobCommand.NotifyCanExecuteChanged();
        DeleteJobCommand.NotifyCanExecuteChanged();
        InstallAgentCommand.NotifyCanExecuteChanged();
        StartAgentCommand.NotifyCanExecuteChanged();
    }

    private bool CanEdit() => !IsBusy;
    public bool IsAgentMissing => ServiceStatus == "Not installed";
    public bool IsAgentStopped => ServiceStatus.StartsWith("Stopped", StringComparison.Ordinal);
    private bool CanStart() => !IsBusy && IsAgentStopped;
    private bool CanInstall() => !IsBusy && IsAgentMissing;

    partial void OnServiceStatusChanged(string value)
    {
        OnPropertyChanged(nameof(IsAgentMissing));
        OnPropertyChanged(nameof(IsAgentStopped));
        InstallAgentCommand.NotifyCanExecuteChanged();
        StartAgentCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanInstall))]
    private async Task InstallAgentAsync()
    {
        IsBusy = true;
        try
        {
            StatusMessage = "Checking the published installer...";
            var result = await updateCheckService.CheckForUpdatesAsync();
            if (!string.IsNullOrWhiteSpace(result.ErrorMessage)) throw new InvalidOperationException(result.ErrorMessage);
            var manifest = result.Manifest ?? throw new InvalidOperationException("No installer is available from the update server.");
            if (!Version.TryParse(manifest.LatestVersion, out var version) || version < new Version(1, 0, 6))
                throw new InvalidOperationException("Agent scheduling controls require installer 1.0.6 or later. Publish the updated release first.");
            if (Version.TryParse(updateCheckService.GetInstalledVersion(), out var installed) && installed > version)
                throw new InvalidOperationException("The published installer is older than this app. Publish a matching release before installing the Agent.");
            var dialog = new UpdateInstallDialog(
                $"Download verified IntegrityGuard {manifest.LatestVersion} setup and install the Windows Agent?\n\n" +
                "Setup will include the Agent and start it automatically. Windows may ask for administrator approval. IntegrityGuard will close when setup starts; complete the setup wizard to finish installation.",
                manifest, updateCheckService, includeAgent: true)
            { Owner = DialogOwnerHelper.GetDefaultOwner() };
            dialog.ShowDialog();
            StatusMessage = dialog.ErrorMessage ?? "Agent installation skipped.";
        }
        catch (Exception ex) { StatusMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAgentAsync()
    {
        IsBusy = true;
        try
        {
            if (DevelopmentAgent.UseLocal) await DevelopmentAgent.StartAsync(appOptions.Value);
            else await AgentSettingsControl.ExecuteAsync("start");
            await UpdateStatusAsync();
            StatusMessage = DevelopmentAgent.Error ?? "Start requested. Refresh status to confirm the Agent is running.";
        }
        catch (Exception ex) { StatusMessage = ex.Message; }
        finally { IsBusy = false; }
    }
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await LoadJobsPreviewAsync();
            await UpdateStatusAsync();
            StatusMessage = DevelopmentAgent.UseLocal ? DevelopmentAgent.Error ?? "Development Agent runs with Desktop. Jobs use your Windows account and stop when Desktop exits. Automatic scheduling is off by default for new jobs." : "Ready. Saved jobs run through the Agent.";
        }
        catch (Exception ex) { StatusMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    private bool _pollingStatus;
    private bool? _lastEngineAvailable;

    public async Task PollStatusAsync()
    {
        if (_pollingStatus || IsBusy || IsJobEditorOpen) return;
        _pollingStatus = true;
        try
        {
            var store = JobStore;
            var ids = Jobs.Where(j => !j.NeedsSaving).Select(j => j.Id).ToArray();
            // Read files off the UI thread. Keep row objects, selection and scroll position intact.
            var states = await Task.Run(() => ids.ToDictionary(id => id, id => store.State(id)));
            var status = await AgentSettingsControl.GetStatusAsync();
            if (IsBusy || IsJobEditorOpen) return;
            var engineAvailable = store.EngineAvailable;
            var availabilityChanged = ServiceStatus != status || _lastEngineAvailable != engineAvailable;
            _lastEngineAvailable = engineAvailable;
            ServiceStatus = status;
            foreach (var row in Jobs)
                if (states.TryGetValue(row.Id, out var state))
                    availabilityChanged |= row.UpdateRunState(state);
            UpdateNextRunDisplay();
            if (availabilityChanged) RunJobNowCommand.NotifyCanExecuteChanged();
        }
        catch (Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException or System.Text.Json.JsonException
            or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // A transient file/service read must not clear the last known rows or disrupt the page.
            System.Diagnostics.Trace.TraceWarning("Agent status refresh: {0}", ex.Message);
        }
        finally { _pollingStatus = false; }
    }

    private void UpdateNextRunDisplay()
    {
        var next = Jobs.Where(j => j.Enabled && !j.HasFolderConflict).Select(j => j.RunState?.NextRun).Where(t => t.HasValue).OrderBy(t => t).FirstOrDefault();
        NextRunDisplay = next?.ToLocalTime().ToString("f") ?? "No scheduled jobs (or waiting for Agent refresh)";
    }

    private async Task UpdateStatusAsync()
    {
        ServiceStatus = await AgentSettingsControl.GetStatusAsync();
        UpdateNextRunDisplay();
        RunJobNowCommand.NotifyCanExecuteChanged();
        EditJobCommand.NotifyCanExecuteChanged();
        DeleteJobCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task RefreshAsync() => await LoadAsync();

}
