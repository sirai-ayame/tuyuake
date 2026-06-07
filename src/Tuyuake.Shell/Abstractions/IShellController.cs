using DropDownTerminal.Shell.Models;

namespace DropDownTerminal.Shell.Abstractions;

public interface IShellController
{
    ShellVisibilityState State { get; }

    HotkeyRegistrationResult? LastHotkeyRegistrationResult { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task ToggleAsync(CancellationToken cancellationToken = default);
}
