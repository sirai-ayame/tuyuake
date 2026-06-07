namespace DropDownTerminal.Shell.Abstractions;

public interface ITrayIconHost : IDisposable
{
    void Initialize(Action onOpenRequested, Action onExitRequested);
}
