using System.Drawing;
using System.Windows.Forms;
using DropDownTerminal.Shell.Abstractions;
using DropDownTerminal.Shell.Models;

namespace DropDownTerminal.Shell.Windows;

public sealed class SystemMonitorSelector : IMonitorSelector
{
    public MonitorBounds GetTargetMonitor()
    {
        var cursorPosition = Cursor.Position;
        var screen = Screen.FromPoint(new Point(cursorPosition.X, cursorPosition.Y));
        var bounds = screen.Bounds;
        return new MonitorBounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }
}
