param(
    [Parameter(Position = 0)]
    [ValidateSet('build', 'test', 'smoke')]
    [string]$Target = 'build',
    [Parameter(Position = 1)]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$BridgeBranch = 'main',
    [string]$OcctRoot = '',
    [string]$OcctBin = '',
    [switch]$Sync
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$project = Join-Path $root 'ModelScript.App\ModelScript.App.csproj'
$mcpProject = Join-Path $root 'ModelScript.Mcp\ModelScript.Mcp.csproj'
$testProject = Join-Path $root 'tests\ModelScript.Tests\ModelScript.Tests.csproj'
$smokeProject = Join-Path $root 'tests\ModelScript.Smoke\ModelScript.Smoke.csproj'
$bridgeSdk = Join-Path $root 'external\OcctCSharpBridge\win-x64'
$runtime = Join-Path $root 'external\OcctRuntime\win-x64'
$syncScript = Join-Path $root 'sync.ps1'
$requiredBridgeFiles = @('OcctNative.dll','OcctNet.dll','OcctNet.Wpf.dll','bridge-contract.json','bridge-manifest.json')

function Assert-DotNet10 {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($null -eq $command) { throw 'dotnet was not found. Install a stable .NET 10 SDK.' }
    Push-Location $root
    try { $versionOutput = @(& $command.Source --version 2>&1); $exitCode = $LASTEXITCODE }
    finally { Pop-Location }
    $versionText = if ($versionOutput.Count -gt 0) { ([string]$versionOutput[0]).Trim() } else { '' }
    if ($exitCode -ne 0) { throw "dotnet --version failed with exit code $exitCode`: $($versionOutput -join [Environment]::NewLine)" }
    try { $version = [version]$versionText } catch { throw "Unable to parse the resolved .NET SDK version '$versionText'." }
    if ($version.Major -ne 10) { throw "ModelScript requires a stable .NET 10 SDK. Resolved SDK: $versionText" }
    return $versionText
}

function Assert-File { param([Parameter(Mandatory = $true)][string]$Path) if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Required file was not found: $Path" } }
function Test-DependenciesReady { foreach ($name in $requiredBridgeFiles) { if (-not (Test-Path -LiteralPath (Join-Path $bridgeSdk $name) -PathType Leaf)) { return $false } }; return Test-Path -LiteralPath (Join-Path $runtime 'TKernel.dll') -PathType Leaf }

Assert-File $syncScript; Assert-File $project; Assert-File $mcpProject; Assert-File $testProject; Assert-File $smokeProject

$resolvedSdk = Assert-DotNet10
if ($Sync -or -not (Test-DependenciesReady)) {
    Write-Host "[build] Synchronizing OcctCSharpBridge origin/$BridgeBranch..." -ForegroundColor Cyan
    $syncParameters = @{ BridgeBranch = $BridgeBranch }
    if (-not [string]::IsNullOrWhiteSpace($OcctRoot)) { $syncParameters.OcctRoot = $OcctRoot }
    if (-not [string]::IsNullOrWhiteSpace($OcctBin)) { $syncParameters.OcctBin = $OcctBin }
    & $syncScript @syncParameters
    if (-not $?) { throw 'Dependency synchronization failed.' }
}
else {
    Write-Host '[build] Using synchronized external dependencies.' -ForegroundColor DarkGray
    Write-Host '[build] Run .\sync.ps1 or .\build.ps1 -Sync to rebuild the selected Bridge branch Binary SDK.' -ForegroundColor DarkGray
}

foreach ($name in $requiredBridgeFiles) { Assert-File (Join-Path $bridgeSdk $name) }
Assert-File (Join-Path $runtime 'TKernel.dll')

$bridgeContract = Get-Content -LiteralPath (Join-Path $bridgeSdk 'bridge-contract.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$bridgeManifest = Get-Content -LiteralPath (Join-Path $bridgeSdk 'bridge-manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
Write-Host "[build] Target:        $Target"
Write-Host "[build] Configuration: $Configuration"
Write-Host "[build] Project:       $project"
Write-Host "[build] MCP Project:   $mcpProject"
Write-Host "[build] Unit Tests:    $testProject"
Write-Host "[build] Native Smoke:  $smokeProject"
Write-Host "[build] .NET SDK:      $resolvedSdk"
Write-Host "[build] Bridge:        $($bridgeContract.bridgeVersion) / ABI $($bridgeContract.nativeAbi.current)"
Write-Host "[build] Bridge source: $($bridgeManifest.sourceCommit)"
Write-Host "[build] Bridge SDK:    $bridgeSdk"
$runtimeCount = @(Get-ChildItem -LiteralPath $runtime -Filter '*.dll' -File -ErrorAction SilentlyContinue).Count
Write-Host "[build] OCCT Runtime:  $runtime ($runtimeCount DLLs)"

dotnet build $project -c $Configuration -p:Platform=x64 --no-incremental
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed with exit code $LASTEXITCODE." }
dotnet build $mcpProject -c $Configuration -p:Platform=x64 --no-incremental
if ($LASTEXITCODE -ne 0) { throw "dotnet build MCP failed with exit code $LASTEXITCODE." }

if ($Target -eq 'test') {
    Write-Host '[test] Running ModelScript tests...' -ForegroundColor Cyan
    dotnet test --project $testProject -c $Configuration -p:Platform=x64 --minimum-expected-tests 1
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE." }
}
elseif ($Target -eq 'smoke') {
    Write-Host '[smoke] Building minimal native consumer...' -ForegroundColor Cyan
    dotnet build $smokeProject -c $Configuration -p:Platform=x64 --no-incremental
    if ($LASTEXITCODE -ne 0) { throw "Smoke build failed with exit code $LASTEXITCODE." }

    Write-Host '[smoke] Running minimal native consumer...' -ForegroundColor Cyan
    dotnet run --project $smokeProject -c $Configuration -p:Platform=x64 --no-build
    if ($LASTEXITCODE -ne 0) { throw "Native smoke failed with exit code $LASTEXITCODE." }
}

$output = Join-Path $root "ModelScript.App\bin\x64\$Configuration\net10.0-windows7.0"
$mcpOutput = Join-Path $root "ModelScript.Mcp\bin\x64\$Configuration\net10.0-windows7.0"
$exe = Join-Path $output 'ModelScript.exe'
$mcpExe = Join-Path $mcpOutput 'ModelScript.Mcp.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Built executable was not found: $exe" }
if (-not (Test-Path -LiteralPath $mcpExe -PathType Leaf)) { throw "Built MCP executable was not found: $mcpExe" }
Write-Host "[build] Output:        $output"
Write-Host "[build] MCP Output:    $mcpOutput"
Write-Host '[build] Completed.' -ForegroundColor Green
