using System.Windows;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Views;

public partial class FtpOperationProgressWindow : Window
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();

    public FtpOperationProgressWindow()
    {
        InitializeComponent();
        Progress = new Progress<FtpDownloadProgress>(UpdateProgress);
    }

    public IProgress<FtpDownloadProgress> Progress { get; }

    public CancellationToken CancellationToken => _cancellationTokenSource.Token;

    private void UpdateProgress(FtpDownloadProgress report)
    {
        Dispatcher.Invoke(() =>
        {
            CountText.Text = report.FilesDiscovered > 0
                ? $"Downloaded {report.FilesCompleted} of {report.FilesDiscovered} (skipped {report.FilesSkipped})"
                : "Discovering files...";

            CurrentFileText.Text = string.IsNullOrWhiteSpace(report.CurrentRelativePath)
                ? string.Empty
                : report.CurrentRelativePath;

            if (report.FilesDiscovered > 0)
            {
                ProgressBar.IsIndeterminate = false;
                ProgressBar.Maximum = report.FilesDiscovered;
                ProgressBar.Value = report.FilesCompleted;
            }
            else
            {
                ProgressBar.IsIndeterminate = true;
            }
        });
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cancellationTokenSource.Cancel();
    }

    protected override void OnClosed(EventArgs e)
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
        base.OnClosed(e);
    }
}
