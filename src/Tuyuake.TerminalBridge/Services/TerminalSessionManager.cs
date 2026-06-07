using System.Collections.Concurrent;
using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DropDownTerminal.TerminalBridge.Services;

public sealed class TerminalSessionManager : ITerminalSessionManager
{
    private readonly ConcurrentDictionary<string, ITerminalSession> _sessions = new(StringComparer.OrdinalIgnoreCase);
    private readonly IPseudoConsoleFactory _pseudoConsoleFactory;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<TerminalSessionManager> _logger;

    public TerminalSessionManager(
        IPseudoConsoleFactory pseudoConsoleFactory,
        ILoggerFactory? loggerFactory = null)
    {
        _pseudoConsoleFactory = pseudoConsoleFactory;
        _loggerFactory = loggerFactory ?? NullLoggerFactory.Instance;
        _logger = _loggerFactory.CreateLogger<TerminalSessionManager>();
    }

    public IReadOnlyCollection<ITerminalSession> Sessions => _sessions.Values.ToArray();

    public async Task<ITerminalSession> CreateSessionAsync(TerminalSessionOptions options, CancellationToken cancellationToken = default)
    {
        var session = new ConPtyTerminalSession(options, _pseudoConsoleFactory, _loggerFactory.CreateLogger<ConPtyTerminalSession>());
        if (!_sessions.TryAdd(options.SessionId, session))
        {
            throw new InvalidOperationException($"Session '{options.SessionId}' already exists.");
        }

        session.Exited += OnSessionExited;

        try
        {
            await session.StartAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Tracking terminal session {SessionId}.", options.SessionId);
            return session;
        }
        catch
        {
            _sessions.TryRemove(options.SessionId, out _);
            await session.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public bool TryGetSession(string sessionId, out ITerminalSession? session) => _sessions.TryGetValue(sessionId, out session);

    public async Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (!_sessions.TryRemove(sessionId, out var session))
        {
            return;
        }

        session.Exited -= OnSessionExited;
        _logger.LogInformation("Closing terminal session {SessionId}.", sessionId);
        await session.StopAsync(cancellationToken).ConfigureAwait(false);
        await session.DisposeAsync().ConfigureAwait(false);
    }

    private void OnSessionExited(object? sender, TerminalSessionExitedEventArgs e)
    {
        if (sender is not ITerminalSession session)
        {
            return;
        }

        session.Exited -= OnSessionExited;
        if (!_sessions.TryRemove(session.SessionId, out var trackedSession) || !ReferenceEquals(trackedSession, session))
        {
            return;
        }

        _logger.LogInformation("Removing terminal session {SessionId} after process exit {ExitCode}.", session.SessionId, e.ExitCode);
        _ = DisposeAfterExitAsync(session);
    }

    private async Task DisposeAfterExitAsync(ITerminalSession session)
    {
        try
        {
            await session.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to dispose terminal session {SessionId} after exit.", session.SessionId);
        }
    }
}
