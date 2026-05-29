# QuickMicSwitcher

[![CI](https://github.com/Firexik/QuickMicSwitcher/actions/workflows/ci.yml/badge.svg)](https://github.com/Firexik/QuickMicSwitcher/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](./LICENSE)

<img width="1536" height="1024" alt="QuickMicSwitcher icon" src="https://github.com/user-attachments/assets/eb81923a-0f3c-4ed8-b1b8-29db8b52a880" />

QuickMicSwitcher is a lightweight Windows app that lets you instantly switch between two microphone devices with a global hotkey, tray action, or a single button click.

## Features

- Pick two microphones (`Mic A` and `Mic B`) and quickly toggle between them.
- Register a custom global hotkey.
- Run in the system tray with context menu actions:
  - Open settings
  - Switch now
  - Exit
- Optional auto start at user sign-in.
- Optional silent background start when auto start is enabled.
- Windows toast notifications after successful switch.
- Persistent settings stored in `%AppData%`.
- Export/import configuration to a user-selected file.

## Requirements

- Windows 10 (build `17763` or newer) or Windows 11.
- .NET SDK `10.0.x` (for building/running from source).
- At least one active microphone/input device.
- Optional for MSI packaging: WiX Toolset extension for Visual Studio 2026.

## Getting Started

```powershell
git clone https://github.com/Firexik/QuickMicSwitcher.git
cd QuickMicSwitcher
dotnet restore QuickMicSwitcher/QuickMicSwitcher.csproj
dotnet build QuickMicSwitcher/QuickMicSwitcher.csproj -c Release
dotnet run --project QuickMicSwitcher/QuickMicSwitcher.csproj
```

## Usage

1. Start the app.
2. In `Microphone pairing`, select `Mic A` and `Mic B`.
3. (Optional) Click `Capture hotkey` and press your preferred shortcut.
4. (Optional) Enable `Run on startup`.
5. (Optional) Enable `Start silently in background` (available only when startup is enabled).
6. Settings are saved automatically after each change.
7. (Optional) Export or import configuration from the `Options` tab.
8. Switch microphones using:
   - the configured hotkey
   - `Switch now` button
   - tray menu `Switch now`

## Configuration Storage

Settings are saved to:

`%AppData%\MicQuickSwitch\settings.json`

Stored values:

- `MicAId`
- `MicBId`
- `HotkeyModifiers`
- `HotkeyKey`
- `StartWithWindows`
- `StartSilentlyWithWindows`

## Build and Development

### Main technologies

- C# + WPF (`net10.0-windows10.0.17763.0`)
- [WPF UI](https://wpfui.lepo.co/)
- [NAudio](https://github.com/naudio/NAudio)
- `Microsoft.Toolkit.Uwp.Notifications`

### Useful commands

```powershell
# Restore dependencies
dotnet restore QuickMicSwitcher/QuickMicSwitcher.csproj

# Build release
dotnet build QuickMicSwitcher/QuickMicSwitcher.csproj -c Release

# Run app
dotnet run --project QuickMicSwitcher/QuickMicSwitcher.csproj

# Build MSI installer (publish + package)
.\scripts\build-msi.ps1
```

### MSI Installer (Issue #26)

- Installer project: `Installer/QuickMicSwitcher.Installer.wixproj`
- Build helper: `scripts/build-msi.ps1`
- Full instructions: `Installer/README.md`

The MSI is configured for major upgrades, so installing a newer version updates the previous installation without manual uninstall.

## Troubleshooting

- `Hotkey registration failed (Win32: ...)`
  - Choose a different hotkey that is not already used by another app.
- Selected microphone no longer exists
  - Click `Refresh devices`, then reselect the microphones.
- Notifications are missing
  - Verify system notifications are enabled for desktop apps.
- Startup does not work
  - Re-toggle `Run on startup` and verify user startup policies.

## Project Structure

- `QuickMicSwitcher/MainWindow.xaml(.cs)` - main UI and app flow.
- `QuickMicSwitcher/AudioDeviceService.cs` - capture device discovery and default-device switching.
- `QuickMicSwitcher/PolicyConfig.cs` - COM interop for default endpoint role updates.
- `QuickMicSwitcher/Hotkey*.cs` - global hotkey registration and capture.
- `QuickMicSwitcher/SettingsStore.cs` - JSON settings persistence.
- `QuickMicSwitcher/StartupManager.cs` - Windows Run registry toggle.
- `Installer/` - WiX MSI project and packaging docs.

## Community and Process

- Code of Conduct: [CODE_OF_CONDUCT.md](./CODE_OF_CONDUCT.md)
- Contributing guide: [CONTRIBUTING.md](./CONTRIBUTING.md)
- Security policy: [SECURITY.md](./SECURITY.md)
- Support guide: [SUPPORT.md](./SUPPORT.md)

## License

Licensed under [MIT](./LICENSE).
