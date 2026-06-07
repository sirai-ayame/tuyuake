using DropDownTerminal.Settings.Defaults;
using DropDownTerminal.Settings.Profiles;

namespace DropDownTerminal.Settings.Tests;

public sealed class ProfileResolverTests
{
    [Fact]
    public void Resolve_ExpandsEnvironmentVariables()
    {
        var settings = AppSettingsFactory.CreateDefault();
        var resolver = new ProfileResolver();

        var resolved = resolver.Resolve(settings, DefaultProfiles.PowerShell7Id);

        Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), resolved.WorkingDirectory);
        Assert.Equal("pwsh.exe", Path.GetFileName(resolved.Command));
    }
}
