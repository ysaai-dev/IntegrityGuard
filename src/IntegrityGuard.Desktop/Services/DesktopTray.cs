using System.Windows;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Views;
using System.Windows.Threading;
using IntegrityGuard.Infrastructure.Services;
using Forms = System.Windows.Forms;

namespace IntegrityGuard.Desktop.Services;

public sealed class DesktopTray : IDisposable
{
    private readonly Window _window;
    private readonly INavigationService _navigation;
    private readonly ScanNavigationState _scanNavigation;
    private AgentNotificationWindow? _notification;
    private readonly Queue<(AgentJob Job, AgentJobState State)> _pendingNotifications = new();
    private readonly Forms.NotifyIcon _icon;
    private readonly System.Drawing.Icon _image;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Dictionary<Guid, string> _seen = new();
    private bool _busy;
    private bool _disposed;
    private readonly TrayWindowController _trayWindow;
    public DesktopTray(Window window, INavigationService navigation, ScanNavigationState scanNavigation)
    {
        _window = window;
        _navigation = navigation;
        _scanNavigation = scanNavigation;
        using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/IntegrityGuard.Tray.ico"))!.Stream;
        _image = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
        _icon = new Forms.NotifyIcon { Icon = _image, Text = "IntegrityGuard by YSAAI", Visible = true };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open IntegrityGuard", null, (_, _) => Restore());
        menu.Items.Add("Exit", null, (_, _) => _window.Dispatcher.Invoke(_window.Close));
        _icon.ContextMenuStrip = menu;
        _icon.DoubleClick += (_, _) => Restore();
        _icon.BalloonTipClicked += (_, _) => Restore();
        _trayWindow = new TrayWindowController(window, () => DesktopPreferences.Current.MinimizeToTray, NotifyHiddenToTray);
        _window.Closed += WindowClosed;
        _timer.Tick += Poll;
        _ = ReadStatesAsync(true);
        _timer.Start();
        Serilog.Log.Information("Desktop notification monitor started. Store: {Directory}; enabled: {Enabled}", DevelopmentAgent.Store.DirectoryPath, DesktopPreferences.Current.NotifyAgentCompletion);
    }
    private void NotifyHiddenToTray()
    {
        if (!DesktopPreferences.Current.TrayHintShown)
        {
            _icon.ShowBalloonTip(5000, "IntegrityGuard is still running", "Double-click the tray icon to open IntegrityGuard. Right-click it to exit.", Forms.ToolTipIcon.Info);
            DesktopPreferences.Current.TrayHintShown = true;
        }
    }
    private void Restore() => _window.Dispatcher.Invoke(_trayWindow.Restore);
    private async void Poll(object? sender, EventArgs e) => await ReadStatesAsync(false);
    private async Task ReadStatesAsync(bool initial)
    {
        if (_busy || _disposed) return;
        _busy = true;
        try
        {
            var states = await Task.Run(() =>
            {
                var store = new AgentJobStore(DevelopmentAgent.Store.DirectoryPath);
                return store.Load().Select(job => (job, state: store.State(job.Id))).ToList();
            });
            if (_disposed) return;
            foreach (var (job, state) in states)
            {
                if (state is null) continue;
                var token = $"{state.LastRun:O}|{state.Status}";
                var known = _seen.TryGetValue(job.Id, out var previous);
                _seen[job.Id] = token;
                if (initial || previous == token || state.LastRun is null) continue;
                if (state.Status is not ("Completed" or "Completed with warnings" or "Failed" or "Cancelled" or "Interrupted")) continue;
                if (!known && state.LastRun < _started) continue;
                if (!DesktopPreferences.Current.NotifyAgentCompletion || !_icon.Visible) continue;
                if (_pendingNotifications.Count >= 20) _pendingNotifications.Dequeue();
                Serilog.Log.Information("Desktop notification queued for job {JobId}, status {Status}, scan {ScanId}", job.Id, state.Status, state.ScanId);
                _pendingNotifications.Enqueue((job, state));
                ShowNextNotification();
            }
        }
        catch (Exception ex) { Serilog.Log.Warning(ex, "Desktop Agent notification refresh unavailable."); }
        finally { _busy = false; }
    }
    private void ShowNextNotification()
    {
        if (_disposed || _notification is not null || _pendingNotifications.Count == 0) return;
        if (!DesktopPreferences.Current.NotifyAgentCompletion) { _pendingNotifications.Clear(); return; }
        var (job, state) = _pendingNotifications.Dequeue();
        var notification = new AgentNotificationWindow(job, state, () =>
        {
            Restore();
            if (state.ScanId is { } scanId) { _scanNavigation.PendingScanId = scanId; _navigation.NavigateTo("Scans"); }
            else _navigation.NavigateTo("AuditLog");
        });
        _notification = notification;
        notification.Closed += (_, _) => { _notification = null; _window.Dispatcher.BeginInvoke(new Action(ShowNextNotification)); };
        try
        {
            notification.Show();
            Serilog.Log.Information("Desktop notification displayed for job {JobId}", job.Id);
        }
        catch (Exception ex)
        {
            _notification = null;
            notification.Close();
            Serilog.Log.Warning(ex, "Desktop notification card could not be displayed for job {JobId}", job.Id);
            _icon.ShowBalloonTip(8000, "IntegrityGuard: " + state.Status, job.Name + ": open IntegrityGuard to review the run.", Forms.ToolTipIcon.Info);
        }
    }
    private readonly DateTimeOffset _started = DateTimeOffset.Now;
    private void WindowClosed(object? sender, EventArgs e) => Dispose();
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _pendingNotifications.Clear();
        _notification?.Close();
        _timer.Stop(); _timer.Tick -= Poll;
        _trayWindow.Dispose();
        _window.Closed -= WindowClosed;
        _icon.Visible = false; _icon.ContextMenuStrip?.Dispose(); _icon.Dispose(); _image.Dispose();
    }
}
