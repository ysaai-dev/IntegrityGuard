using System.Collections.ObjectModel;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed class NavigationGroupViewModel(string title, IEnumerable<NavigationItemViewModel> items)
{
    public string Title { get; } = title;

    public ObservableCollection<NavigationItemViewModel> Items { get; } = new(items);
}

public sealed class NavigationItemViewModel(
    string title,
    string key,
    string description,
    string iconGlyph,
    string? iconSvgPackUri = null)
{
    public string Title { get; } = title;

    public string Key { get; } = key;

    public string Description { get; } = description;

    /// <summary>Segoe MDL2 Assets glyph when <see cref="IconSvgPackUri"/> is not set.</summary>
    public string IconGlyph { get; } = iconGlyph;

    public string? IconSvgPackUri { get; } = iconSvgPackUri;

    public bool HasSvgIcon => !string.IsNullOrEmpty(IconSvgPackUri);
}
