# tuyuake architecture

tuyuake is a Windows-first drop-down terminal built as a resident WinUI 3 shell with a WebView2-hosted terminal surface.

## Runtime split

- `Tuyuake.App` boots the unpackaged WinUI 3 app, loads settings, initializes logging, enforces single-instance startup, and wires the shell, WebView2 host, and terminal session manager together.
- `Tuyuake.Shell` owns hotkey registration, tray integration, monitor targeting, and the show/hide state machine.
- `Tuyuake.TerminalBridge` owns terminal session lifecycle and the ConPTY boundary.
- `Tuyuake.Settings` owns versioned settings, default profiles, profile resolution, and atomic persistence.
- `Tuyuake.Contracts` defines the JSON bridge contracts between the native host and the TypeScript frontend.
- `Tuyuake.WebTerminal` renders xterm.js sessions, a compact tab strip, shortcuts, and host message handling through Vite + TypeScript.

## Current vertical slice

- The app starts as a single resident process.
- A global hotkey can toggle the window through the shell controller.
- The main window is an always-on-top borderless WinUI 3 window that animates from the top edge.
- WebView2 hosts the built frontend from `src/Tuyuake.WebTerminal/dist`.
- The frontend and host exchange JSON messages for bootstrap, session lifecycle, input, output, resize, and activation.
- External links are confirmed through the native host before launch.
- Dangerous output-side sequences such as OSC 52 are stripped by default before they reach the frontend.
- Settings default to `Ctrl+Alt+Backquote`, cursor-monitor targeting, and a 45% screen-height terminal window.

## Verification status

- Settings, shell state, terminal bridge, and frontend reducer/shortcut tests pass automatically.
- The automated ConPTY smoke suite now validates `cmd.exe`, `pwsh`, `wsl.exe -d Ubuntu`, and MSYS2 `bash.exe` launches on this machine.
