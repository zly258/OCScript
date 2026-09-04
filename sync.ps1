param(
    [string]$BridgeBranch = 'main',
    [string]$OcctRoot = '',
    [string]$OcctBin = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$syncBridge = Join-Path $root 'tools\sync-bridge.ps1'
$syncRuntime = Join-Path $root 'tools\sync-runtime.ps1'
$bridgeSdk = Join-Path $root 'external\OcctCSharpBridge\win-x64'
$runtime = Join-Path $root 'external\OcctRuntime\win-x64'

function Assert-File {
    param([Parameter(Mandatory = $true)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Required file was not found: $Path"
    }
}

Assert-File $syncBridge
Assert-File $syncRuntime

Write-Host "[sync] Updating OcctCSharpBridge origin/$BridgeBranch..." -ForegroundColor Cyan
$bridgeParameters = @{
    SourceBranch = $BridgeBranch
    ForceRebuild = $true
}
if (-not [string]::IsNullOrWhiteSpace($OcctRoot)) {
    $bridgeParameters.OcctRoot = $OcctRoot
}
& $syncBridge @bridgeParameters
if (-not $?) {
    throw 'Bridge synchronization failed.'
}

Write-Host '[sync] Synchronizing OCCT native runtime...' -ForegroundColor Cyan
$runtimeParameters = @{}
if (-not [string]::IsNullOrWhiteSpace($OcctRoot)) {
    $runtimeParameters.OcctRoot = $OcctRoot
}
if (-not [string]::IsNullOrWhiteSpace($OcctBin)) {
    $runtimeParameters.OcctBin = $OcctBin
}
& $syncRuntime @runtimeParameters
if (-not $?) {
    throw 'OCCT runtime synchronization failed.'
}

$contractPath = Join-Path $bridgeSdk 'bridge-contract.json'
$manifestPath = Join-Path $bridgeSdk 'bridge-manifest.json'
Assert-File $contractPath
Assert-File $manifestPath
Assert-File (Join-Path $runtime 'TKernel.dll')

$contract = Get-Content -LiteralPath $contractPath -Raw -Encoding UTF8 | ConvertFrom-Json
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$runtimeCount = @(Get-ChildItem -LiteralPath $runtime -Filter '*.dll' -File -ErrorAction SilentlyContinue).Count

Write-Host "[sync] Bridge:        $($contract.bridgeVersion) / ABI $($contract.nativeAbi.current)"
Write-Host "[sync] Bridge source: $($manifest.sourceCommit)"
Write-Host "[sync] Bridge SDK:    $bridgeSdk"
Write-Host "[sync] OCCT Runtime:  $runtime ($runtimeCount DLLs)"
Write-Host '[sync] Completed.' -ForegroundColor Green
