# Contributing to QuickMicSwitcher

Thanks for considering a contribution.

## Before You Start

- Check existing issues and pull requests to avoid duplicate work.
- Open an issue for larger changes so scope can be aligned early.
- Keep pull requests focused and small when possible.

## Local Setup

```powershell
git clone https://github.com/Firexik/QuickMicSwitcher.git
cd QuickMicSwitcher
dotnet restore QuickMicSwitcher/QuickMicSwitcher.csproj
dotnet build QuickMicSwitcher/QuickMicSwitcher.csproj -c Release
```

Run the app:

```powershell
dotnet run --project QuickMicSwitcher/QuickMicSwitcher.csproj
```

## Development Guidelines

- Target framework is `net10.0-windows10.0.17763.0`.
- Keep nullable reference types enabled.
- Follow existing naming and file organization patterns.
- Prefer simple, explicit logic over clever abstractions.
- Add comments only where the code is not self-explanatory.

## Versioning Rules (Required)

- Every issue/PR implementation must bump `QuickMicSwitcher/QuickMicSwitcher.csproj` `<Version>`.
- Version format must stay `major.minor.patch`.
- Use the smallest sensible bump:
  - patch: small fixes, refactors, UI polish, docs/process tweaks
  - minor: backward-compatible feature additions
  - major: breaking changes
- Do not decrease versions and avoid large jumps for small changes.
- Keep installer defaults aligned when touching versioning (`Installer/QuickMicSwitcher.Installer.wixproj`).

## Validation Checklist

Before opening a pull request:

1. Build succeeds in `Release` mode.
2. Main flows are manually verified:
   - device refresh
   - switch action
   - hotkey capture + registration
   - tray actions
   - settings save/reload
3. App version was bumped in `QuickMicSwitcher/QuickMicSwitcher.csproj`.
4. No unrelated file changes are included.

## Pull Request Process

1. Create a branch from `main`.
2. Implement your change with a clear commit history.
3. Open a pull request using the provided template.
4. Link related issue(s) in the PR description.
5. Address review feedback and keep discussion constructive.

## Reporting Bugs or Requesting Features

Use GitHub issue templates:

- `Bug report`
- `Feature request`

If no template fits, follow [SUPPORT.md](./SUPPORT.md).
