namespace DropDownTerminal.Settings.Defaults;

internal static class ExecutableLocator
{
    public static string ResolveOrFallback(string executableName, string fallback)
        => TryFind(executableName) ?? fallback;

    public static bool Exists(string executableNameOrPath)
        => TryFind(executableNameOrPath) is not null;

    public static string? TryFind(string executableNameOrPath)
    {
        if (string.IsNullOrWhiteSpace(executableNameOrPath))
        {
            return null;
        }

        if (Path.IsPathRooted(executableNameOrPath))
        {
            return File.Exists(executableNameOrPath) ? executableNameOrPath : null;
        }

        var pathExtensions = GetPathExtensions(executableNameOrPath);
        var pathDirectories = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var directory in pathDirectories)
        {
            foreach (var extension in pathExtensions)
            {
                var candidate = Path.Combine(directory, executableNameOrPath + extension);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<string> GetPathExtensions(string executableNameOrPath)
    {
        if (Path.HasExtension(executableNameOrPath))
        {
            return [string.Empty];
        }

        var pathExt = Environment.GetEnvironmentVariable("PATHEXT");
        if (string.IsNullOrWhiteSpace(pathExt))
        {
            return [".exe", ".cmd", ".bat", string.Empty];
        }

        return pathExt
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Append(string.Empty)
            .ToArray();
    }
}
