using DropDownTerminal.Settings.Models;

namespace DropDownTerminal.Settings.Profiles;

public sealed class ProfileResolver : IProfileResolver
{
    public ResolvedProfile Resolve(AppSettings settings, string profileId, string? workingDirectoryOverride = null)
    {
        var profile = settings.Profiles.SingleOrDefault(candidate => string.Equals(candidate.Id, profileId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Profile '{profileId}' was not found.");

        var resolvedWorkingDirectory = Expand(workingDirectoryOverride ?? profile.WorkingDirectory);
        var environment = profile.Environment.ToDictionary(
            entry => entry.Key,
            entry => Expand(entry.Value),
            StringComparer.OrdinalIgnoreCase);

        return new ResolvedProfile(
            profile.Id,
            profile.DisplayName,
            Expand(profile.Command),
            profile.Arguments.Select(Expand).ToArray(),
            resolvedWorkingDirectory,
            environment,
            profile.DefaultTabTitle);
    }

    private static string Expand(string value) => Environment.ExpandEnvironmentVariables(value);
}
