using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class InstalledAiModelViewModel(LocalAiModel model) : ObservableObject
{
    public LocalAiModel Model { get; } = model;
    public string Name => Model.Name;
    public string Digest => Model.Digest;
    public string DownloadSize => Model.DownloadSize;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UseActionLabel))]
    private bool _isSelected;
    [ObservableProperty] private string _capabilitySummary = "Response-mode compatibility not checked.";
    public string UseActionLabel => IsSelected ? "Selected model" : "Use this model";
}
