# MSI Installer (Issue #26)

This repository includes a WiX-based MSI installer project:

- `Installer/QuickMicSwitcher.Installer.wixproj`
- `Installer/Product.wxs`

## Why this setup

- Uses MSI major upgrade flow, so installing a newer version updates the existing installation.
- No manual uninstall is required when version is increased.
- Installer source is text-based and versioned in Git.

## Visual Studio 2026 setup

Install the WiX Toolset Visual Studio extension for VS 2026 and open `QuickMicSwitcher.slnx`.
The installer project is pinned to `WixToolset.Sdk 6.0.2`.

After extension install, use `scripts/build-msi.ps1` for the default flow.
If `artifacts/publish/win-x64` already exists, you can also build the installer project directly from Solution Explorer.

## Recommended developer flow

Use the helper script from repo root:

```powershell
.\scripts\build-msi.ps1
```

Optional explicit version:

```powershell
.\scripts\build-msi.ps1 -Version 1.2.0
```

The script:

1. Publishes the app to `artifacts/publish/win-x64`.
2. Builds the WiX installer with that publish output.
3. Copies final MSI to `artifacts/installer/QuickMicSwitcher-<version>-win-x64.msi`.
4. Copies required sidecar cabinet file(s) (for example `cab1.cab`) to `artifacts/installer/`.

Distribute the full contents of `artifacts/installer/` together so installation source files are always available.

## Versioning rule for update installs

For MSI updates, version must change in `major.minor.patch` format.

Default source of version is:

- `QuickMicSwitcher/QuickMicSwitcher.csproj` -> `<Version>...</Version>`

You can also override per build using `-Version` in script.
