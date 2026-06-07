namespace DropDownTerminal.Settings.Models;

public sealed record HotkeyGesture
{
    public bool Ctrl { get; init; } = true;
    public bool Alt { get; init; } = true;
    public bool Shift { get; init; }
    public bool Win { get; init; }
    public string Key { get; init; } = "Backquote";

    public override string ToString()
    {
        var parts = new List<string>();

        if (Ctrl)
        {
            parts.Add("Ctrl");
        }

        if (Alt)
        {
            parts.Add("Alt");
        }

        if (Shift)
        {
            parts.Add("Shift");
        }

        if (Win)
        {
            parts.Add("Win");
        }

        parts.Add(Key);
        return string.Join('+', parts);
    }
}
