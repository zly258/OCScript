param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Language = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = $PSScriptRoot
$exe = Join-Path $root "ModelScript.App\bin\x64\$Configuration\net10.0-windows7.0\ModelScript.exe"
if (-not (Test-Path -LiteralPath $exe)) {
    throw "Application was not built: $exe. Run .\build.ps1 first."
}

$args = @()
if (-not [string]::IsNullOrWhiteSpace($Language)) { $args += "-lang:$Language" }
& $exe @args
