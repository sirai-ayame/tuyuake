namespace DropDownTerminal.Settings.Persistence;

public sealed class SettingsPathProvider
{
    public SettingsPathProvider(string? rootDirectory = null, string? legacyRootDirectory = null)
    {
        if (rootDirectory is null)
        {
            var localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            RootDirectory = Path.Combine(localApplicationData, AppIdentity.SettingsDirectoryName);
            LegacyRootDirectory = legacyRootDirectory ?? Path.Combine(localApplicationData, AppIdentity.LegacySettingsDirectoryName);
        }
        else
        {
            RootDirectory = rootDirectory;
            LegacyRootDirectory = legacyRootDirectory;
        }
    }

    public string RootDirectory { get; }
    public string? LegacyRootDirectory { get; }

    public string SettingsFilePath => Path.Combine(RootDirectory, "settings.json");
    public string? LegacySettingsFilePath => LegacyRootDirectory is null
        ? null
        : Path.Combine(LegacyRootDirectory, "settings.json");
}
