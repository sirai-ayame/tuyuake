using DropDownTerminal.Settings.Models;

namespace DropDownTerminal.Settings.Defaults;

public static class AppSettingsFactory
{
    public static AppSettings CreateDefault()
    {
        var profiles = DefaultProfiles.Create(Environment.UserName).ToList();

        return new AppSettings
        {
            DefaultProfileId = DefaultProfiles.SelectDefaultProfileId(profiles),
            Profiles = profiles
        };
    }
}
