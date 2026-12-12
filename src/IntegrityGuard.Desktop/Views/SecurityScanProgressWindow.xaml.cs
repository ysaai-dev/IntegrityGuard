using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Views;

public partial class SecurityScanProgressWindow : Window
{
    private readonly CancellationTokenSource? _ownedCancellationTokenSource = new();
    private readonly CancellationToken _cancellationToken;
    private readonly Action? _requestParentCancel;
    private readonly ObservableCollection<SecurityScanProgressRowViewModel> _rows = [];
    private readonly StringBuilder _log = new();
    private readonly DispatcherTimer _elapsedTimer;
    private readonly DateTimeOffset _startedUtc = DateTimeOffset.UtcNow;
    private readonly TaskCompletionSource _closedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _operationFinished;
    private bool _verificationOutcomeShown;

    public SecurityScanProgressWindow(
        string targetName,
        IReadOnlyList<string> scannerNames,
        string? subtitle = null,
        CancellationToken cancellationToken = default,
        Action? requestParentCancel = null)
    {
        InitializeComponent();
        _cancellationToken = cancellationToken == default
            ? _ownedCancellationTokenSource!.Token
            : cancellationToken;
        _requestParentCancel = requestParentCancel;
        TargetNameText.Text = targetName;
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            SubtitleText.Text = subtitle;
        }

        foreach (var name in scannerNames)
        {
            _rows.Add(new SecurityScanProgressRowViewModel
            {
                ScannerName = name,
                State = SecurityScannerProgressState.Pending,
                StatusText = "Pending"
            });
        }

        ScannerItems.ItemsSource = _rows;
        UpdateSummary(0, _rows.Count);

        Progress = new Progress<SecurityScanProgressReport>(ApplyReport);

