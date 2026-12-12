using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Services;

/// <summary>
/// Last successful app-update check, shared so Settings and Help → About show the same indicator.
/// </summary>
public sealed partial class UpdateAvailabilityNotice : ObservableObject
{
    [ObservableProperty]
    private bool _isUpdateAvailable;

    /// <summary>Version summary from the last successful check, used as a tooltip. Empty when no update is available.</summary>
    [ObservableProperty]
    private string _detail = string.Empty;

    /// <summary>Newer version from the last successful check. Empty when no update is available.</summary>
    [ObservableProperty]
    private string _latestVersion = string.Empty;

    /// <summary>
    /// A failed check leaves the previous indicator in place.
    /// A successful check with no newer version clears it.
    /// </summary>
    public void Apply(UpdateCheckResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            return;
        }

        if (result.UpdateAvailable && result.Manifest is not null)
        {
            IsUpdateAvailable = true;
            LatestVersion = result.LatestVersion ?? result.Manifest.LatestVersion;
            Detail = string.IsNullOrWhiteSpace(result.UserMessage)
                ? $"Version {LatestVersion} is available."
                : result.UserMessage;
            return;
        }

        IsUpdateAvailable = false;
        LatestVersion = string.Empty;
        Detail = string.Empty;
    }
}
