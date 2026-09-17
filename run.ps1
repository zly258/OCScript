param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Language = '',
    [string]$OcctRoot = $env:OCCT_ROOT
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$exe = Join-Path $root "ModelScript.App\bin\x64\$Configuration\net10.0-windows7.0\ModelScript.exe"
$applicationDirectory = Split-Path -Parent $exe
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw "Application was not built: $exe. Run .\build.ps1 first."
}
if (-not (Test-Path -LiteralPath (Join-Path $applicationDirectory 'OcctNative.dll') -PathType Leaf)) {
    throw "OcctNative.dll is missing from the application output. Run .\build.ps1 again with a valid shared Bridge SDK."
}

if ([string]::IsNullOrWhiteSpace($OcctRoot)) { $OcctRoot = $env:CASROOT }
if ([string]::IsNullOrWhiteSpace($OcctRoot)) { $OcctRoot = 'D:\tools\occt-vc144-64' }
$OcctRoot = [System.IO.Path]::GetFullPath($OcctRoot)
$occtBinCandidates = @(
    (Join-Path $OcctRoot 'win64\vc14\bin'),
    (Join-Path $OcctRoot 'win64\vc143\bin'),
    (Join-Path $OcctRoot 'win64\vc144\bin'),
    (Join-Path $OcctRoot 'bin')
)
$occtBin = $occtBinCandidates | Where-Object { Test-Path -LiteralPath (Join-Path $_ 'TKernel.dll') -PathType Leaf } | Select-Object -First 1
if ([string]::IsNullOrWhiteSpace($occtBin)) {
    throw "OCCT 7.9 runtime was not found below '$OcctRoot'. Pass -OcctRoot or set OCCT_ROOT/CASROOT."
}

function Add-PathEntry {
    param([Parameter(Mandatory = $true)][string]$Directory)
    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return }
    $fullDirectory = [System.IO.Path]::GetFullPath($Directory).TrimEnd('\')
    $current = [Environment]::GetEnvironmentVariable('PATH')
    if ($null -eq $current) { $current = '' }
    foreach ($entry in $current.Split(';', [System.StringSplitOptions]::RemoveEmptyEntries)) {
        try {
            if ([System.IO.Path]::GetFullPath($entry).TrimEnd('\').Equals($fullDirectory, [System.StringComparison]::OrdinalIgnoreCase)) { return }
        }
        catch { }
    }
    $env:PATH = if ([string]::IsNullOrEmpty($current)) { $fullDirectory } else { "$fullDirectory;$current" }
}

$env:OCCT_ROOT = $OcctRoot
$env:CASROOT = $OcctRoot
$env:OCCT_BRIDGE_NATIVE_DIR = $applicationDirectory
Add-PathEntry $applicationDirectory
Add-PathEntry $occtBin

$thirdPartyRoot = Join-Path $OcctRoot '3rdparty-vc14-64'
if (Test-Path -LiteralPath $thirdPartyRoot -PathType Container) {
    Get-ChildItem -LiteralPath $thirdPartyRoot -Directory | Sort-Object Name | ForEach-Object {
        foreach ($relative in @('bin\x64', 'bin\win64', 'bin')) { Add-PathEntry (Join-Path $_.FullName $relative) }
    }
}

$args = @()
if (-not [string]::IsNullOrWhiteSpace($Language)) { $args += "-lang:$Language" }
Write-Host "[run] Application: $exe"
Write-Host "[run] OCCT root:   $OcctRoot"
& $exe @args
if ($LASTEXITCODE -ne 0) { throw "ModelScript exited with code $LASTEXITCODE." }
