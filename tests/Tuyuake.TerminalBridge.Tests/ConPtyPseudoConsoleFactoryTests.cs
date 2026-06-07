using System.Diagnostics;
using System.Text;
using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Models;
using DropDownTerminal.TerminalBridge.Native;

namespace DropDownTerminal.TerminalBridge.Tests;

public sealed class ConPtyPseudoConsoleFactoryTests
{
    private static readonly TimeSpan SessionTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task CreateAsync_CanLaunchCmdAndCaptureOutput()
    {
        var cmdPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
        var transcript = await RunCommandSessionAsync(
            cmdPath,
            ["/d", "/c", "echo __TUYUAKE_CMD__"],
            "__TUYUAKE_CMD__");

        Assert.Contains("__TUYUAKE_CMD__", transcript, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateAsync_CanLaunchPowerShellCoreAndExchangeOutput()
    {
        var pwshPath = FindOnPath("pwsh.exe");
        if (pwshPath is null)
        {
            return;
        }

        var scriptPath = WriteTemporaryFile("tuyuake-pwsh-", ".ps1", "Write-Output '__TUYUAKE_PWSH__'");
        try
        {
            var transcript = await RunCommandSessionAsync(
                pwshPath,
                ["-NoLogo", "-NoProfile", "-File", scriptPath],
                "__TUYUAKE_PWSH__");

            Assert.Contains("__TUYUAKE_PWSH__", transcript, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(scriptPath);
        }
    }

    [Fact]
    public async Task CreateAsync_CanLaunchWslUbuntuAndExchangeOutput()
    {
        var wslPath = FindOnPath("wsl.exe");
        if (wslPath is null || !WslDistroExists("Ubuntu"))
        {
            return;
        }

        var transcript = await RunCommandSessionAsync(
            wslPath,
            ["-d", "Ubuntu", "--", "/bin/echo", "__TUYUAKE_WSL__"],
            "__TUYUAKE_WSL__");

        Assert.Contains("__TUYUAKE_WSL__", transcript, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateAsync_CanLaunchMsys2Ucrt64AndExchangeOutput()
    {
        const string bashPath = @"C:\msys64\usr\bin\bash.exe";
        if (!File.Exists(bashPath))
        {
            return;
        }

        Directory.CreateDirectory(@"C:\msys64\tmp");
        var scriptPath = $"/tmp/tuyuake-msys2-{Guid.NewGuid():N}.sh";
        var windowsScriptPath = $@"C:\msys64\tmp\{Path.GetFileName(scriptPath)}";
        File.WriteAllText(windowsScriptPath, "printf '__TUYUAKE_MSYS2__\\n'");

        try
        {
            var transcript = await RunCommandSessionAsync(
                bashPath,
                [scriptPath],
                "__TUYUAKE_MSYS2__",
                new Dictionary<string, string>
                {
                    ["CHERE_INVOKING"] = "1",
                    ["MSYSTEM"] = "UCRT64",
                    ["TERM"] = "xterm-256color"
                });

            Assert.Contains("__TUYUAKE_MSYS2__", transcript, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(windowsScriptPath);
        }
    }

    private static async Task<string> RunCommandSessionAsync(
        string command,
        IReadOnlyList<string> arguments,
        string sentinel,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var factory = new ConPtyPseudoConsoleFactory();
        IPseudoConsoleConnection? connection = null;

        try
        {
            connection = await factory.CreateAsync(new TerminalSessionOptions
            {
                SessionId = Guid.NewGuid().ToString("N"),
                ProfileId = "integration-test",
                Title = "integration-test",
                Command = command,
                Arguments = arguments,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment = environment ?? new Dictionary<string, string>(),
                InitialColumns = 120,
                InitialRows = 32
            });

            var liveConnection = connection;
            var outputTask = ReadToEndAsync(liveConnection.Output);
            var exitCode = await Task.Run(liveConnection.WaitForExit).WaitAsync(SessionTimeout).ConfigureAwait(false);
            await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
            liveConnection.Dispose();
            connection = null;
            var transcript = await outputTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            Assert.Equal(0, exitCode);
            Assert.Contains(sentinel, transcript, StringComparison.Ordinal);
            return transcript;
        }
        finally
        {
            connection?.Dispose();
        }
    }

    private static async Task<string> ReadToEndAsync(Stream output)
    {
        var builder = new StringBuilder();
        var buffer = new byte[4096];

        try
        {
            while (true)
            {
                var bytesRead = await output.ReadAsync(buffer.AsMemory(0, buffer.Length)).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    break;
                }

                builder.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
            }
        }
        catch (ObjectDisposedException)
        {
        }
        catch (IOException)
        {
        }

        return builder.ToString();
    }

    private static string? FindOnPath(string executableName)
    {
        var pathDirectories = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var directory in pathDirectories)
        {
            var candidate = Path.Combine(directory, executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool WslDistroExists(string distributionName)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "wsl.exe",
            Arguments = "-l -q",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            return false;
        }

        var output = process.StandardOutput.ReadToEnd().Replace("\0", string.Empty, StringComparison.Ordinal);
        process.WaitForExit((int)SessionTimeout.TotalMilliseconds);
        return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(line => string.Equals(line, distributionName, StringComparison.OrdinalIgnoreCase));
    }

    private static string WriteTemporaryFile(string prefix, string extension, string contents)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{prefix}{Guid.NewGuid():N}{extension}");
        File.WriteAllText(path, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return path;
    }
}
