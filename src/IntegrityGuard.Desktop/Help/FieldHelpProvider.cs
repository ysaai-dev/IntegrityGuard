using System.IO;
using System.Text.Json;

namespace IntegrityGuard.Desktop.Help;

public static class FieldHelpProvider
{
    private static IReadOnlyDictionary<string, string>? _topics;

    public static IReadOnlyDictionary<string, string> GetAllTopics()
    {
        _topics ??= LoadTopics();
        return _topics;
    }

    public static string GetDescription(string topicKey)
    {
        _topics ??= LoadTopics();

        if (_topics.TryGetValue(topicKey, out var description))
        {
            return description;
        }

        return $"No help text is configured for '{topicKey}'. Add it to Help/field-help-topics.json.";
    }

    private static IReadOnlyDictionary<string, string> LoadTopics()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Help", "field-help-topics.json");
        if (!File.Exists(path))
        {
            return new Dictionary<string, string>();
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
               ?? new Dictionary<string, string>();
    }
}
