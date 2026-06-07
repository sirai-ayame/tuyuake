using DropDownTerminal.Settings.Defaults;

namespace DropDownTerminal.Settings.Models;

public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public string DefaultProfileId { get; init; } = DefaultProfiles.PowerShell7Id;
    public HotkeyGesture GlobalHotkey { get; init; } = new();
    public WindowSettings Window { get; init; } = new();
    public AppearanceSettings Appearance { get; init; } = new();
    public SecuritySettings Security { get; init; } = new();
    public KeybindingSettings Keybindings { get; init; } = new();
    public List<ProfileDefinition> Profiles { get; init; } = [];
}
