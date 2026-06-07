namespace DropDownTerminal.TerminalBridge.Models;

public sealed record TerminalSessionOptions
{
    public required string SessionId { get; init; }
    public required string ProfileId { get; init; }
    public required string Title { get; init; }
    public required string Command { get; init; }
    public IReadOnlyList<string> Arguments { get; init; } = [];
    public required string WorkingDirectory { get; init; }
    public IReadOnlyDictionary<string, string> Environment { get; init; } = new Dictionary<string, string>();
    public int InitialColumns { get; init; } = 120;
    public int InitialRows { get; init; } = 30;
}
