using System.Windows;
using System.Windows.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Views;

public partial class UpdateInstallDialog : Window
{
    private readonly UpdateManifest _manifest;
    private readonly IUpdateCheckService _updateCheckService;
    private CancellationTokenSource? _downloadCancellation;
    private bool _downloadInProgress;
    private readonly bool _includeAgent;

    public UpdateInstallDialog(string message, UpdateManifest manifest, IUpdateCheckService updateCheckService, bool includeAgent = false)
    {
        InitializeComponent();
        _manifest = manifest;
        _updateCheckService = updateCheckService;
        _includeAgent = includeAgent;
        if (includeAgent)
        {
            Title = "Install Windows Agent";
            TitleText.Text = "Install Windows Agent";
        }
        MessageText.Text = message;
    }

    public bool InstallerStarted { get; private set; }

    public string? ErrorMessage { get; private set; }

    private async void YesButton_Click(object sender, RoutedEventArgs e)
    {
        YesButton.IsEnabled = false;
        NoButton.IsEnabled = false;
        YesButton.Visibility = Visibility.Collapsed;
        NoButton.Visibility = Visibility.Collapsed;
        IconGlyph.Visibility = Visibility.Collapsed;
        InformationIcon.Visibility = Visibility.Visible;
        IconBadge.Background = System.Windows.Media.Brushes.Transparent;
        DownloadProgress.Visibility = Visibility.Visible;
        DownloadProgress.IsIndeterminate = true;
        MessageText.Text = _includeAgent ? "Downloading Agent installer…" : "Downloading update…";

        _downloadCancellation = new CancellationTokenSource();
        _downloadInProgress = true;
        var progress = new Progress<UpdateDownloadProgress>(ApplyProgress);

        try
        {
            var download = await _updateCheckService.DownloadInstallerAsync(
                _manifest,
                progress,
                _downloadCancellation.Token);
            MessageText.Text = "Starting the installer. IntegrityGuard will close.";
            _updateCheckService.LaunchInstaller(download.InstallerPath, _includeAgent);
            _downloadInProgress = false;
            InstallerStarted = true;
            System.Windows.Application.Current.Shutdown();
        }
        catch (OperationCanceledException)
        {
            _downloadInProgress = false;
            Close();
        }
        catch (Exception ex)
        {
            _downloadInProgress = false;
            DownloadProgress.Visibility = Visibility.Collapsed;
            IconBadge.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FEE2E2"));
            IconGlyph.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#DC2626"));
            IconGlyph.Text = "!";
            IconGlyph.Visibility = Visibility.Visible;
            InformationIcon.Visibility = Visibility.Collapsed;
            ErrorMessage = ex.Message;
            MessageText.Text = ex.Message;
            OkButton.Visibility = Visibility.Visible;
        }
    }

    private void ApplyProgress(UpdateDownloadProgress progress)
    {
        MessageText.Text = progress.Message;
        if (progress.Percent is double percent)
        {
            DownloadProgress.IsIndeterminate = false;
            DownloadProgress.Value = percent;
        }
        else
        {
            DownloadProgress.IsIndeterminate = true;
        }
    }

    private void NoButton_Click(object sender, RoutedEventArgs e) => Close();

    private void OkButton_Click(object sender, RoutedEventArgs e) => Close();

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_downloadInProgress)
        {
            _downloadCancellation?.Cancel();
            return;
        }

        Close();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_downloadInProgress)
        {
            _downloadCancellation?.Cancel();
        }

        _downloadCancellation?.Dispose();
        base.OnClosed(e);
    }
}
