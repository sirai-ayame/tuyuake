# profiles

Profiles are stored in `%LocalAppData%\tuyuake\settings.json`.
If `%LocalAppData%\tuyuake\settings.json` does not exist yet, tuyuake imports the legacy `%LocalAppData%\yoake\settings.json` on first launch.

## Schema shape

```json
{
  "schemaVersion": 1,
  "defaultProfileId": "pwsh",
  "profiles": [
    {
      "id": "pwsh",
      "displayName": "PowerShell 7",
      "command": "C:\\Users\\<user>\\AppData\\Local\\Microsoft\\WinGet\\Packages\\...\\pwsh.exe",
      "arguments": [],
      "workingDirectory": "%USERPROFILE%",
      "environment": {},
      "icon": "powershell",
      "defaultTabTitle": "pwsh"
    }
  ]
}
```

## Built-in profiles

- `powershell`
- `pwsh`
- `cmd`
- `wsl-ubuntu`
- `wsl-debian`
- `msys2-ucrt64`

On first launch, tuyuake resolves built-in executables against the current machine when possible. For example, `pwsh.exe`, `wsl.exe`, and `cmd.exe` are expanded to concrete paths when they are discoverable on `PATH`.

The default profile is selected from the first launchable built-in profile in this order:

- `pwsh`
- `powershell`
- `cmd`
- `wsl-ubuntu`
- `msys2-ucrt64`

Environment variables in `command`, `arguments`, `workingDirectory`, and environment values are expanded during profile resolution.
