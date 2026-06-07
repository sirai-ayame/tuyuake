using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Models;
using DropDownTerminal.TerminalBridge.Services;

namespace DropDownTerminal.TerminalBridge.Tests;

public sealed class TerminalSessionManagerTests
{
    [Fact]
    public async Task CreateSessionAsync_TracksSessionUntilExit()
    {
        var factory = new FakePseudoConsoleFactory();
        var manager = new TerminalSessionManager(factory);
        var options = new TerminalSessionOptions
        {
            SessionId = "session-1",
            ProfileId = "pwsh",
            Title = "pwsh",
            Command = "pwsh.exe",
            WorkingDirectory = Environment.CurrentDirectory
        };

        var session = await manager.CreateSessionAsync(options);

        Assert.Single(manager.Sessions);
        await manager.CloseSessionAsync(session.SessionId);
        Assert.Empty(manager.Sessions);
    }

    private sealed class FakePseudoConsoleFactory : IPseudoConsoleFactory
    {
        public Task<IPseudoConsoleConnection> CreateAsync(TerminalSessionOptions options, CancellationToken cancellationToken = default)
            => Task.FromResult<IPseudoConsoleConnection>(new FakeConnection());
    }

    private sealed class FakeConnection : IPseudoConsoleConnection
    {
        private readonly ManualResetEventSlim _exit = new(false);

        public int ProcessId => 1;

        public Stream Input { get; } = new MemoryStream();

        public Stream Output { get; } = new MemoryStream();

        public void Resize(int columns, int rows)
        {
        }

        public int WaitForExit()
        {
            _exit.Wait();
            return 0;
        }

        public void Kill()
        {
            _exit.Set();
        }

        public void Dispose()
        {
            _exit.Set();
            Input.Dispose();
            Output.Dispose();
            _exit.Dispose();
        }
    }
}
