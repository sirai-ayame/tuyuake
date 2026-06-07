using DropDownTerminal.Shell.Models;

namespace DropDownTerminal.Shell.Abstractions;

public interface IMonitorSelector
{
    MonitorBounds GetTargetMonitor();
}
