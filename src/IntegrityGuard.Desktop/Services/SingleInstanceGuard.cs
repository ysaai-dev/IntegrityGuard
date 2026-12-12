namespace IntegrityGuard.Desktop.Services;

/// <summary>
/// Ensures only one desktop instance runs at a time (avoids SQLite migration lock waits before UI shows).
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Global\IntegrityGuard.Desktop.SingleInstance";

    private readonly Mutex _mutex;
    private readonly bool _ownsMutex;

    public SingleInstanceGuard()
    {
        _mutex = new Mutex(true, MutexName, out _ownsMutex);
    }

    public bool IsFirstInstance => _ownsMutex;

    public void Dispose()
    {
        if (_ownsMutex)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (System.ApplicationException)
            {
                // Mutex already released.
            }
        }

        _mutex.Dispose();
    }
}
