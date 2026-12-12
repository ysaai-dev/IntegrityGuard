using System.Windows;

namespace IntegrityGuard.Desktop.Services;

/// <summary>
/// Disables the owner window so modeless progress dialogs block the rest of the app (WPF Show() does not).
/// </summary>
public sealed class OwnerModalScope : IDisposable
{
    private readonly Window? _owner;
    private bool _disposed;

    public OwnerModalScope(Window? owner)
    {
        _owner = owner;
        if (_owner is not null)
        {
            _owner.IsEnabled = false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_owner is not null)
        {
            _owner.IsEnabled = true;
        }
    }
}