        _elapsedTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _elapsedTimer.Tick += (_, _) => UpdateElapsed();
        _elapsedTimer.Start();
        UpdateElapsed();
    }

    public IProgress<SecurityScanProgressReport> Progress { get; }

    public CancellationToken CancellationToken => _cancellationToken;

    public Task WaitUntilClosedAsync() => _closedTcs.Task;

    public void ApplyReport(SecurityScanProgressReport report)
    {
        Dispatcher.Invoke(() =>
        {
            if (_verificationOutcomeShown) return;
            foreach (var entry in report.Scanners)
            {
                var row = _rows.FirstOrDefault(r =>
                    string.Equals(r.ScannerName, entry.ScannerName, StringComparison.OrdinalIgnoreCase));
                if (row is null)
                {
                    continue;
                }

                row.State = entry.State;
                row.StatusText = entry.Detail ?? entry.State.ToString();
            }

            UpdateSummary(report.CompletedCount, report.TotalCount);
            OverallProgress.Value = report.TotalCount == 0
                ? 0
                : report.CompletedCount * 100d / report.TotalCount;

            if (!string.IsNullOrWhiteSpace(report.LogLine))
            {
                if (_log.Length > 0)
                {
                    _log.AppendLine();
                }

                _log.Append(report.LogLine);
            }

            if (report.Phase == SecurityScanProgressPhase.Completed)
            {
                MarkCompleted();
            }
        });
    }

    public void MarkCompleted(string? badgeText = "Complete")
    {
        _operationFinished = true;
        Dispatcher.Invoke(() =>
        {
            PhaseBadgeText.Text = badgeText ?? "Complete";
            PhaseBadge.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#ECFDF5")!);
            PhaseBadgeText.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#16A34A")!);
            EnterDismissMode("Scan finished. Review the log, then close when ready.");
            _elapsedTimer.Stop();
            UpdateElapsed();
        });
    }

    public void ShowVerificationOutcome(string status, string scanner, string rule, string relativePath)
    {
        Dispatcher.Invoke(() =>
        {
            _verificationOutcomeShown = true;
            _operationFinished = true;
            var absent = status == "Not detected in successful rescan";
            var remains = status == "Still detected";
            var cancelled = status.StartsWith("Verification cancelled", StringComparison.Ordinal);
            var badge = absent ? "Not detected" : remains ? "Still detected" : cancelled ? "Cancelled" : "Not confirmed";
            var explanation = absent ? "The selected issue was not reported in the successful rescan. Other findings may remain."
                : remains ? "The selected issue is still reported. Correct it manually, then verify again."
                : cancelled ? "Verification was cancelled. The fix has not been confirmed."
                : "Verification failed or the scanner was unavailable. The fix has not been confirmed; review the log and retry.";
            Title = "Fix verification result";
            HeaderText.Text = "Fix verification";
            PhaseBadgeText.Text = badge;
            PhaseBadge.Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(absent ? "#ECFDF5" : remains ? "#FFFBEB" : cancelled ? "#F1F5F9" : "#FEF2F2")!);
            PhaseBadgeText.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(absent ? "#15803D" : remains ? "#92400E" : cancelled ? "#64748B" : "#B91C1C")!);
            OverallProgress.Foreground = PhaseBadgeText.Foreground;
            static string Short(string text) => text.Length > 110 ? text[..107] + "..." : text;
            EnterDismissMode($"{explanation}\n\nIssue: {Short(rule)}\nFile: {Short(relativePath)}\n\nVerify fix did not edit files or accept a baseline.");
            foreach (var row in _rows)
            {
                row.State = absent || remains ? SecurityScannerProgressState.Completed : cancelled ? SecurityScannerProgressState.Skipped : SecurityScannerProgressState.Failed;
                row.StatusText = absent || remains ? "Scan completed" : "Not confirmed";
            }
            SummaryText.Text = $"{scanner}: {badge}";
            OverallProgress.Value = 100;
            _elapsedTimer.Stop();
            UpdateElapsed();
            _log.AppendLine().AppendLine($"Selected issue: {rule}").AppendLine($"File: {relativePath}").AppendLine($"Verification outcome: {status}");
        });
    }

    public void MarkCancelled()
    {
        _operationFinished = true;
        Dispatcher.Invoke(() =>
        {
            PhaseBadgeText.Text = "Cancelled";
            PhaseBadge.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F1F5F9")!);
            PhaseBadgeText.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#64748B")!);
            EnterDismissMode("Scan cancelled. Close when finished reviewing.");
            _elapsedTimer.Stop();
        });
    }

    private void EnterDismissMode(string? subtitleHint)
    {
        CancelButton.Label = "Close";
        CancelButton.IsEnabled = true;
        CancelButton.IsDefault = true;
        if (!string.IsNullOrWhiteSpace(subtitleHint))
        {
            SubtitleText.Text = subtitleHint;
        }
    }

    private void UpdateSummary(int completed, int total)
    {
        SummaryText.Text = total == 0
            ? "No scanners selected"
            : $"{completed} of {total} scanners completed";
    }

    private void UpdateElapsed()
    {
        var elapsed = DateTimeOffset.UtcNow - _startedUtc;
        ElapsedText.Text = $"Elapsed: {elapsed:mm\\:ss}";
    }

    private void ViewLog_Click(object sender, RoutedEventArgs e)
    {
        var body = _log.Length == 0
            ? "No log entries yet."
            : _log.ToString();

        var dialog = new SecurityScanLogDialog(body)
        {
            Owner = this
        };
        dialog.ShowDialog();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (_operationFinished)
        {
            Close();
            return;
        }

        RequestCancel();
        CancelButton.IsEnabled = false;
        PhaseBadgeText.Text = "Cancelling…";
    }

    private void RequestCancel()
    {
        _requestParentCancel?.Invoke();
        _ownedCancellationTokenSource?.Cancel();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_operationFinished && _cancellationToken.CanBeCanceled && !_cancellationToken.IsCancellationRequested)
        {
            RequestCancel();
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _elapsedTimer.Stop();
        _ownedCancellationTokenSource?.Dispose();
        _closedTcs.TrySetResult();
        base.OnClosed(e);
    }
}

public sealed class SecurityScanProgressRowViewModel : INotifyPropertyChanged
{
    private SecurityScannerProgressState _state;
    private string _statusText = "Pending";

    public required string ScannerName { get; init; }

    public SecurityScannerProgressState State
    {
        get => _state;
        set
        {
            if (_state == value)
            {
                return;
            }

            _state = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(State)));
        }
    }

    public string StatusText
    {
        get => _statusText;
        set
        {
            if (_statusText == value)
            {
                return;
            }

            _statusText = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
