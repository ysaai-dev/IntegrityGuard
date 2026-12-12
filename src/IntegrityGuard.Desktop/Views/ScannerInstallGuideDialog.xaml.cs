using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class ScannerInstallGuideDialog : Window
{
    private readonly ISecurityScannerInstallLinkService _installLinks;
    private readonly ScannerInstallGuide _guide;

    public Task? InstallCompletion { get; private set; }

    public ScannerInstallGuideDialog(ScannerInstallGuide guide, ISecurityScannerInstallLinkService installLinks)
    {
        InitializeComponent();
        _guide = guide;
        _installLinks = installLinks;

        Title = guide.Title;
        TitleText.Text = guide.Title;
        IntroText.Text = guide.Introduction;
        StepsText.Text = FormatSteps(guide.Steps);

        InstallScriptButton.Label = guide.InstallScriptButtonLabel ?? "Run installer";
        InstallScriptButton.ToolTip = "Wait until the installer window says it finished.";
        InstallScriptButton.Visibility = string.IsNullOrWhiteSpace(guide.InstallScriptRelativePath)
            ? Visibility.Collapsed
            : Visibility.Visible;

        AdvancedLinks.Inlines.Add(new Run("Advanced: "));
        if (!string.IsNullOrWhiteSpace(guide.DownloadUrl))
        {
            var download = new Hyperlink(new Run(guide.DownloadButtonLabel));
            download.Click += Download_Click;
            AdvancedLinks.Inlines.Add(download);
            AdvancedLinks.Inlines.Add(new Run("  ·  "));
        }

        var vendor = new Hyperlink(new Run(guide.VendorGuideButtonLabel));
        vendor.Click += VendorGuide_Click;
        AdvancedLinks.Inlines.Add(vendor);
    }

    private static string FormatSteps(IReadOnlyList<string> steps)
    {
        if (steps.Count == 0)
        {
            return string.Empty;
        }

        return string.Join(
            Environment.NewLine + Environment.NewLine,
            steps.Select((step, index) => $"{index + 1}. {step}"));
    }

    private async void InstallScript_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_guide.InstallScriptRelativePath))
        {
            return;
        }

        var scriptPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, _guide.InstallScriptRelativePath));

        if (!File.Exists(scriptPath))
        {
            AppMessageBox.Show(
                $"Installer script not found:{Environment.NewLine}{scriptPath}{Environment.NewLine}{Environment.NewLine}"
                + "Reinstall IntegrityGuard from the latest setup, then try again.",
                _guide.Title,
                MessageBoxButton.OK,
                MessageBoxImage.Warning,
                owner: this);
            return;
        }

        InstallScriptButton.IsEnabled = false;
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = scriptPath,
                WorkingDirectory = Path.GetDirectoryName(scriptPath)!,
                UseShellExecute = true
            }) ?? throw new InvalidOperationException("The scanner installer could not be started.");
            InstallStatusText.Text = "Setup is running. When the installer asks you to press any key, press a key in that window.";
            InstallCompletion = process.WaitForExitAsync();
            await InstallCompletion;

            if (!IsVisible) return;
            if (process.ExitCode == 0)
                Close();
            else
                InstallStatusText.Text = "Setup did not complete. Close this guide to refresh scanner status, or run setup again.";
        }
        catch (Exception ex)
        {
            if (IsVisible)
                AppMessageBox.Show(ex.Message, _guide.Title, MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
        }
        finally { if (IsVisible) InstallScriptButton.IsEnabled = true; }
    }

    private void Download_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_guide.DownloadUrl))
        {
            return;
        }

        try
        {
            _installLinks.OpenUri(_guide.DownloadUrl);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Open link", MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
        }
    }

    private void VendorGuide_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _installLinks.OpenUri(_guide.VendorGuideUrl);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Open link", MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }
}
