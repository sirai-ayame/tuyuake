namespace DropDownTerminal.Settings.Profiles;

public sealed record ResolvedProfile(
    string Id,
    string DisplayName,
    string Command,
    IReadOnlyList<string> Arguments,
    string WorkingDirectory,
    IReadOnlyDictionary<string, string> Environment,
    string DefaultTabTitle);
