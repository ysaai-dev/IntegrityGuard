using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Licensing;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsLicenseViewModel : ViewModelBase
{
    private readonly ProductLicenseStore _store;

    public SettingsLicenseViewModel(ProductLicenseStore store)
    {
        _store = store;
        Refresh();
    }

    [ObservableProperty] private string _status = "Not activated";
    [ObservableProperty] private string _details = string.Empty;
    [ObservableProperty] private string _feedback = string.Empty;
    [ObservableProperty] private string _licenseText = string.Empty;

    partial void OnLicenseTextChanged(string value) => ActivateCommand.NotifyCanExecuteChanged();

    [RelayCommand]
    private void RenewLicense()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://integrityguard.ysaai.com/Renew") { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        { Feedback = "Open https://integrityguard.ysaai.com/Renew in your browser to renew your free license."; }
    }

    private bool CanActivate() => !string.IsNullOrWhiteSpace(LicenseText);

    [RelayCommand(CanExecute = nameof(CanActivate))]
    private async Task ActivateAsync()
    {
        try
        {
            var result = await _store.ActivateAsync(LicenseText);
            if (result.CanImport)
            {
                Apply(result);
                LicenseText = string.Empty;
            }
            else Feedback = result.Message + " Your saved license has not changed.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback = "Could not save activation. Check folder permissions and try again.";
        }
    }

    [RelayCommand]
    private void Refresh()
    {
        try { Apply(_store.Load()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = "Unable to read license";
            Details = string.Empty;
            Feedback = "The saved license could not be read. Check file permissions and try again.";
        }
    }

    private void Apply(ProductLicenseStatus result)
    {
        Status = result.Status;
        Feedback = result.Status switch
        {
            "Expired" => ExpiredFeedback(result),
            "Not activated" => LicenseWorkPolicy.RegistrationMessage,
            _ => result.Message
        };
        Details = result.License is { } license
            ? $"Licensed to: {license.FullName}\nCompany: {license.CompanyName}\nEmail: {license.Email}\nEdition: {license.Edition}\nLicense ID: {license.LicenseId}\nExpires: {license.ExpiresUtc:yyyy-MM-dd HH:mm} UTC"
            : string.Empty;
    }

    private static string ExpiredFeedback(ProductLicenseStatus result)
    {
        if (result.License is null) return result.Message;
        var ends = result.License.ExpiresUtc.Add(LicenseWorkPolicy.Grace);
        if (DateTime.UtcNow < ends)
            return $"This free license expired on {result.License.ExpiresUtc:yyyy-MM-dd} UTC. You can still add a folder, create a baseline, and start an Agent job until {ends:yyyy-MM-dd} UTC. Choose Renew free license to open https://integrityguard.ysaai.com/Renew, then paste the emailed key here. Buy me a coffee does not renew a license. Saved scans and restore stay available.";
        return LicenseWorkPolicy.Decide(result, DateTime.UtcNow).BlockMessage ?? result.Message;
    }
}
