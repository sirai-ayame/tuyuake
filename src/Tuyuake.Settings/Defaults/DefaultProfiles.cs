using DropDownTerminal.Settings.Models;

namespace DropDownTerminal.Settings.Defaults;

public static class DefaultProfiles
{
    public const string PowerShell5Id = "powershell";
    public const string PowerShell7Id = "pwsh";
    public const string CmdId = "cmd";
    public const string WslUbuntuId = "wsl-ubuntu";
    public const string WslDebianId = "wsl-debian";
    public const string Msys2Ucrt64Id = "msys2-ucrt64";

    public static IReadOnlyList<ProfileDefinition> Create(string userName)
    {
        var powerShell5Path = ExecutableLocator.ResolveOrFallback(
            "powershell.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"));
        var powerShell7Path = ExecutableLocator.ResolveOrFallback("pwsh.exe", "pwsh.exe");
        var commandPromptPath = ExecutableLocator.ResolveOrFallback(
            "cmd.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"));
        var wslPath = ExecutableLocator.ResolveOrFallback(
            "wsl.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe"));
        var msys2BashPath = ExecutableLocator.ResolveOrFallback(@"C:\msys64\usr\bin\bash.exe", @"C:\msys64\usr\bin\bash.exe");

        return
        [
            new ProfileDefinition
            {
                Id = PowerShell5Id,
                DisplayName = "Windows PowerShell",
                Command = powerShell5Path,
                WorkingDirectory = "%USERPROFILE%",
                Icon = "powershell",
                DefaultTabTitle = "powershell"
            },
            new ProfileDefinition
            {
                Id = PowerShell7Id,
                DisplayName = "PowerShell 7",
                Command = powerShell7Path,
                WorkingDirectory = "%USERPROFILE%",
                Icon = "powershell",
                DefaultTabTitle = "pwsh"
            },
            new ProfileDefinition
            {
                Id = CmdId,
                DisplayName = "Command Prompt",
                Command = commandPromptPath,
                WorkingDirectory = "%USERPROFILE%",
                Icon = "terminal",
                DefaultTabTitle = "cmd"
            },
            new ProfileDefinition
            {
                Id = WslUbuntuId,
                DisplayName = "WSL Ubuntu",
                Command = wslPath,
                Arguments = ["-d", "Ubuntu"],
                WorkingDirectory = "%USERPROFILE%",
                Icon = "ubuntu",
                DefaultTabTitle = "ubuntu"
            },
            new ProfileDefinition
            {
                Id = WslDebianId,
                DisplayName = "WSL Debian",
                Command = wslPath,
                Arguments = ["-d", "Debian"],
                WorkingDirectory = "%USERPROFILE%",
                Icon = "debian",
                DefaultTabTitle = "debian"
            },
            new ProfileDefinition
            {
                Id = Msys2Ucrt64Id,
                DisplayName = "MSYS2 UCRT64 Bash",
                Command = msys2BashPath,
                Arguments = ["--login", "-i"],
                WorkingDirectory = $@"C:\msys64\home\{userName}",
                Environment = new Dictionary<string, string>
                {
                    ["CHERE_INVOKING"] = "1",
                    ["MSYSTEM"] = "UCRT64",
                    ["TERM"] = "xterm-256color"
                },
                Icon = "msys2",
                DefaultTabTitle = "ucrt64"
            }
        ];
    }

    public static string SelectDefaultProfileId(IReadOnlyList<ProfileDefinition> profiles)
    {
        foreach (var profileId in new[] { PowerShell7Id, PowerShell5Id, CmdId, WslUbuntuId, Msys2Ucrt64Id })
        {
            var profile = profiles.SingleOrDefault(candidate => string.Equals(candidate.Id, profileId, StringComparison.OrdinalIgnoreCase));
            if (profile is not null && ExecutableLocator.Exists(profile.Command))
            {
                return profile.Id;
            }
        }

        return profiles.FirstOrDefault()?.Id ?? PowerShell7Id;
    }
}
