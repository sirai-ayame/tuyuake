using System.Runtime.InteropServices;
using System.Windows.Forms;
using DropDownTerminal.Settings.Models;
using DropDownTerminal.Shell.Abstractions;
using DropDownTerminal.Shell.Models;

namespace DropDownTerminal.Shell.Windows;

public sealed class WindowsGlobalHotkeyService : IHotkeyService
{
    private const int HotkeyId = 0x594F414B;
    private readonly MessageWindow _messageWindow = new();
    private bool _registered;

    public WindowsGlobalHotkeyService()
    {
        _messageWindow.HotkeyPressed += (_, _) => HotkeyPressed?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? HotkeyPressed;

    public HotkeyRegistrationResult Register(HotkeyGesture gesture)
    {
        Unregister();

        var virtualKey = MapKey(gesture.Key);
        if (virtualKey == 0)
        {
            return new HotkeyRegistrationResult(false, $"Unsupported hotkey key '{gesture.Key}'.");
        }

        var modifiers = ToModifiers(gesture);
        _registered = RegisterHotKey(_messageWindow.Handle, HotkeyId, modifiers, (uint)virtualKey);
        return _registered
            ? new HotkeyRegistrationResult(true)
            : new HotkeyRegistrationResult(false, "The hotkey could not be registered because it is already in use.");
    }

    public void Unregister()
    {
        if (!_registered)
        {
            return;
        }

        UnregisterHotKey(_messageWindow.Handle, HotkeyId);
        _registered = false;
    }

    public void Dispose()
    {
        Unregister();
        _messageWindow.Dispose();
    }

    private static uint ToModifiers(HotkeyGesture gesture)
    {
        var modifiers = 0u;

        if (gesture.Alt)
        {
            modifiers |= 0x0001;
        }

        if (gesture.Ctrl)
        {
            modifiers |= 0x0002;
        }

        if (gesture.Shift)
        {
            modifiers |= 0x0004;
        }

        if (gesture.Win)
        {
            modifiers |= 0x0008;
        }

        return modifiers;
    }

    private static int MapKey(string key) => key switch
    {
        "Backquote" => (int)Keys.Oem3,
        "Space" => (int)Keys.Space,
        _ when Enum.TryParse<Keys>(key, true, out var parsed) => (int)parsed,
        _ => 0
    };

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private sealed class MessageWindow : NativeWindow, IDisposable
    {
        private const int WmHotkey = 0x0312;

        public MessageWindow()
        {
            CreateHandle(new CreateParams());
        }

        public event EventHandler? HotkeyPressed;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey)
            {
                HotkeyPressed?.Invoke(this, EventArgs.Empty);
            }

            base.WndProc(ref m);
        }

        public void Dispose() => DestroyHandle();
    }
}
