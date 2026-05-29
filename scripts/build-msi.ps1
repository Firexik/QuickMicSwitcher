[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$Version,

    [Parameter(Mandatory = $false)]
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",

    [Parameter(Mandatory = $false)]
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

function Resolve-RepoRoot {
    param([string]$ScriptRoot)
    return (Resolve-Path (Join-Path $ScriptRoot "..")).Path
}

function Assert-PathUnderRoot {
    param(
        [Parameter(Mandatory = $true)]
        [string]$CandidatePath,

        [Parameter(Mandatory = $true)]
        [string]$RootPath
    )

    $candidate = [System.IO.Path]::GetFullPath($CandidatePath)
    $root = [System.IO.Path]::GetFullPath($RootPath)

    if (-not $candidate.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to modify '$candidate' because it is outside '$root'."
    }

    return $candidate
}

function Get-VersionFromCsproj {
    param([string]$ProjectPath)

    [xml]$xml = Get-Content -Path $ProjectPath

    $versionNode = $xml.Project.PropertyGroup.Version | Select-Object -First 1
    if ($versionNode -and -not [string]::IsNullOrWhiteSpace($versionNode)) {
        return $versionNode.Trim()
    }

    $versionPrefixNode = $xml.Project.PropertyGroup.VersionPrefix | Select-Object -First 1
    if ($versionPrefixNode -and -not [string]::IsNullOrWhiteSpace($versionPrefixNode)) {
        return $versionPrefixNode.Trim()
    }

    throw "Version was not found in '$ProjectPath'. Define <Version>major.minor.patch</Version> in the app csproj or pass -Version explicitly."
}

function Invoke-Dotnet {
    param([string[]]$Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

$repoRoot = Resolve-RepoRoot -ScriptRoot $PSScriptRoot
$appProject = Join-Path $repoRoot "QuickMicSwitcher\QuickMicSwitcher.csproj"
$installerProject = Join-Path $repoRoot "Installer\QuickMicSwitcher.Installer.wixproj"

if (-not (Test-Path -LiteralPath $appProject)) {
    throw "App project was not found at '$appProject'."
}

if (-not (Test-Path -LiteralPath $installerProject)) {
    throw "Installer project was not found at '$installerProject'."
}

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = Get-VersionFromCsproj -ProjectPath $appProject
}

if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version must be in 'major.minor.patch' format. Current value: '$Version'."
}

$publishDir = Assert-PathUnderRoot -CandidatePath (Join-Path $repoRoot "artifacts\publish\$Runtime") -RootPath $repoRoot
$installerArtifactsDir = Assert-PathUnderRoot -CandidatePath (Join-Path $repoRoot "artifacts\installer") -RootPath $repoRoot
$installerBuildDir = Assert-PathUnderRoot -CandidatePath (Join-Path $repoRoot "Installer\bin\$Configuration") -RootPath $repoRoot

if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

if (Test-Path -LiteralPath $installerArtifactsDir) {
    Remove-Item -LiteralPath $installerArtifactsDir -Recurse -Force
}

Invoke-Dotnet -Arguments @(
    "publish"
    $appProject
    "-c", $Configuration
    "-r", $Runtime
    "--self-contained", "true"
    "-p:PublishSingleFile=false"
    "-o", $publishDir
)

$publishDirForWix = [System.IO.Path]::GetFullPath($publishDir + [System.IO.Path]::DirectorySeparatorChar)

Invoke-Dotnet -Arguments @(
    "build"
    $installerProject
    "-c", $Configuration
    "-p:AppVersion=$Version"
    "-p:PublishDir=$publishDirForWix"
)

if (-not (Test-Path -LiteralPath $installerBuildDir)) {
    throw "Installer output folder '$installerBuildDir' was not created."
}

$msi = Get-ChildItem -LiteralPath $installerBuildDir -Filter "*.msi" -Recurse `
    | Sort-Object LastWriteTimeUtc -Descending `
    | Select-Object -First 1

if ($null -eq $msi) {
    throw "Installer build completed, but no .msi file was produced under '$installerBuildDir'."
}

New-Item -ItemType Directory -Path $installerArtifactsDir -Force | Out-Null

$finalMsiPath = Join-Path $installerArtifactsDir "QuickMicSwitcher-$Version-$Runtime.msi"
Copy-Item -LiteralPath $msi.FullName -Destination $finalMsiPath -Force

@(
    Get-ChildItem -LiteralPath $msi.DirectoryName -Filter "*.cab" -File
) | ForEach-Object {
    $destination = Join-Path $installerArtifactsDir $_.Name
    Copy-Item -LiteralPath $_.FullName -Destination $destination -Force
    Write-Host "CAB copied: $destination"
}

Write-Host "MSI created: $finalMsiPath"
