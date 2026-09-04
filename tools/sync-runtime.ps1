param(
    [string]$OcctRoot = '',
    [string]$OcctBin = '',
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = Split-Path -Parent $PSScriptRoot
$target = Join-Path $projectRoot 'external\OcctRuntime\win-x64'
$configPath = Join-Path $target 'runtime-config.json'

function Resolve-ExistingDirectory {
    param([string]$Path)
    if ([string]::IsNullOrWhiteSpace($Path)) { return $null }
    try {
        return (Resolve-Path -LiteralPath $Path -ErrorAction Stop).Path
    }
    catch {
        return $null
    }
}

function Test-OcctBin {
    param([string]$Directory)
    return -not [string]::IsNullOrWhiteSpace($Directory) -and
        (Test-Path -LiteralPath (Join-Path $Directory 'TKernel.dll'))
}

function Get-BinCandidatesFromRoot {
    param([string]$Root)
    if ([string]::IsNullOrWhiteSpace($Root)) { return @() }
    return @(
        (Join-Path $Root 'win64\vc14\bin'),
        (Join-Path $Root 'win64\vc143\bin'),
        (Join-Path $Root 'win64\vc144\bin'),
        (Join-Path $Root 'bin')
    )
}

function Infer-OcctRootFromBin {
    param([string]$Bin)
    if ([string]::IsNullOrWhiteSpace($Bin)) { return $null }
    $normalized = [IO.Path]::GetFullPath($Bin).TrimEnd([char[]]@('\', '/'))
    if ($normalized -match '^(.*)[\\/]win64[\\/]vc14(?:3|4)?[\\/]bin$') {
        return $Matches[1]
    }
    return $null
}

function Find-OcctRuntime {
    param([string]$RequestedRoot, [string]$RequestedBin)

    $explicitBin = Resolve-ExistingDirectory $RequestedBin
    if (Test-OcctBin $explicitBin) {
        $rootFromBin = Infer-OcctRootFromBin $explicitBin
        return [pscustomobject]@{ Root = $rootFromBin; Bin = $explicitBin; Source = 'OcctBin parameter' }
    }
    if (-not [string]::IsNullOrWhiteSpace($RequestedBin)) {
        throw "OCCT runtime bin '$RequestedBin' does not contain TKernel.dll."
    }

    $rootCandidates = New-Object System.Collections.Generic.List[object]
    if (-not [string]::IsNullOrWhiteSpace($RequestedRoot)) {
        $rootCandidates.Add([pscustomobject]@{ Path = $RequestedRoot; Source = 'OcctRoot parameter' })
    }
    foreach ($name in @('OCCT_ROOT', 'CASROOT')) {
        $value = [Environment]::GetEnvironmentVariable($name)
        if (-not [string]::IsNullOrWhiteSpace($value)) {
            $rootCandidates.Add([pscustomobject]@{ Path = $value; Source = "environment $name" })
        }
    }
    foreach ($portable in @(
        (Join-Path $projectRoot 'external\occt'),
        (Join-Path $projectRoot 'occt')
    )) {
        if (Test-Path -LiteralPath $portable) {
            $rootCandidates.Add([pscustomobject]@{ Path = $portable; Source = 'project-local OCCT' })
        }
    }

    foreach ($candidate in $rootCandidates) {
        $resolvedRoot = Resolve-ExistingDirectory ([string]$candidate.Path)
        if ([string]::IsNullOrWhiteSpace($resolvedRoot)) { continue }
        foreach ($binCandidate in Get-BinCandidatesFromRoot $resolvedRoot) {
            $resolvedBin = Resolve-ExistingDirectory $binCandidate
            if (Test-OcctBin $resolvedBin) {
                return [pscustomobject]@{ Root = $resolvedRoot; Bin = $resolvedBin; Source = [string]$candidate.Source }
            }
        }
    }

    $currentPath = [Environment]::GetEnvironmentVariable('PATH')
    if ($null -eq $currentPath) { $currentPath = '' }
    $pathEntries = $currentPath -split ';' |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    foreach ($entry in $pathEntries) {
        $resolved = Resolve-ExistingDirectory $entry
        if (Test-OcctBin $resolved) {
            return [pscustomobject]@{ Root = (Infer-OcctRootFromBin $resolved); Bin = $resolved; Source = 'PATH' }
        }
    }

    return $null
}

$runtime = Find-OcctRuntime -RequestedRoot $OcctRoot -RequestedBin $OcctBin
if ($null -eq $runtime) {
    throw @"
OCCT 7.9 runtime was not found.
OcctCSharpBridge dist/win-x64 intentionally does not contain OCCT TK*.dll files.

Use one of these forms:
  .\tools\sync-runtime.ps1 -OcctRoot "D:\tools\occt-vc144-64"
  .\tools\sync-runtime.ps1 -OcctBin  "D:\tools\occt-vc144-64\win64\vc14\bin"

Or set OCCT_ROOT / CASROOT before running this script.
"@
}

if ($Clean -and (Test-Path -LiteralPath $target)) {
    Remove-Item -LiteralPath $target -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $target | Out-Null
if (-not $Clean) {
    Get-ChildItem -LiteralPath $target -Filter '*.dll' -File -ErrorAction SilentlyContinue |
        Remove-Item -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $configPath -Force -ErrorAction SilentlyContinue
}

$sourceDirectories = New-Object System.Collections.Generic.List[string]
$sourceDirectories.Add([string]$runtime.Bin)

if (-not [string]::IsNullOrWhiteSpace([string]$runtime.Root)) {
    $thirdPartyRoot = Join-Path ([string]$runtime.Root) '3rdparty-vc14-64'
    if (Test-Path -LiteralPath $thirdPartyRoot) {
        foreach ($component in Get-ChildItem -LiteralPath $thirdPartyRoot -Directory -ErrorAction SilentlyContinue) {
            foreach ($relative in @('bin\x64', 'bin\win64', 'bin')) {
                $directory = Join-Path $component.FullName $relative
                if (Test-Path -LiteralPath $directory) {
                    $sourceDirectories.Add($directory)
                }
            }
        }
    }
}

$copied = 0
foreach ($directory in $sourceDirectories | Select-Object -Unique) {
    foreach ($file in Get-ChildItem -LiteralPath $directory -Filter '*.dll' -File -ErrorAction SilentlyContinue) {
        Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $target $file.Name) -Force
        $copied++
    }
}

if (-not (Test-Path -LiteralPath (Join-Path $target 'TKernel.dll'))) {
    throw "Runtime synchronization did not produce TKernel.dll from '$($runtime.Bin)'."
}

$config = [ordered]@{
    schemaVersion = 1
    occtVersion = '7.9.0'
    occtRoot = if ([string]::IsNullOrWhiteSpace([string]$runtime.Root)) { $null } else { [string]$runtime.Root }
    occtBin = [string]$runtime.Bin
    source = [string]$runtime.Source
    synchronizedAt = [DateTimeOffset]::Now.ToString('O')
}
$json = $config | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText($configPath, $json + [Environment]::NewLine, [Text.UTF8Encoding]::new($true))

Write-Host "[sync-runtime] Source: $($runtime.Source)"
Write-Host "[sync-runtime] OCCT root: $($runtime.Root)"
Write-Host "[sync-runtime] OCCT bin:  $($runtime.Bin)"
Write-Host "[sync-runtime] DLL files: $copied"
Write-Host "[sync-runtime] Ready:     $target" -ForegroundColor Green
