using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class AiModelOptionViewModel(LocalAiModelOption option) : ObservableObject
{
    public string Name => option.Name;
    public string Details => option.Details;
    public string LicenseUrl => option.LicenseUrl;
    public string Label => option.Label + (IsSelected ? " · Selected" : IsInstalled ? " · Installed" : "");
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Label))] private bool _isInstalled;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Label))] private bool _isSelected;
}
