using DropDownTerminal.TerminalBridge.Models;

namespace DropDownTerminal.TerminalBridge.Abstractions;

public interface ITerminalSession : IAsyncDisposable
{
    string SessionId { get; }

    string ProfileId { get; }

    string Title { get; }

    event EventHandler<TerminalOutputEventArgs>? OutputReceived;

    event EventHandler<TerminalSessionExitedEventArgs>? Exited;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task WriteInputAsync(string data, CancellationToken cancellationToken = default);

    Task ResizeAsync(int columns, int rows, CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}
