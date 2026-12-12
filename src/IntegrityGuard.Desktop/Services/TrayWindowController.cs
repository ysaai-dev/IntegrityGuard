using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
namespace IntegrityGuard.Desktop.Services;

public sealed class TrayWindowController : IDisposable
{
    private readonly Window _window;
    private readonly Func<bool> _enabled;
    private readonly Action _onHidden;
    private HwndSource? _source;
    private WindowState _restoreState;
    private bool _hidden;
    private bool _disposed;
    private int _generation;
    public TrayWindowController(Window window, Func<bool> enabled, Action onHidden)
    {
        _window = window; _enabled = enabled; _onHidden = onHidden;
        _restoreState = window.WindowState == WindowState.Maximized ? WindowState.Maximized : WindowState.Normal;
        window.SourceInitialized += SourceInitialized;
        window.StateChanged += StateChanged;
        AttachHook();
    }
    private void SourceInitialized(object? sender, EventArgs e) => AttachHook();
    private void AttachHook()
    {
        if (_source is not null) return;
        var handle = new WindowInteropHelper(_window).Handle;
        if (handle == IntPtr.Zero) return;
        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(WindowMessage);
    }
    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Handle the minimize command before Windows creates a minimized taskbar window.
        if (message == 0x0112 && (wParam.ToInt64() & 0xFFF0) == 0xF020 && _enabled())
        {
            handled = true;
            ScheduleHide(false);
        }
        return IntPtr.Zero;
    }
    private void StateChanged(object? sender, EventArgs e)
    {
        if (_window.WindowState == WindowState.Minimized)
        {
            if (_enabled()) ScheduleHide(true);
        }
        else if (!_hidden) _restoreState = _window.WindowState;
    }
    private void ScheduleHide(bool requireMinimized)
    {
        var generation = ++_generation;
        // Defer until the native state-change message has completed; hiding inside WM_SIZE can be undone by Windows.
        _window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            if (_disposed || generation != _generation || !_enabled() || (requireMinimized && _window.WindowState != WindowState.Minimized)) return;
            _hidden = true;
            _window.Hide();
            _window.ShowInTaskbar = false;
            _onHidden();
        }));
    }
    public void Restore()
    {
        ++_generation;
        _window.WindowState = _restoreState;
        _hidden = false;
        _window.ShowInTaskbar = true;
        _window.Show();
        _window.Activate();
    }
    public void Dispose()
    {
        _disposed = true; ++_generation;
        _window.SourceInitialized -= SourceInitialized;
        _window.StateChanged -= StateChanged;
        _source?.RemoveHook(WindowMessage);
    }
}
