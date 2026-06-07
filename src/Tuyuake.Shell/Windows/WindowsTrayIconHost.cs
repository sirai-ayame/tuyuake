using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DropDownTerminal.Settings;
using DropDownTerminal.Shell.Abstractions;

namespace DropDownTerminal.Shell.Windows;

public sealed class WindowsTrayIconHost : ITrayIconHost
{
    private readonly TrayWindow _window = new();
    private Icon? _icon;
    private Action? _onExitRequested;
    private Action? _onOpenRequested;
    private bool _initialized;

    public void Initialize(Action onOpenRequested, Action onExitRequested)
    {
        if (_initialized)
        {
            return;
        }

        _onOpenRequested = onOpenRequested;
        _onExitRequested = onExitRequested;
        _window.CallbackMessageReceived += OnCallbackMessageReceived;

        var sourceIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? string.Empty) ?? SystemIcons.Application;
        _icon = (Icon)sourceIcon.Clone();

        var data = CreateNotifyIconData();
        if (!Shell_NotifyIcon(NotifyCommand.Add, ref data))
        {
            throw new InvalidOperationException("Failed to register the tray icon.");
        }

        data.uVersion = (uint)NotifyIconVersion.V4;
        Shell_NotifyIcon(NotifyCommand.SetVersion, ref data);
        _initialized = true;
    }

    public void Dispose()
    {
        if (_initialized)
        {
            var data = CreateNotifyIconData();
            Shell_NotifyIcon(NotifyCommand.Delete, ref data);
        }

        _window.CallbackMessageReceived -= OnCallbackMessageReceived;
        _window.Dispose();
        _icon?.Dispose();
        _icon = null;
        _initialized = false;
    }

    private void OnCallbackMessageReceived(int message)
    {
        switch ((TrayMouseMessage)message)
        {
            case TrayMouseMessage.LeftButtonUp:
            case TrayMouseMessage.LeftButtonDoubleClick:
                _onOpenRequested?.Invoke();
                break;
            case TrayMouseMessage.RightButtonUp:
            case TrayMouseMessage.ContextMenu:
                ShowContextMenu();
                break;
        }
    }

    private void ShowContextMenu()
    {
        var menu = CreatePopupMenu();
        try
        {
            AppendMenu(menu, MenuFlags.String, 1, "Open / Toggle");
            AppendMenu(menu, MenuFlags.String, 2, "Exit");

            GetCursorPos(out var point);
            SetForegroundWindow(_window.Handle);
            var selected = TrackPopupMenuEx(
                menu,
                TrackPopupMenuFlags.ReturnCommand | TrackPopupMenuFlags.NonNotify | TrackPopupMenuFlags.LeftAlign | TrackPopupMenuFlags.BottomAlign,
                point.X,
                point.Y,
                _window.Handle,
                IntPtr.Zero);

            switch (selected)
            {
                case 1:
                    _onOpenRequested?.Invoke();
                    break;
                case 2:
                    _onExitRequested?.Invoke();
                    break;
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private NotifyIconData CreateNotifyIconData()
    {
        return new NotifyIconData
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _window.Handle,
            uID = 1,
            uFlags = NotifyIconFlags.Message | NotifyIconFlags.Icon | NotifyIconFlags.Tip,
            uCallbackMessage = TrayWindow.CallbackMessageId,
            hIcon = _icon?.Handle ?? SystemIcons.Application.Handle,
            szTip = AppIdentity.ApplicationName,
        };
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(NotifyCommand dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, MenuFlags uFlags, uint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint TrackPopupMenuEx(
        IntPtr hMenu,
        TrackPopupMenuFlags uFlags,
        int x,
        int y,
        IntPtr hwnd,
        IntPtr lptpm);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public NotifyIconFlags uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [Flags]
    private enum NotifyIconFlags : uint
    {
        Message = 0x00000001,
        Icon = 0x00000002,
        Tip = 0x00000004,
    }

    private enum NotifyCommand : uint
    {
        Add = 0x00000000,
        Delete = 0x00000002,
        SetVersion = 0x00000004,
    }

    private enum NotifyIconVersion : uint
    {
        V4 = 4,
    }

    private enum TrayMouseMessage
    {
        ContextMenu = 0x007B,
        LeftButtonUp = 0x0202,
        RightButtonUp = 0x0205,
        LeftButtonDoubleClick = 0x0203,
    }

    [Flags]
    private enum MenuFlags : uint
    {
        String = 0x00000000,
    }

    [Flags]
    private enum TrackPopupMenuFlags : uint
    {
        LeftAlign = 0x0000,
        BottomAlign = 0x0020,
        ReturnCommand = 0x0100,
        NonNotify = 0x0080,
    }

    private sealed class TrayWindow : NativeWindow, IDisposable
    {
        public const uint CallbackMessageId = 0x8001;

        public TrayWindow()
        {
            CreateHandle(new CreateParams());
        }

        public event Action<int>? CallbackMessageReceived;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == CallbackMessageId)
            {
                CallbackMessageReceived?.Invoke(m.LParam.ToInt32());
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            DestroyHandle();
        }
    }
}
