using DropDownTerminal.Settings.Models;
using DropDownTerminal.Shell.Models;

namespace DropDownTerminal.Shell.Abstractions;

public interface IHotkeyService : IDisposable
{
    event EventHandler? HotkeyPressed;

    HotkeyRegistrationResult Register(HotkeyGesture gesture);

    void Unregister();
}
