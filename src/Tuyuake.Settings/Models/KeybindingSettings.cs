namespace DropDownTerminal.Settings.Models;

public sealed record KeybindingSettings
{
    public string NewTab { get; init; } = "Ctrl+Shift+T";
    public string CloseTab { get; init; } = "Ctrl+Shift+W";
    public string NextTab { get; init; } = "Ctrl+PageDown";
    public string PreviousTab { get; init; } = "Ctrl+PageUp";
}
