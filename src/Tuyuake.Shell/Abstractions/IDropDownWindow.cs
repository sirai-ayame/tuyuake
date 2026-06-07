using DropDownTerminal.Shell.Models;

namespace DropDownTerminal.Shell.Abstractions;

public interface IDropDownWindow
{
    Task ShowAsync(MonitorBounds monitor, double heightRatio, CancellationToken cancellationToken = default);

    Task HideAsync(CancellationToken cancellationToken = default);

    void ActivateInput();
}
