using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Scheduling;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Infrastructure.Services;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsAgentViewModel
{
    private static string DraftsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "AgentJobDrafts", "jobs.json");
    private AgentJobStore JobStore => new(Store.DirectoryPath);
    private Guid? _editingJobId;
    public ObservableCollection<AgentJobDraft> Jobs { get; } = [];
    public ObservableCollection<AgentJobDraft> VisibleJobs { get; } = [];
    public GridPaginationViewModel JobsPager { get; } = new();
    private bool _jobsPagerReady;
    private bool _applyingJobPage;

    private void ApplyJobsPage()
    {
        if (_applyingJobPage) return;
        _applyingJobPage = true;
        try
        {
            var selected = SelectedJob;
            IntegrityGuard.Desktop.Helpers.GridPaginationApplier.Apply(VisibleJobs, Jobs.ToList(), JobsPager);
            SelectedJob = selected is not null && VisibleJobs.Contains(selected) ? selected : null;
        }
        finally { _applyingJobPage = false; }
    }

    public ObservableCollection<MonitoredTarget> JobFolders { get; } = [];
    public ObservableCollection<FtpProfileListItem> JobFtpProfiles { get; } = [];
    [ObservableProperty] private Guid? _jobFtpProfileId;
    [ObservableProperty] private string _jobRemotePath = "/";
    public bool JobUsesFtp => JobSource == "FTP download";
    public string[] JobSources { get; } = ["Local files", "FTP download"];
    public string[] JobSchedules { get; } = ["Daily", "Weekdays", "Every N hours"];
    [ObservableProperty] private AgentJobDraft? _selectedJob;
    [ObservableProperty] private bool _isJobEditorOpen;
    [ObservableProperty] private string _jobName = "";
    [ObservableProperty] private MonitoredTarget? _jobFolder;
    [ObservableProperty] private string _jobSource = "Local files";
    [ObservableProperty] private string _jobSchedule = "Daily";
    [ObservableProperty] private string _jobTime = "02:00";
    [ObservableProperty] private string _jobInterval = "4";
    [ObservableProperty] private bool _jobSecurityScans = true;
    [ObservableProperty] private bool _jobEnabled;
    [ObservableProperty] private string _jobEditorMessage = "";
    [ObservableProperty] private string _jobsMessage = "Add a job to choose a folder and workflow.";
    public string JobSourceHint => JobFolder is null ? "Choose a monitored folder first." : JobSource switch
    {
        "FTP download" => "Download the selected remote folder into the monitored folder, then compare it with its existing trusted baseline.",
        _ => "Scan files already in the local folder. No download."
    };
    partial void OnJobFolderChanged(MonitoredTarget? value)
    {
        JobFtpProfileId = value?.FtpProfileId; JobRemotePath = value?.FtpRemoteRootPath ?? "/";
        OnPropertyChanged(nameof(JobSourceHint));
    }
    partial void OnJobSourceChanged(string value) { OnPropertyChanged(nameof(JobSourceHint)); OnPropertyChanged(nameof(JobUsesFtp)); }

    public bool ShowJobTime => JobEnabled && JobSchedule is "Daily" or "Weekdays";
    public bool ShowJobInterval => JobEnabled && JobSchedule == "Every N hours";
    public string JobScheduleSummary
    {
        get
        {
            if (!JobEnabled) return "Manual only - use Run job now after saving.";
            if (JobSchedule == "Every N hours")
                return $"Runs every {JobInterval} hours after saving or the previous run finishes.";
            if (!AgentSchedulePlanner.TryParseDailyRunTime(JobTime, out var runTime, out _))
                return "Enter a local time in 24-hour format, such as 22:00.";

            var time = runTime.ToString("t", CultureInfo.CurrentCulture);
            var days = JobSchedule == "Weekdays" ? "Monday to Friday" : "daily";
            return $"Runs {days} at {time} (computer local time).";
        }
    }
    private void RefreshJobScheduleDescription()
    {
        OnPropertyChanged(nameof(ShowJobTime));
        OnPropertyChanged(nameof(ShowJobInterval));
        OnPropertyChanged(nameof(JobScheduleSummary));
    }
    partial void OnJobEnabledChanged(bool value) => RefreshJobScheduleDescription();
    partial void OnJobScheduleChanged(string value) => RefreshJobScheduleDescription();
    partial void OnJobTimeChanged(string value) => OnPropertyChanged(nameof(JobScheduleSummary));
    partial void OnJobIntervalChanged(string value) => OnPropertyChanged(nameof(JobScheduleSummary));

    private bool HasSelectedJob() => SelectedJob is not null && !IsBusy;
    private bool CanRunJob() => HasSelectedJob() && ServiceStatus.StartsWith("Running", StringComparison.Ordinal) && JobStore.EngineAvailable && !SelectedJob!.HasFolderConflict && !SelectedJob.NeedsSaving && SelectedJob.RunState?.Status != "Running";
    partial void OnSelectedJobChanged(AgentJobDraft? value)
    {
        EditJobCommand.NotifyCanExecuteChanged();
        DeleteJobCommand.NotifyCanExecuteChanged();
        RunJobNowCommand.NotifyCanExecuteChanged();
        ViewJobDetailsCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsJobSelected));
    }

    public bool IsJobSelected => SelectedJob is not null;
    private bool CanAddJob() => !IsBusy && JobFolders.Any(folder => !Jobs.Any(job => AgentJobPolicy.SameFolder(job, new AgentJob { TargetId = folder.Id, FolderPath = folder.RootPath })));
    public int ScheduledJobCount => Jobs.Count(j => j.Enabled && !j.HasFolderConflict);
    public bool HasJobConflicts => Jobs.Any(j => j.HasFolderConflict);

    private void RefreshJobSummary()
    {
        if (!_jobsPagerReady) { JobsPager.PageChanged += ApplyJobsPage; _jobsPagerReady = true; }
        ApplyJobsPage();
        foreach (var row in Jobs)
        {
            row.SetFolderConflict(AgentJobPolicy.HasConflict(row, Jobs));
            row.UpdateScannerSelection(scannerSettings?.Get(row.TargetId) ?? []);
        }
        OnPropertyChanged(nameof(ScheduledJobCount));
        OnPropertyChanged(nameof(HasJobConflicts));
        AddJobCommand.NotifyCanExecuteChanged();
        RunJobNowCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(HasSelectedJob))]
    private void ViewJobDetails()
    {
        if (SelectedJob is not { } job) return;
        job.UpdateScannerSelection(scannerSettings?.Get(job.TargetId) ?? []);
        var dialog = new IntegrityGuard.Desktop.Views.AgentJobDetailsDialog(job, auditHistory);
        DialogOwnerHelper.ApplyOwner(dialog);
        dialog.ShowDialog();
    }

    private void ShowJobEditor()
    {
        var dialog = new IntegrityGuard.Desktop.Views.AgentJobEditorDialog(this,
            _editingJobId is null ? "Add scheduled job" : "Edit scheduled job");
        IntegrityGuard.Desktop.Services.DialogOwnerHelper.ApplyOwner(dialog);
        try { dialog.ShowDialog(); }
        finally { IsJobEditorOpen = false; }
    }
    private async Task LoadJobsPreviewAsync()
    {
        JobFtpProfiles.Clear();
        foreach (var profile in await sourceProfiles.GetFtpProfilesAsync()) JobFtpProfiles.Add(profile);
        JobFolders.Clear();
        foreach (var target in await targetService.GetAllAsync()) JobFolders.Add(target);
        var selected = SelectedJob?.Id;
        Jobs.Clear();
        foreach (var job in JobStore.Load())
        {
            var row = JsonSerializer.Deserialize<AgentJobDraft>(JsonSerializer.Serialize(job))!;
            row.RunState = JobStore.State(job.Id);
            Jobs.Add(row);
        }
        if (File.Exists(DraftsPath))
            foreach (var draft in JsonSerializer.Deserialize<List<AgentJobDraft>>(await File.ReadAllTextAsync(DraftsPath)) ?? [])
                if (!Jobs.Any(j => j.Id == draft.Id)) { draft.Enabled = false; draft.NeedsSaving = true; Jobs.Add(draft); }
        SelectedJob = Jobs.FirstOrDefault(j => j.Id == selected);
        RefreshJobSummary();
        JobsMessage = !JobStore.EngineAvailable ? "Start the updated Agent to run scheduled jobs. Older Agents do not support this workflow." : Jobs.Count == 0 ? "Each monitored folder can have one job. Add a job to choose its folder and workflow." : "Each monitored folder can have one job. Select a job to run now or edit its schedule; double-click to view details. Jobs run sequentially, so new requests wait for the current job to finish. Status updates automatically.";
    }

    [RelayCommand(CanExecute = nameof(CanRunJob))]
    private async Task RunJobNowAsync()
    {
        if (SelectedJob is not { } job) return;
        try { licenseWork.ThrowIfNewWorkBlocked(); }
        catch (InvalidOperationException ex)
        {
            JobsMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Run job now", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        IsBusy = true;
        try
        {
            await AgentSettingsControl.JobsAsync("run-job", id: job.Id);
            JobsMessage = $"Queued '{job.Name}': {job.WorkflowDisplay}. The Agent checks within 5 seconds; refresh status to see its result.";
        }
        catch (Exception ex) { JobsMessage = ex.Message; }
        finally { IsBusy = false; }
    }
    [RelayCommand(CanExecute = nameof(CanAddJob))]
    private void AddJob()
    {
        _editingJobId = null;
        JobName = ""; JobFolder = JobFolders.FirstOrDefault(folder => !Jobs.Any(job => AgentJobPolicy.SameFolder(job, new AgentJob { TargetId = folder.Id, FolderPath = folder.RootPath }))); JobSource = "Local files";
        JobSchedule = "Daily"; JobTime = "02:00"; JobInterval = "4";
        JobSecurityScans = true; JobEnabled = false; JobEditorMessage = ""; IsJobEditorOpen = true;
        ShowJobEditor();
    }

    [RelayCommand(CanExecute = nameof(HasSelectedJob))]
    private void EditJob()
    {
        if (SelectedJob is not { } job) { JobsMessage = "Select a job to edit."; return; }
        _editingJobId = job.Id; JobName = job.Name;
        JobFolder = JobFolders.FirstOrDefault(f => f.Id == job.TargetId);
        JobFtpProfileId = job.FtpProfileId ?? JobFolder?.FtpProfileId;
        JobRemotePath = job.FtpRemoteRootPath ?? JobFolder?.FtpRemoteRootPath ?? "/";
        JobSource = job.Source; JobSchedule = job.Schedule; JobTime = job.Time;
        JobInterval = job.IntervalHours.ToString(); JobSecurityScans = job.SecurityScans;
        JobEnabled = job.Enabled; JobEditorMessage = job.ScheduleReviewRequired ? "The temporary five-minute schedule was removed. Choose a regular schedule and save; this job is currently manual-only." : ""; IsJobEditorOpen = true;
        ShowJobEditor();
    }

    [RelayCommand]
    private void CancelJob() => IsJobEditorOpen = false;

    [RelayCommand]
    private async Task SaveJobAsync()
    {
        if (string.IsNullOrWhiteSpace(JobName) || JobFolder is null)
        { JobEditorMessage = "Enter a job name and choose a monitored folder."; return; }
        var existing = Jobs.FirstOrDefault(j => j.Id != _editingJobId && (j.TargetId == JobFolder.Id
            || AgentJobPolicy.SameFolder(j, new AgentJob { TargetId = JobFolder.Id, FolderPath = JobFolder.RootPath })));
        if (existing is not null)
        { JobEditorMessage = $"This folder already has a job: '{existing.Name}'. Edit it, or remove the extra job first."; return; }
        if (JobSchedule is "Daily" or "Weekdays" && !AgentSchedulePlanner.TryParseDailyRunTime(JobTime, out _, out _))
        { JobEditorMessage = "Use a valid local time (HH:mm)."; return; }
        var validInterval = int.TryParse(JobInterval, out var hours) && hours is >= 1 and <= 168;
        if (JobSchedule == "Every N hours" && !validInterval)
        { JobEditorMessage = "Interval must be between 1 and 168 hours."; return; }
        if (JobSource == "FTP download" && (JobFtpProfileId is null || string.IsNullOrWhiteSpace(JobRemotePath)))
        { JobEditorMessage = "Choose a saved FTP profile and remote root. Create profiles under Settings \u2192 Sources."; return; }
        var job = new AgentJobDraft
        {
            Id = _editingJobId ?? Guid.NewGuid(), Name = JobName.Trim(), TargetId = JobFolder.Id,
            FolderName = JobFolder.Name, FolderPath = JobFolder.RootPath, Source = JobSource,
            FtpProfileId = JobUsesFtp ? JobFtpProfileId : null, FtpRemoteRootPath = JobUsesFtp ? JobRemotePath.Trim() : null,
            Schedule = JobSchedule, Time = JobTime.Trim(), IntervalHours = validInterval ? hours : 4,
            SecurityScans = JobSecurityScans, Enabled = JobEnabled
        };
        var updated = Jobs.Where(j => j.Id != job.Id).Append(job).ToList();
        try
        {
            await AgentSettingsControl.JobsAsync("save-jobs", updated.Where(j => !j.NeedsSaving || j.Id == job.Id).Cast<AgentJob>().ToList());
            job.NeedsSaving = false;
            await RemoveOldDraftAsync(job.Id);
            Jobs.Clear(); foreach (var item in updated) Jobs.Add(item);
            SelectedJob = job; IsJobEditorOpen = false;
            RefreshJobSummary();
            JobsPager.PageIndex = Jobs.IndexOf(job) / JobsPager.PageSize;
            SelectedJob = job;
            JobsMessage = job.Enabled ? "Job saved and scheduling enabled. Refresh status for next run." : "Job saved, automatic scheduling is off. Run job now is available.";
        }
        catch (Exception ex) { JobEditorMessage = $"Could not save job: {ex.Message}"; }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedJob))]
    private async Task DeleteJobAsync()
    {
        if (SelectedJob is not { } job) { JobsMessage = "Select a job to remove."; return; }
        try
        {
            var updated = Jobs.Where(j => j.Id != job.Id).ToList();
            await AgentSettingsControl.JobsAsync("save-jobs", updated.Where(j => !j.NeedsSaving || j.Id == job.Id).Cast<AgentJob>().ToList());
            job.NeedsSaving = false;
            await RemoveOldDraftAsync(job.Id);
            Jobs.Remove(job); SelectedJob = null; IsJobEditorOpen = false;
            RefreshJobSummary();
            JobsMessage = "Job removed. Future runs are disabled; an already running job finishes first.";
        }
        catch (Exception ex) { JobsMessage = $"Could not remove job: {ex.Message}"; }
    }

    private static async Task RemoveOldDraftAsync(Guid id)
    {
        if (!File.Exists(DraftsPath)) return;
        var old = JsonSerializer.Deserialize<List<AgentJobDraft>>(await File.ReadAllTextAsync(DraftsPath)) ?? [];
        await File.WriteAllTextAsync(DraftsPath, JsonSerializer.Serialize(old.Where(j => j.Id != id)));
    }
}

