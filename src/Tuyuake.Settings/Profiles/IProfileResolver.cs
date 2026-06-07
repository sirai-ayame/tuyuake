using DropDownTerminal.Settings.Models;

namespace DropDownTerminal.Settings.Profiles;

public interface IProfileResolver
{
    ResolvedProfile Resolve(AppSettings settings, string profileId, string? workingDirectoryOverride = null);
}
