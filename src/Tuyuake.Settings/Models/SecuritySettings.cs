namespace DropDownTerminal.Settings.Models;

public sealed record SecuritySettings
{
    public bool AllowOsc52Clipboard { get; init; }
    public bool ConfirmExternalLinks { get; init; } = true;
    public bool DisableDangerousSequencesByDefault { get; init; } = true;
}
