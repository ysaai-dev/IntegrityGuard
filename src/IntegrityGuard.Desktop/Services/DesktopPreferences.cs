using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace IntegrityGuard.Desktop.Services;

public sealed partial class DesktopPreferences : ObservableObject
{
    private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "desktop-preferences.json");
    public static DesktopPreferences Current { get; } = Load();
    [ObservableProperty] private bool _minimizeToTray = true;
    [ObservableProperty] private bool _notifyAgentCompletion = true;
    [ObservableProperty] private bool _trayHintShown;
    private bool _saveEnabled;
    private static DesktopPreferences Load()
    {
        DesktopPreferences preferences;
        try { preferences = JsonSerializer.Deserialize<DesktopPreferences>(File.ReadAllText(FilePath)) ?? new(); }
        catch { preferences = new(); }
        preferences._saveEnabled = true;
        return preferences;
    }
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_saveEnabled) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            File.Move(temp, FilePath, true);
        }
        catch (Exception ex) { Serilog.Log.Warning(ex, "Could not save Desktop preferences."); }
    }
}
