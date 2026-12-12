using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class BaselinesViewModel : ViewModelBase
{
    private readonly IBaselineService _baselineService;
    private List<BaselineItemViewModel> _allBaselines = [];

    public BaselinesViewModel(IBaselineService baselineService)
    {
        _baselineService = baselineService;
        BaselinesPager.PageChanged += () => GridPaginationApplier.Apply(Baselines, _allBaselines, BaselinesPager);
        _ = LoadAsync();
    }

    public GridPaginationViewModel BaselinesPager { get; } = new();

    public ObservableCollection<BaselineItemViewModel> Baselines { get; } = [];

    [ObservableProperty]
    private BaselineItemViewModel? _selectedBaseline;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand(CanExecute = nameof(CanSetActive))]
    private async Task SetActiveAsync()
    {
        if (SelectedBaseline is null || SelectedBaseline.IsActive)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _baselineService.SetActiveBaselineAsync(SelectedBaseline.Id);
            StatusMessage = "Baseline activated.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Set Active", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteBaselineAsync()
    {
        if (SelectedBaseline is null)
        {
            return;
        }

        var confirm = AppMessageBox.Show(
            "Delete this baseline? This cannot be undone.",
            "Confirm Delete",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _baselineService.DeleteBaselineAsync(SelectedBaseline.Id);
            StatusMessage = "Baseline deleted.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppMessageBox.Show(ex.Message, "Delete Baseline", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedBaselineChanged(BaselineItemViewModel? value)
    {
        SetActiveCommand.NotifyCanExecuteChanged();
        DeleteBaselineCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        SetActiveCommand.NotifyCanExecuteChanged();
        DeleteBaselineCommand.NotifyCanExecuteChanged();
    }

    private bool CanSetActive() => SelectedBaseline is not null && !SelectedBaseline.IsActive && !IsBusy;
    private bool CanDelete() => SelectedBaseline is not null && !SelectedBaseline.IsActive && !IsBusy;

    private async Task LoadAsync()
    {
        BaselinesPager.PrepareForNewFilter();
        var items = await _baselineService.GetAllBaselinesAsync();

        _allBaselines = items.Select(item => new BaselineItemViewModel(item)).ToList();
        GridPaginationApplier.Apply(Baselines, _allBaselines, BaselinesPager);

        SetActiveCommand.NotifyCanExecuteChanged();
        DeleteBaselineCommand.NotifyCanExecuteChanged();
    }
}
