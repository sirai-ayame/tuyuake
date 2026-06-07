namespace DropDownTerminal.App.Services;

public sealed class SingleInstanceGuard : IDisposable
{
    private readonly Mutex _mutex;
    private bool _acquired;

    public SingleInstanceGuard(string name)
    {
        _mutex = new Mutex(false, name);
    }

    public bool TryAcquire()
    {
        _acquired = _mutex.WaitOne(0, false);
        return _acquired;
    }

    public void Dispose()
    {
        if (_acquired)
        {
            _mutex.ReleaseMutex();
            _acquired = false;
        }

        _mutex.Dispose();
    }
}
