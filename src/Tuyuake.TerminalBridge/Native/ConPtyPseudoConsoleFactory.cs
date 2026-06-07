using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Models;

namespace DropDownTerminal.TerminalBridge.Native;

public sealed class ConPtyPseudoConsoleFactory : IPseudoConsoleFactory
{
    private const int ProcThreadAttributePseudoConsole = 0x00020016;
    private const int StartfUseStdHandles = 0x00000100;
    private const uint ExtendedStartupInfoPresent = 0x00080000;
    private const uint UnicodeEnvironment = 0x00000400;

    public Task<IPseudoConsoleConnection> CreateAsync(TerminalSessionOptions options, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        CreatePipePair(out var pseudoConsoleInput, out var appInputWriter);
        CreatePipePair(out var appOutputReader, out var pseudoConsoleOutput);

        var result = CreatePseudoConsole(
            new Coord((short)options.InitialColumns, (short)options.InitialRows),
            pseudoConsoleInput.DangerousGetHandle(),
            pseudoConsoleOutput.DangerousGetHandle(),
            0,
            out var pseudoConsoleHandle);

        if (result != 0)
        {
            pseudoConsoleInput.Dispose();
            pseudoConsoleOutput.Dispose();
            appInputWriter.Dispose();
            appOutputReader.Dispose();
            throw new Win32Exception(result, "Unable to create a ConPTY pseudo console.");
        }

        var attributeListSize = IntPtr.Zero;
        InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref attributeListSize);
        var attributeList = Marshal.AllocHGlobal(attributeListSize);

        try
        {
            if (!InitializeProcThreadAttributeList(attributeList, 1, 0, ref attributeListSize))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to initialize the process attribute list.");
            }