public sealed class AgentJobDraft : AgentJob, System.ComponentModel.INotifyPropertyChanged
{
    [System.Text.Json.Serialization.JsonIgnore] public bool NeedsSaving { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public AgentJobState? RunState { get; set; }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public bool UpdateRunState(AgentJobState? state)
    {
        var oldStatus = StatusDisplay;
        var oldNext = NextRunDisplay;
        var oldResult = LastResultDisplay;
        var oldActivity = CurrentActivityDisplay;
        var oldLastRun = LastRunDisplay;
        var wasRunning = RunState?.Status == "Running";
        RunState = state;
        if (oldStatus != StatusDisplay) PropertyChanged?.Invoke(this, new(nameof(StatusDisplay)));
        if (oldNext != NextRunDisplay) PropertyChanged?.Invoke(this, new(nameof(NextRunDisplay)));
        if (oldLastRun != LastRunDisplay) PropertyChanged?.Invoke(this, new(nameof(LastRunDisplay)));
        if (oldResult != LastResultDisplay) PropertyChanged?.Invoke(this, new(nameof(LastResultDisplay)));
        if (oldActivity != CurrentActivityDisplay) PropertyChanged?.Invoke(this, new(nameof(CurrentActivityDisplay)));
        return wasRunning != (state?.Status == "Running");
    }

    [System.Text.Json.Serialization.JsonIgnore] public bool HasFolderConflict { get; private set; }
    public void SetFolderConflict(bool value)
    {
        if (HasFolderConflict == value) return;
        HasFolderConflict = value;
        PropertyChanged?.Invoke(this, new(nameof(StatusDisplay)));
        PropertyChanged?.Invoke(this, new(nameof(NextRunDisplay)));
    }
    public string LastRunDisplay => RunState?.LastRun?.ToLocalTime().ToString("g") ?? "Never";
    public string ScheduleDisplay => !Enabled ? "On demand" : Schedule == "Every N hours" ? $"Every {IntervalHours} hours" : $"{Schedule} at {Time}";
    [System.Text.Json.Serialization.JsonIgnore] private string[] _selectedScanners = [];
    public void UpdateScannerSelection(IReadOnlyList<string> scanners)
    {
        var names = scanners.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToArray();
        if (_selectedScanners.SequenceEqual(names)) return;
        _selectedScanners = names;
        PropertyChanged?.Invoke(this, new(nameof(WorkflowDisplay)));
        PropertyChanged?.Invoke(this, new(nameof(ScannerPlanNote)));
    }
    public string WorkflowDisplay => (Source == "Local files" ? "Local files" : Source)
        + " \u2192 Integrity scan" + (SecurityScans && _selectedScanners.Length > 0
            ? " \u2192 Security scan (" + string.Join(", ", _selectedScanners) + ")" : " only");
    public string ScannerPlanNote => !SecurityScans
        ? "Security scanning is turned off for this job."
        : _selectedScanners.Length == 0
            ? "No security scanners are selected for this folder. This job runs the integrity scan only."
            : "Uses this folder's saved scanner selections from Monitored Folders. Only enabled, available scanners can run; unavailable tools are recorded as skipped in the audit log.";

    public string CurrentActivityDisplay => ScheduleReviewRequired ? "Test schedule removed; choose a regular schedule and save." : RunState?.Status == "Running"
        ? RunState.Message ?? "Starting job..."
        : RunState?.LastRun is not null ? "Last result: " + RunState.Status : "Never run";
    public string StatusDisplay => HasFolderConflict ? "Duplicate folder" : NeedsSaving ? "Review and save" : RunState?.Status == "Running" ? "Running" : Enabled ? "Scheduled" : "Manual only";
    public string NextRunDisplay => HasFolderConflict ? "Resolve duplicate" : !Enabled ? "Not scheduled" : RunState?.NextRun?.ToLocalTime().ToString("g") ?? "Waiting for Agent";
    public string LastResultDisplay => RunState is null || RunState.LastRun is null ? "Never run" : $"{RunState.Status}: {RunState.Message}";
}

