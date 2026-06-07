namespace DropDownTerminal.TerminalBridge.Models;

public sealed class TerminalOutputEventArgs : EventArgs
{
    public TerminalOutputEventArgs(string data) => Data = data;

    public string Data { get; }
}
