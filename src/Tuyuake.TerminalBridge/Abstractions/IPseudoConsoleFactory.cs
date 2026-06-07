using DropDownTerminal.TerminalBridge.Models;

namespace DropDownTerminal.TerminalBridge.Abstractions;

public interface IPseudoConsoleFactory
{
    Task<IPseudoConsoleConnection> CreateAsync(TerminalSessionOptions options, CancellationToken cancellationToken = default);
}
