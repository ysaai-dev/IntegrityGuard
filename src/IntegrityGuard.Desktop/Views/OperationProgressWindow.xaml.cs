using System.ComponentModel;
using System.Windows;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Views;

public partial class OperationProgressWindow : Window
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private bool _operationFinished;

    public OperationProgressWindow(string title)
    {
        InitializeComponent();
        TitleText.Text = title;
        Title = title;
        Progress = new Progress<FileScanProgress>(UpdateProgress);
    }

    public IProgress<FileScanProgress> Progress { get; }
    public CancellationToken CancellationToken => _cancellationTokenSource.Token;

    public void RequestCancel()
    {
        if (!_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
            CurrentFileText.Text = "Cancelling...";
        }
    }

    private void UpdateProgress(FileScanProgress report)
    {
        Dispatcher.Invoke(() =>
        {
            CountText.Text = $"{report.FilesProcessed:N0} / {report.FilesDiscovered:N0} files";
            CurrentFileText.Text = string.IsNullOrWhiteSpace(report.CurrentFile)
                ? "Preparing..."
                : $"Current: {report.CurrentFile}";
        });
    }

    public void MarkCompleted(string message)
    {
        _operationFinished = true;
        Dispatcher.Invoke(() =>
        {
            CountText.Text = message;
            CurrentFileText.Text = string.Empty;
        });
    }

    public void SetBatchContext(string contextLine)
    {
        Dispatcher.Invoke(() =>
        {
            TitleText.Text = contextLine;
        });
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => RequestCancel();

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_operationFinished && !_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _cancellationTokenSource.Dispose();
        base.OnClosed(e);
    }
}
