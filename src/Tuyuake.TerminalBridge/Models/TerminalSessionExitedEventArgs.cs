namespace DropDownTerminal.TerminalBridge.Models;

public sealed class TerminalSessionExitedEventArgs : EventArgs
{
    public TerminalSessionExitedEventArgs(int exitCode) => ExitCode = exitCode;

    public int ExitCode { get; }
}
