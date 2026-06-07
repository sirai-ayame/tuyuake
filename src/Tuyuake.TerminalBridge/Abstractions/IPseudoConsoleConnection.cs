namespace DropDownTerminal.TerminalBridge.Abstractions;

public interface IPseudoConsoleConnection : IDisposable
{
    int ProcessId { get; }

    Stream Input { get; }

    Stream Output { get; }

    void Resize(int columns, int rows);

    int WaitForExit();

    void Kill();
}
