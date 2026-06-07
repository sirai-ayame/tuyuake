using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace DropDownTerminal.App.Services;

public static class WebView2Bootstrapper
{
    private const string LoaderFileName = "WebView2Loader.dll";
    private static IntPtr _loaderHandle;
    private static bool _dllDirectoryConfigured;

    public static void EnsureLoaderAvailable(ILogger logger)
    {
        var baseDirectory = AppContext.BaseDirectory;
        var rootLoaderPath = Path.Combine(baseDirectory, LoaderFileName);

        EnsureDllSearchDirectory(baseDirectory, logger);

        if (!File.Exists(rootLoaderPath))
        {
            var architectureFolder = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "win-x64",
                Architecture.X86 => "win-x86",
                Architecture.Arm64 => "win-arm64",
                _ => null
            };

            if (architectureFolder is not null)
            {
                var packagedLoaderPath = Path.Combine(baseDirectory, "runtimes", architectureFolder, "native", LoaderFileName);
                if (File.Exists(packagedLoaderPath))
                {
                    File.Copy(packagedLoaderPath, rootLoaderPath, overwrite: true);
                    logger.LogInformation("Copied {LoaderFileName} from {PackagedLoaderPath}.", LoaderFileName, packagedLoaderPath);
                }
            }
        }

        if (_loaderHandle == IntPtr.Zero && File.Exists(rootLoaderPath))
        {
            if (!NativeLibrary.TryLoad(rootLoaderPath, out _loaderHandle))
            {
                throw new DllNotFoundException($"Failed to load {LoaderFileName} from {rootLoaderPath}.");
            }

            logger.LogInformation("Loaded {LoaderFileName} from {LoaderPath}.", LoaderFileName, rootLoaderPath);
        }
    }

    private static void EnsureDllSearchDirectory(string baseDirectory, ILogger logger)
    {
        if (_dllDirectoryConfigured)
        {
            return;
        }

        if (!SetDllDirectory(baseDirectory))
        {
            throw new InvalidOperationException($"Failed to register DLL search directory: {baseDirectory}.");
        }

        _dllDirectoryConfigured = true;
        logger.LogInformation("Configured DLL search directory {BaseDirectory}.", baseDirectory);
    }

    [DllImport("kernel32", EntryPoint = "SetDllDirectoryW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDllDirectory(string pathName);
}
