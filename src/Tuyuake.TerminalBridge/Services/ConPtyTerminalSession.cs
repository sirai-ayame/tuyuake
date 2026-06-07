using System.Text;
using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DropDownTerminal.TerminalBridge.Services;

public sealed class ConPtyTerminalSession : ITerminalSession
{
    private readonly TerminalSessionOptions _options;
    private readonly IPseudoConsoleFactory _factory;
    private readonly ILogger<ConPtyTerminalSession> _logger;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private IPseudoConsoleConnection? _connection;
    private Task? _outputLoop;
    private Task? _exitLoop;
    private int _disposed;

    public ConPtyTerminalSession(
        TerminalSessionOptions options,
        IPseudoConsoleFactory factory,
        ILogger<ConPtyTerminalSession>? logger = null)
    {
        _options = options;
        _factory = factory;
        _logger = logger ?? NullLogger<ConPtyTerminalSession>.Instance;
    }

    public string SessionId => _options.SessionId;

    public string ProfileId => _options.ProfileId;

    public string Title => _options.Title;

    public event EventHandler<TerminalOutputEventArgs>? OutputReceived;

    public event EventHandler<TerminalSessionExitedEventArgs>? Exited;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _connection = await _factory.CreateAsync(_options, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Terminal session {SessionId} started for profile {ProfileId} using {Command}.",
            SessionId,
            ProfileId,
            _options.Command);

        _outputLoop = Task.Run(async () =>
        {
            var buffer = new byte[4096];

            try
            {
                while (!_shutdown.IsCancellationRequested)
                {
                    var bytesRead = await _connection.Output.ReadAsync(buffer.AsMemory(0, buffer.Length), _shutdown.Token).ConfigureAwait(false);
                    if (bytesRead == 0)
                    {
                        break;
                    }

                    var text = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    _logger.LogTrace("Terminal output chunk for {SessionId}: {Length} bytes", SessionId, bytesRead);
                    OutputReceived?.Invoke(this, new TerminalOutputEventArgs(text));
                }
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
            }
            catch (ObjectDisposedException) when (_shutdown.IsCancellationRequested)
            {
            }
            catch (IOException) when (_shutdown.IsCancellationRequested)
            {
            }
        }, CancellationToken.None);

        _exitLoop = Task.Run(() =>
        {
            var exitCode = _connection.WaitForExit();
            _logger.LogInformation("Terminal session {SessionId} exited with code {ExitCode}.", SessionId, exitCode);
            Exited?.Invoke(this, new TerminalSessionExitedEventArgs(exitCode));
        }, CancellationToken.None);
    }

    public async Task WriteInputAsync(string data, CancellationToken cancellationToken = default)
    {
        if (_connection is null)
        {
            throw new InvalidOperationException("Session has not been started.");
        }

        var bytes = Encoding.UTF8.GetBytes(data);
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _connection.Input.Write(bytes, 0, bytes.Length);
            _connection.Input.Flush();
        }
        finally
        {
            _writeGate.Release();
        }
    }

    public Task ResizeAsync(int columns, int rows, CancellationToken cancellationToken = default)
    {
        _connection?.Resize(columns, rows);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        _shutdown.Cancel();
        _connection?.Kill();
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _shutdown.Cancel();
        _connection?.Dispose();

        if (_outputLoop is not null)
        {
            await _outputLoop.ConfigureAwait(false);
        }

        _connection?.Output.Dispose();

        if (_exitLoop is not null)
        {
            await _exitLoop.ConfigureAwait(false);
        }

        _shutdown.Dispose();
        _writeGate.Dispose();
    }
}
