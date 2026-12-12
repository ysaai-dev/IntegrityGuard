using CommunityToolkit.Mvvm.ComponentModel;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public partial class PlaceholderPageViewModel : ViewModelBase
{
    public PlaceholderPageViewModel(string title, string description)
    {
        Title = title;
        Description = description;
    }

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _description;
}

