using System.Text.RegularExpressions;
using DropDownTerminal.Settings.Models;

namespace DropDownTerminal.App.Services;

public static partial class TerminalOutputSanitizer
{
    [GeneratedRegex(@"\u001B\]52;.*?(?:\u0007|\u001B\\)", RegexOptions.Singleline)]
    private static partial Regex Osc52Regex();

    [GeneratedRegex(@"\u001B\]8;.*?(?:\u0007|\u001B\\)", RegexOptions.Singleline)]
    private static partial Regex Osc8Regex();

    public static string Sanitize(string data, SecuritySettings settings)
    {
        if (string.IsNullOrEmpty(data))
        {
            return data;
        }

        var sanitized = data;

        if (settings.DisableDangerousSequencesByDefault || !settings.AllowOsc52Clipboard)
        {
            sanitized = Osc52Regex().Replace(sanitized, string.Empty);
        }

        if (settings.DisableDangerousSequencesByDefault)
        {
            sanitized = Osc8Regex().Replace(sanitized, string.Empty);
        }

        return sanitized;
    }
}
