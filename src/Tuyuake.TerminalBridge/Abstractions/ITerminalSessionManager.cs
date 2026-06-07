using DropDownTerminal.TerminalBridge.Models;

namespace DropDownTerminal.TerminalBridge.Abstractions;

public interface ITerminalSessionManager
{
    IReadOnlyCollection<ITerminalSession> Sessions { get; }

    Task<ITerminalSession> CreateSessionAsync(TerminalSessionOptions options, CancellationToken cancellationToken = default);

    bool TryGetSession(string sessionId, out ITerminalSession? session);

    Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default);
}
