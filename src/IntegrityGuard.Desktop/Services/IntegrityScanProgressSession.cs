using System.Windows;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.Services;

/// <summary>
/// Shows file-integrity progress, then transitions to security scanner progress when orchestration starts.
/// </summary>
public sealed class IntegrityScanProgressSession : IDisposable
{
    private readonly OperationProgressWindow _fileWindow;
    private readonly string _targetName;
    private readonly IReadOnlyList<string>? _securityScannerNames;
    private SecurityScanProgressWindow? _securityWindow;
    private bool _disposed;

    public IntegrityScanProgressSession(
        Window owner,
        string fileProgressTitle,
        string targetName,
        IReadOnlyList<string>? securityScannerNames)
    {
        _targetName = targetName;
        _securityScannerNames = securityScannerNames is { Count: > 0 } ? securityScannerNames : null;
        _fileWindow = new OperationProgressWindow(fileProgressTitle)
        {
            Owner = owner
        };
        SecurityProgress = new Progress<SecurityScanProgressReport>(OnSecurityProgress);
    }

    public IProgress<FileScanProgress> FileProgress => _fileWindow.Progress;

    public IProgress<SecurityScanProgressReport> SecurityProgress { get; }

    public CancellationToken CancellationToken => _fileWindow.CancellationToken;

    public void Show()
    {
        _fileWindow.Show();
        _fileWindow.Activate();
    }

    public void MarkFilePhaseCompleted(string message)
    {
        _fileWindow.MarkCompleted(message);
    }

    public void CloseAll()
    {
        if (_disposed)
        {
            return;
        }

        _securityWindow?.Close();
        _fileWindow.Close();
        _disposed = true;
    }

    public void Dispose() => CloseAll();

    public async Task WaitForSecurityDismissAsync()
    {
        if (_securityWindow is null)
        {
            return;
        }

        await _securityWindow.WaitUntilClosedAsync();
    }

    private void OnSecurityProgress(SecurityScanProgressReport report)
    {
        if (_securityScannerNames is null)
        {
            return;
        }

        _fileWindow.Dispatcher.Invoke(() =>
        {
            if (_securityWindow is null)
            {
                _fileWindow.Hide();
                _securityWindow = new SecurityScanProgressWindow(
                    _targetName,
                    _securityScannerNames,
                    "Scanning selected target for security vulnerabilities",
                    _fileWindow.CancellationToken,
                    _fileWindow.RequestCancel)
                {
                    Owner = _fileWindow.Owner
                };
                _securityWindow.Show();
                _securityWindow.Activate();
            }

            _securityWindow.ApplyReport(report);
        });
    }
}
