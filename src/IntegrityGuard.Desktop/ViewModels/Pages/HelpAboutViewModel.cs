using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using Microsoft.Extensions.Configuration;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class HelpAboutViewModel : ViewModelBase
{
    public const string ProductWebsiteUrl = "https://integrityguard.ysaai.com/";
    public const string RegisterUrl = "https://integrityguard.ysaai.com/Register";
    public const string SupportUrl = "https://integrityguard.ysaai.com/Support";

    private readonly IExternalUriLauncherService _uriLauncher;
    private readonly string? _donationUrl;

    public HelpAboutViewModel(UpdateAvailabilityNotice updateAvailability,
        IConfiguration configuration, IExternalUriLauncherService uriLauncher)
    {
        UpdateAvailability = updateAvailability;
        _uriLauncher = uriLauncher;
        if (Uri.TryCreate(configuration["IntegrityGuard:DonationUrl"], UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo))
            _donationUrl = uri.AbsoluteUri;
    }

    public bool IsDonationAvailable => _donationUrl != null;

    [ObservableProperty]
    private string _donationFeedback = string.Empty;

    [ObservableProperty]
    private string _linkFeedback = string.Empty;

    [RelayCommand]
    private void OpenProductWebsite() => OpenOfficialPage(ProductWebsiteUrl);

    [RelayCommand]
    private void OpenRegistration() => OpenOfficialPage(RegisterUrl);

    [RelayCommand]
    private void OpenSupport() => OpenOfficialPage(SupportUrl);

    private void OpenOfficialPage(string url)
    {
        try
        {
            _uriLauncher.OpenHttpsUri(url);
            LinkFeedback = string.Empty;
        }
        catch (Exception)
        {
            LinkFeedback = "Could not open the page. Please try again.";
        }
    }

    [RelayCommand]
    private void Donate()
    {
        if (_donationUrl == null) return;
        try
        {
            _uriLauncher.OpenHttpsUri(_donationUrl);
            DonationFeedback = string.Empty;
        }
        catch (Exception)
        {
            DonationFeedback = "Could not open the donation page. Please try again.";
        }
    }

    public UpdateAvailabilityNotice UpdateAvailability { get; }

    public string ProductName => AppVersionInfo.ProductName;

    public string VersionLabel => AppVersionInfo.DisplayVersion;

    public string CopyrightNotice => $"© {DateTime.Now.Year} IntegrityGuard Authors";

    public string LicenseSummary =>
        "Licensed under the MIT License. The license file also lists third-party notices, including QuestPDF for PDF reports.";

    [ObservableProperty]
    private string _copyFeedback = string.Empty;

    [ObservableProperty]
    private string _licenseFeedback = string.Empty;

    [RelayCommand]
    private void CopyVersion()
    {
        try
        {
            Clipboard.SetText(VersionLabel);
            CopyFeedback = "Copied";
            LicenseFeedback = string.Empty;
        }
        catch (Exception)
        {
            CopyFeedback = "Could not copy";
        }
    }

    [RelayCommand]
    private void OpenLicense()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "LICENSE.txt");
        if (!File.Exists(path))
        {
            LicenseFeedback = "The license file was not found next to the app.";
            return;
        }

        try
        {
            LicenseFeedback = string.Empty;
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (Exception)
        {
            LicenseFeedback = "Could not open the license file.";
        }
    }
}
