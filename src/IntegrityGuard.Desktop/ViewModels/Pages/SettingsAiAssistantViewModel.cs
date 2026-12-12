using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;
using System.Windows;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsAiAssistantViewModel(ILocalAiReadinessService readiness,
    ILocalAiSetupService setup, ILocalAiRuntimeLauncher launcher, IExternalUriLauncherService links,
    ILocalAiModelService modelService) : ViewModelBase
{
    private LocalAiSetupPackage? _package;
    public ObservableCollection<InstalledAiModelViewModel> Models { get; } = [];
    [ObservableProperty] private string _status = "Refresh to check the local AI runtime.";
    [ObservableProperty] private string _runtimeVersion = "Not checked";
    [ObservableProperty] private string _hardwareSummary = "Not checked";
    [ObservableProperty] private string _hardwareHeadline = "Hardware not checked";
    [ObservableProperty] private string _modelSummary = "No check performed yet.";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _setupStatus = "";
    [ObservableProperty] private double _downloadPercent;
    [ObservableProperty] private bool _isDownloading;
    [ObservableProperty] private bool _canDownload;
    [ObservableProperty] private bool _runtimeAvailable;
    [ObservableProperty] private bool _isInstalled;
    public IReadOnlyList<AiModelOptionViewModel> ModelOptions { get; } = LocalAiModelCatalog.Options.Select(x => new AiModelOptionViewModel(x)).ToArray();
    [ObservableProperty] private AiModelOptionViewModel? _selectedModelOption;
    [ObservableProperty] private string _modelOperationStatus = "Choose a model, review its license, then download. No account is required.";
    [ObservableProperty] private string _compatibilityRecommendation = "Refresh to verify response-mode compatibility before selecting a model.";
    [ObservableProperty] private string _selectedModelLabel = "No model selected for the assistant.";
    [ObservableProperty] private double _modelDownloadPercent;
    [ObservableProperty] private bool _isModelDownloading;
    private LocalAiModelSelection? _savedSelection;
    private bool _selectionLoaded;

    public bool IsCandidateInstalled => Models.Any(x => x.Name == SelectedModelOption?.Name);
    public bool IsCandidateSelected => _savedSelection is { } saved && saved.Name == SelectedModelOption?.Name
        && Models.Any(x => x.Name == saved.Name && x.Digest == saved.Digest);
    public bool IsDownloadPrimary => !IsCandidateInstalled;
    public bool IsUsePrimary => IsCandidateInstalled && !IsCandidateSelected;
    public bool IsUseSecondary => !IsUsePrimary;
    public string DownloadModelLabel => IsCandidateInstalled ? "Update model" : "Download model";
    public string UseModelLabel => IsCandidateSelected ? "Selected model" : "Use this model";
    public string CandidateState => IsCandidateSelected ? "Selected for the assistant"
        : IsCandidateInstalled ? "Installed — select Use this model next" : "Not installed";
    public string DownloadModelIcon => IsCandidateInstalled ? "pack://application:,,,/Assets/check_for_updates_w.svg" : "pack://application:,,,/Assets/update.svg";
    public string UseModelIcon => IsUsePrimary ? "pack://application:,,,/Assets/ok_white.svg" : "pack://application:,,,/Assets/ok.svg";

    private bool CanManageModel() => !IsBusy && RuntimeAvailable && SelectedModelOption != null;
    private bool CanUseModel() => CanManageModel() && Models.Any(x => x.Name == SelectedModelOption!.Name);
    private bool CanSelectModel() => CanUseModel() && !IsCandidateSelected;
    private bool CanUseInstalledModel(LocalAiModel? model) => !IsBusy && RuntimeAvailable && model != null
        && ModelOptions.Any(x => x.Name == model.Name)
        && Models.Any(x => x.Name == model.Name && x.Digest == model.Digest)
        && !(_savedSelection?.Name == model.Name && _savedSelection.Digest == model.Digest);
    private bool CanRemoveInstalledModel(LocalAiModel? model) => !IsBusy && RuntimeAvailable && model != null
        && ModelOptions.Any(x => x.Name == model.Name)
        && Models.Any(x => x.Name == model.Name && x.Digest == model.Digest);

    [RelayCommand(CanExecute = nameof(CanRemoveInstalledModel), IncludeCancelCommand = true)]
    private async Task RemoveInstalledModelAsync(LocalAiModel model, CancellationToken cancellationToken)
    {
        SelectedModelOption = ModelOptions.First(x => x.Name == model.Name);
        await RemoveModelAsync(cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanUseInstalledModel), IncludeCancelCommand = true)]
    private async Task UseInstalledModelAsync(LocalAiModel model, CancellationToken cancellationToken)
    {
        SelectedModelOption = ModelOptions.First(x => x.Name == model.Name);
        await UseModelAsync(cancellationToken);
    }
    partial void OnSelectedModelOptionChanged(AiModelOptionViewModel? value)
    {
        ModelOperationStatus = IsCandidateSelected ? "This model is selected for Ask yAI."
            : IsCandidateInstalled ? "Already downloaded. Select Use this model to save your choice."
            : "Review the model license, then download. No account is required.";
        UpdateCommands();
    }

    [RelayCommand]
    private void OpenModelLicense()
    {
        try { if (SelectedModelOption != null) links.OpenHttpsUri(SelectedModelOption.LicenseUrl); }
        catch (Exception) { ModelOperationStatus = "Could not open the model license. Visit apache.org/licenses/LICENSE-2.0."; }
    }

    [RelayCommand(CanExecute = nameof(CanManageModel), IncludeCancelCommand = true)]
    private async Task DownloadModelAsync(CancellationToken cancellationToken)
    {
        var option = SelectedModelOption!;
        var isUpdate = IsCandidateInstalled;
        var action = isUpdate ? "Update" : "Download";
        var operation = isUpdate
            ? "Ollama will check this selected model and download any missing or changed layers. Existing layers are reused. If it is already current, no new model layers are needed. This does not update other model tags."
            : "Ollama will download this selected model from its model library.";
        var message = $"{action} {option.Name}?\n\n{option.Details}\n\n{operation}\n\nReview the Apache-2.0 license using View model license. Download size may change as model tags are updated. RAM use is higher than file size.\n\nUpdating this model also affects other applications using the same Ollama model tag. No scan records are sent. Cancelled transfers may keep cached layers for resuming.";
        if (AppMessageBox.Show(message, $"{action} local model", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        IsBusy = true;
        IsModelDownloading = true;
        ModelDownloadPercent = 0;
        ModelOperationStatus = isUpdate ? "Updating selected model…" : "Downloading selected model…";
        try
        {
            await modelService.PullAsync(option.Name, new Progress<LocalAiModelProgress>(value =>
            {
                ModelDownloadPercent = value.Percent;
                ModelOperationStatus = value.Message;
            }), cancellationToken);
            await ReloadModelsAsync(cancellationToken);

            if (!isUpdate && _savedSelection is null && RuntimeAvailable
                && Models.Count == 1 && Models[0].Name == option.Name)
            {
                try
                {
                    _savedSelection = await modelService.SelectAsync(option.Name, cancellationToken);
                    UpdateSelectionLabel();
                    ModelOperationStatus = "Model ready. You can now use Ask yAI.";
                }
                catch (OperationCanceledException)
                {
                    ModelOperationStatus = "Model installed. Selection was cancelled. Refresh to check the current selection.";
                }
                catch (Exception)
                {
                    ModelOperationStatus = "Model installed. Could not save the selection automatically. Select Use this model to retry.";
                }
                return;
            }

            ModelOperationStatus = (isUpdate ? "Model update completed." : "Model installed.")
                + (IsCandidateSelected ? " This model is selected for Ask yAI." : " Choose Use this model to save it for Ask yAI.");
        }
        catch (OperationCanceledException) { ModelOperationStatus = $"{action} cancelled or timed out. Ollama may retain layers for resuming; retry to continue."; }
        catch (System.IO.IOException ex) { ModelOperationStatus = ex.Message; }
        catch (Exception) { ModelOperationStatus = $"Model {action.ToLowerInvariant()} failed. Check Ollama, internet access and disk space, then retry. Refresh to check the current model and selection."; }
        finally { IsModelDownloading = false; IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanSelectModel), IncludeCancelCommand = true)]
    private async Task UseModelAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        try
        {
            _savedSelection = await modelService.SelectAsync(SelectedModelOption!.Name, cancellationToken);
            UpdateSelectionLabel();
            ModelOperationStatus = "Model selection saved for Ask yAI on this Windows account.";
        }
        catch (OperationCanceledException) { ModelOperationStatus = "Model selection cancelled or timed out. Refresh to check the current selection."; }
        catch (Exception) { ModelOperationStatus = "Could not save the model selection. Refresh the installed list and retry."; }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanUseModel), IncludeCancelCommand = true)]
    private async Task RemoveModelAsync(CancellationToken cancellationToken)
    {
        var model = SelectedModelOption!.Name;
        if (AppMessageBox.Show($"Remove {model} from Ollama on this computer?\n\nOther applications using this model will also lose access. You can download it again later. Other models and IntegrityGuard scan records are unchanged.",
            "Remove local model", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        IsBusy = true;
        try
        {
            await modelService.RemoveAsync(model, cancellationToken);
            await ReloadModelsAsync(cancellationToken);
            ModelOperationStatus = "Model removed. Other installed models were not requested for removal.";
        }
        catch (OperationCanceledException) { ModelOperationStatus = "Removal cancelled or timed out. Refresh to check whether Ollama completed it."; }
        catch (Exception) { ModelOperationStatus = "Could not complete removal or refresh its result. Refresh readiness before retrying."; }
        finally { IsBusy = false; }
    }

    private async Task ReloadModelsAsync(CancellationToken ct)
    {
        ApplyRuntime(await readiness.CheckRuntimeAsync(ct));
        _savedSelection = await modelService.GetSelectionAsync(ct);
        await UpdateCapabilitiesAsync(ct);
        UpdateSelectionLabel();
    }

    private async Task UpdateCapabilitiesAsync(CancellationToken ct)
    {
        if (!RuntimeAvailable)
        {
            foreach (var row in Models) row.CapabilitySummary = "Runtime unavailable; refresh to verify response-mode compatibility.";
            CompatibilityRecommendation = "Start Ollama and refresh to check model compatibility. Reviewed product help works without it.";
            return;
        }
        var fastCandidates = new List<string>();
        foreach (var row in Models)
        {
            if (!ModelOptions.Any(option => option.Name == row.Name))
            { row.CapabilitySummary = "This model is outside IntegrityGuard's supported model catalog."; continue; }
            var capabilities = await modelService.GetCapabilitiesAsync(row.Name, ct);
            row.CapabilitySummary = capabilities.Summary;
            if (capabilities.CanRequestFast) fastCandidates.Add(row.Name);
        }
        CompatibilityRecommendation = fastCandidates.Count > 0
            ? $"For generated Fast / Balanced answers, compatible installed choices are: {string.Join(", ", fastCandidates)}. Select Use this model to change your choice. Compatibility does not predict speed or code-fix quality."
            : "No installed supported model has verified Fast / Balanced compatibility. Reviewed help remains available; refresh after installing a compatible model. Deep Analysis availability is listed for each model.";
    }

    private void UpdateSelectionLabel()
    {
        foreach (var row in Models)
            row.IsSelected = _savedSelection?.Name == row.Name && _savedSelection.Digest == row.Digest;
        SelectedModelLabel = _savedSelection == null ? "No model selected for the assistant."
            : Models.Any(x => x.Name == _savedSelection.Name && x.Digest == _savedSelection.Digest)
                ? $"Selected for the assistant: {_savedSelection.Name}"
                : $"Saved selection: {_savedSelection.Name} — unavailable or updated. Refresh and choose Use this model again.";
        UpdateCommands();
    }

    public string PlatformMessage => launcher.CanInstall
        ? "Ollama is optional, installs separately, and needs at least 4 GiB of disk space plus space for models."
        : "Integrated setup currently supports Windows x64, Windows 10 22H2 or newer. A custom installation may still be detected through the local runtime check.";

    public bool ShowInstallerCheck => !RuntimeAvailable && !IsInstalled && !CanDownload && launcher.CanInstall;
    public bool ShowInstallerDownload => !RuntimeAvailable && !IsInstalled && CanDownload && launcher.CanInstall;
    public bool ShowStartOllama => !RuntimeAvailable && IsInstalled;
    public bool IsDeepAnalysisReady => RuntimeAvailable && Models.Any(model => model.IsSelected);
    public string ModelSetupActionLabel => IsDeepAnalysisReady ? "Manage models" : "Choose a model to download";
    public string SetupHeading => IsDeepAnalysisReady ? "Ready for Deep Analysis"
        : RuntimeAvailable ? "Choose a model" : IsInstalled ? "Start Ollama" : "Install Ollama";

    private bool CanOperate() => !IsBusy;
    private bool CanCheckSetup() => !IsBusy && launcher.CanInstall && !RuntimeAvailable;
    private bool CanInstallPackage() => !IsBusy && CanDownload && launcher.CanInstall && !RuntimeAvailable;
    private bool CanStartRuntime() => !IsBusy && IsInstalled && !RuntimeAvailable;

    partial void OnIsBusyChanged(bool value) => UpdateCommands();
    partial void OnCanDownloadChanged(bool value) => UpdateCommands();
    partial void OnRuntimeAvailableChanged(bool value) => UpdateCommands();
    partial void OnIsInstalledChanged(bool value) => UpdateCommands();
    private void UpdateCommands()
    {
        foreach (var option in ModelOptions)
        {
            option.IsInstalled = Models.Any(x => x.Name == option.Name);
            option.IsSelected = _savedSelection is { } saved && saved.Name == option.Name
                && Models.Any(x => x.Name == saved.Name && x.Digest == saved.Digest);
        }
        RefreshCommand.NotifyCanExecuteChanged();
        CheckSetupCommand.NotifyCanExecuteChanged();
        DownloadInstallerCommand.NotifyCanExecuteChanged();
        StartRuntimeCommand.NotifyCanExecuteChanged();
        DownloadModelCommand.NotifyCanExecuteChanged();
        UseModelCommand.NotifyCanExecuteChanged();
        RemoveModelCommand.NotifyCanExecuteChanged();
        UseInstalledModelCommand.NotifyCanExecuteChanged();
        RemoveInstalledModelCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsCandidateInstalled));
        OnPropertyChanged(nameof(ShowInstallerCheck));
        OnPropertyChanged(nameof(ShowInstallerDownload));
        OnPropertyChanged(nameof(ShowStartOllama));
        OnPropertyChanged(nameof(IsDeepAnalysisReady));
        OnPropertyChanged(nameof(ModelSetupActionLabel));
        OnPropertyChanged(nameof(SetupHeading));
        OnPropertyChanged(nameof(IsCandidateSelected));
        OnPropertyChanged(nameof(IsDownloadPrimary));
        OnPropertyChanged(nameof(IsUsePrimary));
        OnPropertyChanged(nameof(IsUseSecondary));
        OnPropertyChanged(nameof(DownloadModelLabel));
        OnPropertyChanged(nameof(UseModelLabel));
        OnPropertyChanged(nameof(CandidateState));
        OnPropertyChanged(nameof(DownloadModelIcon));
        OnPropertyChanged(nameof(UseModelIcon));
    }

    [RelayCommand]
    private void OpenRuntimeLicense()
    {
        try { links.OpenHttpsUri("https://github.com/ollama/ollama/blob/main/LICENSE"); }
        catch (Exception) { SetupStatus = "Could not open the runtime license. Visit github.com/ollama/ollama and select LICENSE."; }
    }

    [RelayCommand(CanExecute = nameof(CanCheckSetup), IncludeCancelCommand = true)]
    private async Task CheckSetupAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        CanDownload = false;
        _package = null;
        SetupStatus = "Checking the official Ollama release…";
        try
        {
            if (!launcher.CanInstall) { SetupStatus = PlatformMessage; return; }
            _package = await setup.GetPackageAsync(cancellationToken);
            SetupStatus = $"Ollama {_package.Version} · {_package.SizeLabel} download";
            CanDownload = true;
        }
        catch (OperationCanceledException) { SetupStatus = "Setup check cancelled or timed out. Please retry."; }
        catch (Exception) { SetupStatus = "Could not verify the official installer information. Check internet access and try again; no installer was downloaded."; }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanInstallPackage), IncludeCancelCommand = true)]
    private async Task DownloadInstallerAsync(CancellationToken cancellationToken)
    {
        var package = _package;
        if (package == null) return;
        var confirmation = $"Download Ollama {package.Version} ({package.SizeLabel}) from its official GitHub release and open setup?\n\nOllama is a separate MIT-licensed application. Review its license using View runtime license before proceeding. Complete the installer. If Ollama asks you to create an account, choose \"No thanks, I'll use Ollama locally\". Close the Run Ollama getting-started window and return here. IntegrityGuard will check automatically for Ollama. Model downloads are available separately under System & models.\n\nThe installer may update an existing installation. IntegrityGuard will not uninstall Ollama or delete existing models.";
        if (AppMessageBox.Show(confirmation, "Set up local AI runtime", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        IsBusy = true;
        IsDownloading = true;
        DownloadPercent = 0;
        var installerOpened = false;
        try
        {
            var progress = new Progress<LocalAiSetupProgress>(value =>
            {
                DownloadPercent = value.Percent;
                SetupStatus = $"{value.Message} {value.BytesReceived / 1_000_000d:0} / {value.TotalBytes / 1_000_000d:0} MB";
            });
            var path = await setup.DownloadAsync(package, progress, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            launcher.OpenInstaller(path);
            installerOpened = true;
            IsDownloading = false;
            SetupStatus = "Finish the Ollama installer and choose local use if asked. Waiting for Ollama to start…";

            using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            wait.CancelAfter(TimeSpan.FromMinutes(5));
            while (true)
            {
                var result = await readiness.CheckRuntimeAsync(wait.Token);
                if (result.IsAvailable)
                {
                    ApplyRuntime(result);
                    await UpdateCapabilitiesAsync(cancellationToken);
                    SetupStatus = "";
                    break;
                }

                await Task.Delay(TimeSpan.FromSeconds(2), wait.Token);
            }
        }
        catch (OperationCanceledException) when (installerOpened)
        {
            SetupStatus = cancellationToken.IsCancellationRequested
                ? "Stopped checking for Ollama. You can finish setup and check again with Refresh."
                : "Ollama hasn't responded yet. Finish setup, then select Start installed runtime or Refresh.";
        }
        catch (OperationCanceledException) { SetupStatus = "Download cancelled or timed out. Setup was not opened. Please retry."; }
        catch (Exception) when (installerOpened)
        {
            SetupStatus = "Ollama setup opened, but the readiness check failed. Finish setup, then select Refresh.";
        }
        catch (Exception ex) when (ex is System.IO.IOException) { SetupStatus = ex.Message; }
        catch (Exception) { SetupStatus = "Could not download or open verified Ollama setup. Check internet access and disk space, then retry."; }
        finally
        {
            IsDownloading = false;
            IsInstalled = launcher.IsInstalled;
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartRuntime), IncludeCancelCommand = true)]
    private async Task StartRuntimeAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        try
        {
            launcher.Start();
            SetupStatus = "Starting Ollama locally. It continues running in the background after this page closes.";
            for (var attempt = 0; attempt < 5; attempt++)
            {
                await Task.Delay(1000, cancellationToken);
                var result = await readiness.CheckRuntimeAsync(cancellationToken);
                if (!result.IsAvailable) continue;
                ApplyRuntime(result);
                await UpdateCapabilitiesAsync(cancellationToken);
                SetupStatus = "";
                return;
            }
            SetupStatus = "Ollama has not responded yet. Start it from Windows if needed, then refresh readiness.";
        }
        catch (OperationCanceledException) { SetupStatus = "Stopped waiting for Ollama. It may still be starting; refresh readiness to check."; }
        catch (Exception) { SetupStatus = "Could not start Ollama. Start it from the Windows Start menu, then refresh readiness."; }
        finally { IsBusy = false; }
    }

    public void CancelOperations()
    {
        RefreshCommand.Cancel(); CheckSetupCommand.Cancel(); DownloadInstallerCommand.Cancel(); StartRuntimeCommand.Cancel();
        DownloadModelCommand.Cancel(); UseModelCommand.Cancel(); RemoveModelCommand.Cancel();
        UseInstalledModelCommand.Cancel();
        RemoveInstalledModelCommand.Cancel();
    }

    [RelayCommand]
    private void Cancel() => CancelOperations();

    [RelayCommand(CanExecute = nameof(CanOperate), IncludeCancelCommand = true)]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        Status = "Checking local AI readiness…";
        try
        {
            IsInstalled = launcher.IsInstalled;
            var hardware = readiness.CheckHardware();
            HardwareHeadline = $"{hardware.Architecture} · {Size(hardware.TotalMemoryBytes)} RAM · {hardware.LogicalProcessors} logical processors";
            HardwareSummary = $"{hardware.Architecture} · {hardware.LogicalProcessors} logical processors\n"
                + $"RAM: {Size(hardware.TotalMemoryBytes)} total · {Size(hardware.AvailableMemoryBytes)} available\n"
                + $"Free space on user-profile drive: {Size(hardware.FreeDiskBytes)}";
            var result = await readiness.CheckRuntimeAsync(cancellationToken);
            ApplyRuntime(result);
            await UpdateCapabilitiesAsync(cancellationToken);
            _savedSelection = await modelService.GetSelectionAsync(cancellationToken);
            if (!_selectionLoaded)
            {
                var preferred = LocalAiModelCatalog.PreferredOption(_savedSelection?.Name, Models.Select(x => x.Name));
                SelectedModelOption = ModelOptions.First(x => x.Name == preferred.Name);
                _selectionLoaded = true;
                ModelOperationStatus = IsCandidateSelected ? "This model is selected for Ask yAI."
                    : IsCandidateInstalled ? "Already downloaded. Select Use this model to save your choice."
                    : "Review the model license, then download. No account is required.";
            }
            UpdateSelectionLabel();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Status = "Readiness check cancelled.";
        }
        catch (Exception)
        {
            Status = "Could not complete the readiness check. Please refresh and try again.";
        }
        finally { IsBusy = false; }
    }

    private void ApplyRuntime(LocalAiRuntimeStatus result)
    {
        RuntimeAvailable = result.IsAvailable;
        Status = !result.IsAvailable && launcher.CanInstall
            ? IsInstalled ? "Ollama is installed and hasn’t responded yet." : "Set up Ollama to use Deep Analysis."
            : result.Message;
        if (!result.IsAvailable)
        {
            if (RuntimeVersion == "Not checked") RuntimeVersion = "Unavailable";
            if (Models.Count > 0) Status += " Showing last known model details.";
            UpdateCommands();
            return;
        }
        RuntimeVersion = result.Version ?? "Unavailable";
        // Reconcile rather than reset: unchanged rows keep their controls and state.
        for (var i = Models.Count - 1; i >= 0; i--)
            if (!result.Models.Any(x => x.Name == Models[i].Name && x.Digest == Models[i].Digest && x.SizeBytes == Models[i].Model.SizeBytes))
                Models.RemoveAt(i);
        for (var i = 0; i < result.Models.Count; i++)
        {
            var incoming = result.Models[i];
            var existing = Models.FirstOrDefault(x => x.Name == incoming.Name && x.Digest == incoming.Digest);
            if (existing == null) Models.Insert(i, new InstalledAiModelViewModel(incoming));
            else if (Models.IndexOf(existing) != i) Models.Move(Models.IndexOf(existing), i);
        }
        ModelSummary = !result.IsAvailable ? "Start Ollama and refresh to list installed models."
            : Models.Count == 0 ? "No installed models. Choose a model below to download."
            : $"{Models.Count} installed model(s). Listing a model does not load it or confirm it is suitable for local chat.";
        UpdateCommands();
    }

    private static string Size(long? bytes) => bytes is { } value ? $"{value / (1024d * 1024 * 1024):0.0} GiB" : "unavailable";
}
