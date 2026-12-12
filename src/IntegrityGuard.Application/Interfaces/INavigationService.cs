namespace IntegrityGuard.Application.Interfaces;

public interface INavigationService
{
    event Action<string>? NavigationRequested;
    void NavigateTo(string viewKey);
    string CurrentView { get; }
}
