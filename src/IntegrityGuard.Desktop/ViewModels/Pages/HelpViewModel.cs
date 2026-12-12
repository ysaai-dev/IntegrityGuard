using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class HelpViewModel : ViewModelBase
{
    private static string _lastSectionKey = HelpSectionKeys.Search;

    private readonly AskAiWindowService _askAiWindows;

    public HelpViewModel(HelpSearchViewModel search, HelpAboutViewModel about, AskAiWindowService askAiWindows)
    {
        Search = search;
        About = about;
        _askAiWindows = askAiWindows;

        Sections =
        [
            new SettingsSectionItemViewModel(HelpSectionKeys.Search, "Help", "Setup, workflows and field help"),
            new SettingsSectionItemViewModel(HelpSectionKeys.About, "About", "Version and license"),
        ];

        SelectedSection = Sections.FirstOrDefault(s => s.Key == _lastSectionKey) ?? Sections[0];
    }

    public HelpSearchViewModel Search { get; }
    public HelpAboutViewModel About { get; }
    [RelayCommand]
    private void OpenAskAi() => _askAiWindows.Show();

    public ObservableCollection<SettingsSectionItemViewModel> Sections { get; }

    [ObservableProperty]
    private SettingsSectionItemViewModel? _selectedSection;

    public ViewModelBase ActiveSectionViewModel => SelectedSection?.Key switch
    {
        HelpSectionKeys.About => About,
        _ => Search,
    };

    partial void OnSelectedSectionChanged(SettingsSectionItemViewModel? value)
    {
        if (value is not null)
        {
            _lastSectionKey = value.Key;
        }

        OnPropertyChanged(nameof(ActiveSectionViewModel));
    }
}
