using DropDownTerminal.Settings.Defaults;

namespace DropDownTerminal.Settings.Tests;

public sealed class AppSettingsFactoryTests
{
    [Fact]
    public void CreateDefault_ContainsExpectedProfilesAndDefaults()
    {
        var settings = AppSettingsFactory.CreateDefault();

        Assert.Equal("Ctrl+Alt+Backquote", settings.GlobalHotkey.ToString());
        Assert.Contains(settings.Profiles, profile => profile.Id == settings.DefaultProfileId);
        Assert.Contains(settings.Profiles, profile => profile.Id == DefaultProfiles.PowerShell5Id);
        Assert.Contains(settings.Profiles, profile => profile.Id == DefaultProfiles.PowerShell7Id);
        Assert.Contains(settings.Profiles, profile => profile.Id == DefaultProfiles.CmdId);
        Assert.Contains(settings.Profiles, profile => profile.Id == DefaultProfiles.WslUbuntuId);
        Assert.Contains(settings.Profiles, profile => profile.Id == DefaultProfiles.WslDebianId);
        Assert.Contains(settings.Profiles, profile => profile.Id == DefaultProfiles.Msys2Ucrt64Id);
    }
}
