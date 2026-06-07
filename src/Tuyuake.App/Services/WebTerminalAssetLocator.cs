namespace DropDownTerminal.App.Services;

public static class WebTerminalAssetLocator
{
    public static string Resolve()
    {
        var bundledPath = Path.Combine(AppContext.BaseDirectory, "web");
        if (Directory.Exists(bundledPath))
        {
            return bundledPath;
        }

        return Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "src",
            "Tuyuake.WebTerminal",
            "dist"));
    }
}
