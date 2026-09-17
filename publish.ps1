param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [ValidateSet('win-x64')]
    [string]$RuntimeIdentifier = 'win-x64',
    [string]$OutputPath = '',
    [switch]$FrameworkDependent,
    [switch]$NoArchive,
    [string]$OcctRoot = $env:OCCT_ROOT
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = [System.IO.Path]::GetFullPath($PSScriptRoot)
$project = Join-Path $root 'ModelScript.App\ModelScript.App.csproj'
$buildScript = Join-Path $root 'build.ps1'
$bridgeSdk = if (-not [string]::IsNullOrWhiteSpace($env:OCCTCSHARPBRIDGE_SDK)) {
    [System.IO.Path]::GetFullPath($env:OCCTCSHARPBRIDGE_SDK)
} else {
    $localPortable = Join-Path (Split-Path $root -Parent) 'OcctCSharpBridge\artifacts\publish\OcctCSharpBridge-3.0.0-win-x64-portable'
    if (Test-Path -LiteralPath (Join-Path $localPortable 'package-manifest.json') -PathType Leaf) { $localPortable }
    else { Join-Path $env:ProgramFiles 'OcctCSharpBridge\SDK\3.0\win-x64' }
}
$env:OCCTCSHARPBRIDGE_SDK = $bridgeSdk
$runtimeDirectory = Join-Path $bridgeSdk 'runtime'
$flatNative = Join-Path $bridgeSdk 'OcctNative.dll'
$runtimeNative = Join-Path $runtimeDirectory 'OcctNative.dll'
$bridgeRuntime = if (Test-Path -LiteralPath $flatNative -PathType Leaf) { $bridgeSdk }
elseif (Test-Path -LiteralPath $runtimeNative -PathType Leaf) { $runtimeDirectory }
else { $runtimeDirectory }
$defaultOutput = Join-Path $root "artifacts\publish\ModelScript-$Configuration-$RuntimeIdentifier"
$output = if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    [System.IO.Path]::GetFullPath($defaultOutput)
}
elseif ([System.IO.Path]::IsPathRooted($OutputPath)) {
    [System.IO.Path]::GetFullPath($OutputPath)
}
else {
    [System.IO.Path]::GetFullPath((Join-Path $root $OutputPath))
}
$pathTrimChars = [char[]]@([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar)
$archive = $output.TrimEnd($pathTrimChars) + '.zip'
$runtimeOutput = Join-Path $output 'runtime'

function Assert-File {
    param([Parameter(Mandatory = $true)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Required file was not found: $Path" }
}

function Assert-SafeOutputPath {
    param([Parameter(Mandatory = $true)][string]$Path)
    $normalizedRoot = $root.TrimEnd($pathTrimChars)
    $normalizedOutput = ([System.IO.Path]::GetFullPath($Path)).TrimEnd($pathTrimChars)
    $rootPath = ([System.IO.Path]::GetPathRoot($normalizedOutput)).TrimEnd($pathTrimChars)
    if ([string]::IsNullOrWhiteSpace($normalizedOutput) -or
        [string]::Equals($normalizedOutput, $rootPath, [System.StringComparison]::OrdinalIgnoreCase) -or
        [string]::Equals($normalizedOutput, $normalizedRoot, [System.StringComparison]::OrdinalIgnoreCase) -or
        $normalizedRoot.StartsWith($normalizedOutput + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Unsafe publish output path: $normalizedOutput"
    }
}

function Find-OcctBin {
    param([Parameter(Mandatory = $true)][string]$RootPath)
    foreach ($candidate in @(
        (Join-Path $RootPath 'win64\vc14\bin'),
        (Join-Path $RootPath 'win64\vc143\bin'),
        (Join-Path $RootPath 'win64\vc144\bin'),
        (Join-Path $RootPath 'bin')
    )) {
        if (Test-Path -LiteralPath (Join-Path $candidate 'TKernel.dll') -PathType Leaf) { return $candidate }
    }
    return $null
}

function Copy-NativeRuntime {
    param(
        [Parameter(Mandatory = $true)][string]$SourceDirectory,
        [Parameter(Mandatory = $true)][string]$DestinationDirectory
    )
    if (-not (Test-Path -LiteralPath $SourceDirectory -PathType Container)) { return 0 }
    $count = 0
    foreach ($file in Get-ChildItem -LiteralPath $SourceDirectory -Filter '*.dll' -File -ErrorAction SilentlyContinue) {
        Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $DestinationDirectory $file.Name) -Force
        $count++
    }
    return $count
}

function Assert-PublishedFile {
    param([Parameter(Mandatory = $true)][string]$RelativePath)
    $path = Join-Path $output $RelativePath
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Publish output is incomplete. Missing: $RelativePath" }
}

Assert-File $project
Assert-File $buildScript
foreach ($name in @('OcctNet.dll','OcctNet.Wpf.dll','bridge-contract.json','bridge-manifest.json')) {
    Assert-File (Join-Path $bridgeSdk $name)
}
Assert-File (Join-Path $bridgeRuntime 'OcctNative.dll')
Assert-SafeOutputPath $output

if ([string]::IsNullOrWhiteSpace($OcctRoot)) { $OcctRoot = $env:CASROOT }
if ([string]::IsNullOrWhiteSpace($OcctRoot)) { $OcctRoot = 'D:\tools\occt-vc144-64' }
$OcctRoot = [System.IO.Path]::GetFullPath($OcctRoot)
$occtBin = Find-OcctBin $OcctRoot
if ([string]::IsNullOrWhiteSpace($occtBin)) {
    throw "OCCT 7.9 runtime was not found below '$OcctRoot'. Pass -OcctRoot or set OCCT_ROOT/CASROOT."
}

$selfContainedValue = if ($FrameworkDependent) { 'false' } else { 'true' }

Write-Host '[publish] Building projects...' -ForegroundColor Cyan
& $buildScript -Configuration $Configuration
if (-not $?) { throw 'Project build failed.' }

if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
New-Item -ItemType Directory -Path $output -Force | Out-Null

Write-Host "[publish] Configuration:  $Configuration"
Write-Host "[publish] Runtime:        $RuntimeIdentifier"
Write-Host "[publish] Self-contained: $selfContainedValue"
Write-Host "[publish] Bridge SDK:     $bridgeSdk"
Write-Host "[publish] Bridge runtime: $bridgeRuntime"
Write-Host "[publish] OCCT root:      $OcctRoot"
Write-Host "[publish] Output:         $output"

$publishArguments = @(
    'publish', $project,
    '-c', $Configuration,
    '-r', $RuntimeIdentifier,
    '-p:Platform=x64',
    '--self-contained', $selfContainedValue,
    '-o', $output,
    '--nologo'
)
& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

New-Item -ItemType Directory -Path $runtimeOutput -Force | Out-Null
$rootNative = Join-Path $output 'OcctNative.dll'
if (Test-Path -LiteralPath $rootNative -PathType Leaf) { Remove-Item -LiteralPath $rootNative -Force }
Copy-Item -LiteralPath (Join-Path $bridgeRuntime 'OcctNative.dll') -Destination (Join-Path $runtimeOutput 'OcctNative.dll') -Force
Copy-Item -LiteralPath (Join-Path $bridgeSdk 'bridge-contract.json') -Destination (Join-Path $output 'bridge-contract.json') -Force
Copy-Item -LiteralPath (Join-Path $bridgeSdk 'bridge-manifest.json') -Destination (Join-Path $output 'bridge-manifest.json') -Force

$copiedRuntimeDlls = Copy-NativeRuntime -SourceDirectory $occtBin -DestinationDirectory $runtimeOutput
$thirdPartyRoot = Join-Path $OcctRoot '3rdparty-vc14-64'
if (Test-Path -LiteralPath $thirdPartyRoot -PathType Container) {
    foreach ($component in Get-ChildItem -LiteralPath $thirdPartyRoot -Directory -ErrorAction SilentlyContinue) {
        foreach ($relative in @('bin\x64', 'bin\win64', 'bin')) {
            $copiedRuntimeDlls += Copy-NativeRuntime -SourceDirectory (Join-Path $component.FullName $relative) -DestinationDirectory $runtimeOutput
        }
    }
}

foreach ($required in @(
    'ModelScript.exe', 'ModelScript.dll', 'ModelScript.deps.json', 'ModelScript.runtimeconfig.json',
    'ModelScript.Editor.dll', 'ModelScript.Core.dll', 'ModelScript.Occt.dll', 'ModelScript.Graphics.dll',
    'ModelScript.ExpressionEngine.dll', 'OcctNet.dll', 'OcctNet.Wpf.dll',
    'bridge-contract.json', 'bridge-manifest.json', 'runtime\OcctNative.dll', 'runtime\TKernel.dll'
)) { Assert-PublishedFile $required }

if ($selfContainedValue -eq 'true') {
    foreach ($required in @('hostfxr.dll', 'hostpolicy.dll', 'coreclr.dll', 'System.Private.CoreLib.dll')) { Assert-PublishedFile $required }
}

$samples = Join-Path $output 'Samples'
if (-not (Test-Path -LiteralPath $samples -PathType Container)) { throw 'Publish output is incomplete. Samples directory is missing.' }
$sampleCount = @(Get-ChildItem -LiteralPath $samples -Filter '*.json' -Recurse -File -ErrorAction SilentlyContinue).Count
if ($sampleCount -eq 0) { throw 'Publish output is incomplete. No sample JSON files were published.' }

$runtimeDllCount = @(Get-ChildItem -LiteralPath $runtimeOutput -Filter '*.dll' -File -ErrorAction SilentlyContinue).Count
if ($runtimeDllCount -lt 10) { throw "Publish runtime directory contains unexpectedly few native DLLs: $runtimeDllCount" }

if (-not $NoArchive) {
    if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive -Force }
    Write-Host '[publish] Creating ZIP package...' -ForegroundColor Cyan
    Compress-Archive -Path (Join-Path $output '*') -DestinationPath $archive -CompressionLevel Optimal -Force
    Assert-File $archive
}

Write-Host "[publish] Runtime files copied: $copiedRuntimeDlls"
Write-Host "[publish] Native runtime:       $runtimeDllCount DLLs"
Write-Host "[publish] Samples:              $sampleCount"
Write-Host "[publish] Output:               $output"
if (-not $NoArchive) { Write-Host "[publish] Archive:              $archive" }
Write-Host '[publish] Completed.' -ForegroundColor Green
