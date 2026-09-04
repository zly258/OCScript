param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [ValidateSet('win-x64')]
    [string]$RuntimeIdentifier = 'win-x64',
    [string]$OutputPath = '',
    [switch]$FrameworkDependent,
    [string]$BridgeBranch = 'main',
    [string]$OcctRoot = '',
    [string]$OcctBin = '',
    [switch]$Sync,
    [switch]$NoArchive
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = [System.IO.Path]::GetFullPath($PSScriptRoot)
$project = Join-Path $root 'ModelScript.App\ModelScript.App.csproj'
$buildScript = Join-Path $root 'build.ps1'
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
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Required file was not found: $Path"
    }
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

function Assert-PublishedFile {
    param([Parameter(Mandatory = $true)][string]$RelativePath)
    $path = Join-Path $output $RelativePath
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Publish output is incomplete. Missing: $RelativePath"
    }
}

Assert-File $project
Assert-File $buildScript
Assert-SafeOutputPath $output

$selfContainedValue = if ($FrameworkDependent) { 'false' } else { 'true' }

Write-Host '[publish] Building projects...' -ForegroundColor Cyan
$buildParameters = @{ Target = 'build'; Configuration = $Configuration }
$buildParameters.BridgeBranch = $BridgeBranch
if (-not [string]::IsNullOrWhiteSpace($OcctRoot)) { $buildParameters.OcctRoot = $OcctRoot }
if (-not [string]::IsNullOrWhiteSpace($OcctBin)) { $buildParameters.OcctBin = $OcctBin }
if ($Sync) { $buildParameters.Sync = $true }
& $buildScript @buildParameters
if (-not $?) { throw 'Project build failed.' }

if (Test-Path -LiteralPath $output) {
    Remove-Item -LiteralPath $output -Recurse -Force
}
New-Item -ItemType Directory -Path $output -Force | Out-Null

Write-Host "[publish] Configuration:  $Configuration"
Write-Host "[publish] Runtime:        $RuntimeIdentifier"
Write-Host "[publish] Self-contained: $selfContainedValue"
Write-Host "[publish] Output:         $output"

$publishArguments = @(
    'publish',
    $project,
    '-c', $Configuration,
    '-r', $RuntimeIdentifier,
    '-p:Platform=x64',
    '--self-contained', $selfContainedValue,
    '-o', $output
)
& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

foreach ($required in @(
    'ModelScript.exe',
    'ModelScript.dll',
    'ModelScript.deps.json',
    'ModelScript.runtimeconfig.json',
    'ModelScript.Editor.dll',
    'ModelScript.Core.dll',
    'ModelScript.Occt.dll',
    'ModelScript.Graphics.dll',
    'ModelScript.ExpressionEngine.dll',
    'OcctNet.dll',
    'OcctNet.Wpf.dll'
)) {
    Assert-PublishedFile $required
}

foreach ($required in @('runtime\OcctNative.dll', 'runtime\TKernel.dll')) {
    Assert-PublishedFile $required
}

if ($selfContainedValue -eq 'true') {
    foreach ($required in @('hostfxr.dll', 'hostpolicy.dll', 'coreclr.dll', 'System.Private.CoreLib.dll')) {
        Assert-PublishedFile $required
    }
}

$samples = Join-Path $output 'Samples'
if (-not (Test-Path -LiteralPath $samples -PathType Container)) {
    throw 'Publish output is incomplete. Samples directory is missing.'
}
$sampleCount = @(Get-ChildItem -LiteralPath $samples -Filter '*.json' -Recurse -File -ErrorAction SilentlyContinue).Count
if ($sampleCount -eq 0) {
    throw 'Publish output is incomplete. No sample JSON files were published.'
}

$runtimeDllCount = @(Get-ChildItem -LiteralPath $runtimeOutput -Filter '*.dll' -File -ErrorAction SilentlyContinue).Count
if ($runtimeDllCount -lt 10) {
    throw "Publish runtime directory contains unexpectedly few native DLLs: $runtimeDllCount"
}


if (-not $NoArchive) {
    if (Test-Path -LiteralPath $archive) {
        Remove-Item -LiteralPath $archive -Force
    }
    Write-Host '[publish] Creating ZIP package...' -ForegroundColor Cyan
    Compress-Archive -Path (Join-Path $output '*') -DestinationPath $archive -CompressionLevel Optimal -Force
    Assert-File $archive
}

Write-Host "[publish] Files:          $(@(Get-ChildItem -LiteralPath $output -Recurse -File).Count)"
Write-Host "[publish] Native runtime: $runtimeDllCount DLLs"
Write-Host "[publish] Samples:        $sampleCount"
Write-Host "[publish] Output:         $output"
if (-not $NoArchive) {
    Write-Host "[publish] Archive:        $archive"
}
Write-Host '[publish] Completed.' -ForegroundColor Green
