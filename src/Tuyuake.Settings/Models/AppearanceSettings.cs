namespace DropDownTerminal.Settings.Models;

public sealed record AppearanceSettings
{
    public string Theme { get; init; } = "system";
    public string FontFamily { get; init; } = "Cascadia Mono";
    public double FontSize { get; init; } = 14;
    public double Opacity { get; init; } = 0.96;
    public bool UseWebGlRenderer { get; init; } = true;
}
