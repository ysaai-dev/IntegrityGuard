namespace IntegrityGuard.Desktop.ViewModels;

public sealed class HelpTopicRowViewModel(string key, string groupName, string title, string description, string preview, string searchTerms = "")
{
    public string Key { get; } = key;
    public string GroupName { get; } = groupName;
    public string Title { get; } = title;
    public string Description { get; } = description;
    public string Preview { get; } = preview;
    public string SearchTerms { get; } = searchTerms;
}
