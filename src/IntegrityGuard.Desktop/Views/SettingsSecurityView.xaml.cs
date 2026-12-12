using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class SettingsSecurityView : UserControl
{
    private SettingsSecurityViewModel? _viewModel;

    public SettingsSecurityView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => AttachViewModel(DataContext as SettingsSecurityViewModel);
        Loaded += (_, _) =>
        {
            AttachViewModel(DataContext as SettingsSecurityViewModel);
            UpdateNvdKeySavedOverlay();
        };
    }

    private void AttachViewModel(SettingsSecurityViewModel? viewModel)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        }

        _viewModel = viewModel;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        }

        UpdateNvdKeySavedOverlay();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SettingsSecurityViewModel.HasSavedNvdApiKeyInApp))
        {
            UpdateNvdKeySavedOverlay();
        }
    }

    private async void SaveNvdApiKey_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        await _viewModel.SaveDependencyCheckNvdApiKeyAsync(NvdApiKeyBox.Password);
        NvdApiKeyBox.Clear();
        UpdateNvdKeySavedOverlay();
    }

    private void NvdApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e) => UpdateNvdKeySavedOverlay();

    private void NvdApiKeyBox_GotFocus(object sender, RoutedEventArgs e) =>
        NvdKeySavedOverlay.Visibility = Visibility.Collapsed;

    private void NvdApiKeyBox_LostFocus(object sender, RoutedEventArgs e) => UpdateNvdKeySavedOverlay();

    private void UpdateNvdKeySavedOverlay()
    {
        var showSavedMask = _viewModel?.HasSavedNvdApiKeyInApp == true
                            && string.IsNullOrEmpty(NvdApiKeyBox.Password);
        NvdKeySavedOverlay.Visibility = showSavedMask ? Visibility.Visible : Visibility.Collapsed;
    }
}
