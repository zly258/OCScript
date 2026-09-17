param(
    [Parameter(Position = 0)]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$Clean,
    [string]$BridgeSdk = $env:OCCTCSHARPBRIDGE_SDK
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$project = Join-Path $root 'ModelScript.App\ModelScript.App.csproj'
$mcpProject = Join-Path $root 'ModelScript.Mcp\ModelScript.Mcp.csproj'
$defaultBridgeSdk = Join-Path $env:ProgramFiles 'OcctCSharpBridge\SDK\3.0\win-x64'
$bridgeSdkRoot = if ([string]::IsNullOrWhiteSpace($BridgeSdk)) { $defaultBridgeSdk } else { [System.IO.Path]::GetFullPath($BridgeSdk) }
$requiredBridgeFiles = @('OcctNative.dll','OcctNet.dll','OcctNet.Wpf.dll','bridge-contract.json','bridge-manifest.json')

function Assert-File {
    param([Parameter(Mandatory = $true)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Required file was not found: $Path"
    }
}

function Assert-DotNet10 {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($null -eq $command) { throw 'dotnet was not found. Install a stable .NET 10 SDK.' }

    Push-Location $root
    try {
        $versionOutput = @(& $command.Source --version 2>&1)
        $exitCode = $LASTEXITCODE
    }
    finally { Pop-Location }

    $versionText = if ($versionOutput.Count -gt 0) { ([string]$versionOutput[0]).Trim() } else { '' }
    if ($exitCode -ne 0) { throw "dotnet --version failed with exit code $exitCode`: $($versionOutput -join [Environment]::NewLine)" }
    try { $version = [version]$versionText }
    catch { throw "Unable to parse the resolved .NET SDK version '$versionText'." }
    if ($version.Major -ne 10) { throw "ModelScript requires a stable .NET 10 SDK. Resolved SDK: $versionText" }
    return $versionText
}

Assert-File $project
Assert-File $mcpProject
foreach ($name in $requiredBridgeFiles) { Assert-File (Join-Path $bridgeSdkRoot $name) }

$resolvedSdk = Assert-DotNet10
$bridgeContract = Get-Content -LiteralPath (Join-Path $bridgeSdkRoot 'bridge-contract.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$bridgeManifest = Get-Content -LiteralPath (Join-Path $bridgeSdkRoot 'bridge-manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ([int]$bridgeContract.nativeAbi.current -ne 5 -or [string]$bridgeContract.platform -ne 'windows-x64') {
    throw "ModelScript requires the Windows x64 OcctCSharpBridge ABI 5 SDK. Found platform '$($bridgeContract.platform)', ABI '$($bridgeContract.nativeAbi.current)'."
}

$env:OCCTCSHARPBRIDGE_SDK = $bridgeSdkRoot
Write-Host "[build] Configuration: $Configuration"
Write-Host "[build] .NET SDK:      $resolvedSdk"
Write-Host "[build] Bridge SDK:    $bridgeSdkRoot"
Write-Host "[build] Bridge:        $($bridgeContract.bridgeVersion) / ABI $($bridgeContract.nativeAbi.current)"
Write-Host "[build] Bridge source: $($bridgeManifest.sourceCommit)"

if ($Clean) {
    foreach ($directory in @('ModelScript.App','ModelScript.Core','ModelScript.Editor','ModelScript.ExpressionEngine','ModelScript.Graphics','ModelScript.Mcp','ModelScript.Occt')) {
        Remove-Item -LiteralPath (Join-Path $root "$directory\bin") -Recurse -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath (Join-Path $root "$directory\obj") -Recurse -Force -ErrorAction SilentlyContinue
    }
}

$buildArgs = @('-c', $Configuration, '-p:Platform=x64', '--nologo')
dotnet build $project @buildArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed with exit code $LASTEXITCODE." }

dotnet build $mcpProject @buildArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet build MCP failed with exit code $LASTEXITCODE." }

$output = Join-Path $root "ModelScript.App\bin\x64\$Configuration\net10.0-windows7.0"
$mcpOutput = Join-Path $root "ModelScript.Mcp\bin\x64\$Configuration\net10.0-windows7.0"
Assert-File (Join-Path $output 'ModelScript.exe')
Assert-File (Join-Path $output 'OcctNative.dll')
Assert-File (Join-Path $mcpOutput 'ModelScript.Mcp.exe')

Write-Host "[build] Output:        $output"
Write-Host "[build] MCP Output:    $mcpOutput"
Write-Host '[build] Completed.' -ForegroundColor Green
