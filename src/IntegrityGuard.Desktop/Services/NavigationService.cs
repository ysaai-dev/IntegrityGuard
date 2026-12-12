using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Desktop.Services;

public sealed class NavigationService : INavigationService
{
    private string _currentView = "Dashboard";

    public event Action<string>? NavigationRequested;

    public string CurrentView => _currentView;

    public void NavigateTo(string viewKey)
    {
        _currentView = viewKey;
        NavigationRequested?.Invoke(viewKey);
    }
}
