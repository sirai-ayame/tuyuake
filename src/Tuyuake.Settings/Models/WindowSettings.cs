namespace DropDownTerminal.Settings.Models;

public sealed record WindowSettings
{
    public double HeightRatio { get; init; } = 0.45;
    public bool AlwaysOnTop { get; init; } = true;
    public bool HideOnFocusLoss { get; init; }
}
