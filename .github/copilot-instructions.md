# QuickMicSwitcher Repository Instructions

## Versioning (Mandatory)

- For every issue/PR code change, bump `QuickMicSwitcher/QuickMicSwitcher.csproj` `<Version>`.
- Use `major.minor.patch` format only.
- Prefer the smallest justified increment:
  - `patch`: bug fixes, refactors, small UI or process changes
  - `minor`: backward-compatible feature additions
  - `major`: breaking changes
- Never decrease the version.
- Avoid large jumps for small changes.

## Consistency Checks

- Keep installer version defaults aligned with app version when needed:
  - `Installer/QuickMicSwitcher.Installer.wixproj` `<AppVersion>`
- If versioning files are modified, ensure build still passes:
  - `dotnet build QuickMicSwitcher/QuickMicSwitcher.csproj -c Release`
