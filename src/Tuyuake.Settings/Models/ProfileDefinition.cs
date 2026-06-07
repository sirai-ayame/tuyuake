namespace DropDownTerminal.Settings.Models;

public sealed record ProfileDefinition
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string Command { get; init; }
    public List<string> Arguments { get; init; } = [];
    public required string WorkingDirectory { get; init; }
    public Dictionary<string, string> Environment { get; init; } = [];
    public string? Icon { get; init; }
    public required string DefaultTabTitle { get; init; }
}