            if (!UpdateProcThreadAttribute(
                    attributeList,
                    0,
                    (IntPtr)ProcThreadAttributePseudoConsole,
                    pseudoConsoleHandle,
                    (IntPtr)IntPtr.Size,
                    IntPtr.Zero,
                    IntPtr.Zero))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to attach the pseudo console to the child process.");
            }

            var startupInfo = new StartupInfoEx
            {
                StartupInfo = new StartupInfo
                {
                    cb = Marshal.SizeOf<StartupInfoEx>(),
                    dwFlags = StartfUseStdHandles
                },
                lpAttributeList = attributeList
            };

            var environmentBlock = BuildEnvironmentBlock(options.Environment);

            try
            {
                SetHandleInformation(appInputWriter, 1, 0);
                SetHandleInformation(appOutputReader, 1, 0);
                var commandLine = new StringBuilder(BuildCommandLine(options.Command, options.Arguments));

                if (!CreateProcessW(
                        options.Command,
                        commandLine,
                        IntPtr.Zero,
                        IntPtr.Zero,
                        false,
                        ExtendedStartupInfoPresent | UnicodeEnvironment,
                        environmentBlock,
                        options.WorkingDirectory,
                        ref startupInfo,
                        out var processInformation))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to launch the child process for the terminal session.");
                }

                pseudoConsoleInput.Dispose();
                pseudoConsoleOutput.Dispose();

                var process = Process.GetProcessById(processInformation.dwProcessId);
                var processHandle = new SafeWaitHandle(processInformation.hProcess, ownsHandle: true);
                CloseHandle(processInformation.hThread);

                var inputStream = new FileStream(appInputWriter, FileAccess.Write, 4096, false);
                var outputStream = new FileStream(appOutputReader, FileAccess.Read, 4096, false);
                return Task.FromResult<IPseudoConsoleConnection>(
                    new ConPtyPseudoConsoleConnection(
                        process,
                        processHandle,
                        pseudoConsoleHandle,
                        inputStream,
                        outputStream));
            }
            finally
            {
                if (environmentBlock != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(environmentBlock);
                }
            }
        }
        catch
        {
            pseudoConsoleInput.Dispose();
            pseudoConsoleOutput.Dispose();
            ClosePseudoConsole(pseudoConsoleHandle);
            appInputWriter.Dispose();
            appOutputReader.Dispose();
            throw;
        }
        finally
        {
            DeleteProcThreadAttributeList(attributeList);
            Marshal.FreeHGlobal(attributeList);
        }
    }

    private static void CreatePipePair(out SafeFileHandle readSide, out SafeFileHandle writeSide)
    {
        var securityAttributes = new SecurityAttributes
        {
            nLength = Marshal.SizeOf<SecurityAttributes>(),
            bInheritHandle = true
        };

        if (!CreatePipe(out readSide, out writeSide, ref securityAttributes, 0))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to create an anonymous pipe.");
        }
    }

    private static string BuildCommandLine(string command, IReadOnlyList<string> arguments)
    {
        var segments = new List<string> { Quote(command) };
        segments.AddRange(arguments.Select(Quote));
        return string.Join(' ', segments);
    }

    private static string Quote(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "\"\"";
        }

        if (!value.Contains(' ') && !value.Contains('"'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\\\"")}\"";
    }

    private static IntPtr BuildEnvironmentBlock(IReadOnlyDictionary<string, string> overrides)
    {
        var variables = Environment.GetEnvironmentVariables()
            .Cast<System.Collections.DictionaryEntry>()
            .ToDictionary(
                entry => (string)entry.Key,
                entry => (string?)entry.Value ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in overrides)
        {
            variables[key] = value;
        }

        var block = string.Join('\0', variables.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key}={entry.Value}")) + "\0\0";
        return Marshal.StringToHGlobalUni(block);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CreatePipe(
        out SafeFileHandle hReadPipe,
        out SafeFileHandle hWritePipe,
        ref SecurityAttributes lpPipeAttributes,
        int nSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern int CreatePseudoConsole(
        Coord size,
        IntPtr hInput,
        IntPtr hOutput,
        uint dwFlags,
        out IntPtr phPC);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern void ClosePseudoConsole(IntPtr hPC);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(
        IntPtr lpAttributeList,
        int dwAttributeCount,
        int dwFlags,
        ref IntPtr lpSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(
        IntPtr lpAttributeList,
        uint dwFlags,
        IntPtr attribute,
        IntPtr lpValue,
        IntPtr cbSize,
        IntPtr lpPreviousValue,
        IntPtr lpReturnSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern void DeleteProcThreadAttributeList(IntPtr lpAttributeList);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcessW(
        string? lpApplicationName,
        StringBuilder lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string lpCurrentDirectory,
        ref StartupInfoEx lpStartupInfo,
        out ProcessInformation lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetHandleInformation(SafeHandle hObject, uint dwMask, uint dwFlags);

    [StructLayout(LayoutKind.Sequential)]
    private struct Coord
    {
        public Coord(short x, short y)
        {
            X = x;
            Y = y;
        }

        public short X;
        public short Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public int nLength;
        public IntPtr lpSecurityDescriptor;
        [MarshalAs(UnmanagedType.Bool)]
        public bool bInheritHandle;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int cb;
        public string? lpReserved;
        public string? lpDesktop;
        public string? lpTitle;
        public int dwX;
        public int dwY;
        public int dwXSize;
        public int dwYSize;
        public int dwXCountChars;
        public int dwYCountChars;
        public int dwFillAttribute;
        public int dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfoEx
    {
        public StartupInfo StartupInfo;
        public IntPtr lpAttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public int dwProcessId;
        public int dwThreadId;
    }

    private sealed class ConPtyPseudoConsoleConnection : IPseudoConsoleConnection
    {
        private readonly Process _process;
        private readonly SafeWaitHandle _processHandle;
        private readonly IntPtr _pseudoConsoleHandle;

        public ConPtyPseudoConsoleConnection(Process process, SafeWaitHandle processHandle, IntPtr pseudoConsoleHandle, Stream input, Stream output)
        {
            _process = process;
            _processHandle = processHandle;
            _pseudoConsoleHandle = pseudoConsoleHandle;
            Input = input;
            Output = output;
        }

        public int ProcessId => _process.Id;

        public Stream Input { get; }

        public Stream Output { get; }

        public void Resize(int columns, int rows)
        {
            ResizePseudoConsole(_pseudoConsoleHandle, new Coord((short)columns, (short)rows));
        }

        public int WaitForExit()
        {
            WaitForSingleObject(_processHandle.DangerousGetHandle(), Infinite);

            if (!GetExitCodeProcess(_processHandle, out var exitCode))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to obtain the process exit code.");
            }

            return unchecked((int)exitCode);
        }

        public void Kill()
        {
            if (HasExited())
            {
                return;
            }

            _process.Kill(entireProcessTree: true);
        }

        public void Dispose()
        {
            if (!HasExited())
            {
                _process.Kill(entireProcessTree: true);
            }

            ClosePseudoConsole(_pseudoConsoleHandle);
            Input.Dispose();
            _process.Dispose();
            _processHandle.Dispose();
        }

        private bool HasExited()
            => WaitForSingleObject(_processHandle.DangerousGetHandle(), 0) == WaitObject0;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern int ResizePseudoConsole(IntPtr hPC, Coord size);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeProcess(SafeHandle hProcess, out uint exitCode);

        private const uint Infinite = 0xFFFFFFFF;
        private const uint WaitObject0 = 0x00000000;
    }
}
