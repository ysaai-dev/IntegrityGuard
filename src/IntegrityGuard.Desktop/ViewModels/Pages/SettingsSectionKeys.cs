namespace IntegrityGuard.Desktop.ViewModels.Pages;

public static class SettingsSectionKeys
{
    public const string Sources = "sources";
    public const string Security = "security";
    public const string Agent = "agent";
    public const string Email = "email";
    public const string License = "license";
    public const string AiAssistant = "ai-assistant";
}

public sealed class SettingsSectionItemViewModel(string key, string title, string description)
{
    public string Key { get; } = key;
    public string Title { get; } = title;
    public string Description { get; } = description;
}

