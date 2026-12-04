#requires -Version 5.1
<#
.SYNOPSIS
Stops the running app, builds the solution (which links and reloads the Logi plugin) and optionally runs the tests.
The Logi plugin starts the freshly built app again within a few seconds.
#>
param(
    [switch]$Test,
    [string]$Dotnet = $(if ($env:DOTNET_EXE) { $env:DOTNET_EXE } else { 'dotnet' })
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\plugin\Debug\bin\app\RadialKeys.exe'

$running = Get-Process RadialKeys -ErrorAction SilentlyContinue
if ($running) {
    if (Test-Path $exe) { & $exe --quit }
    $running | Wait-Process -Timeout 5 -ErrorAction SilentlyContinue
    Get-Process RadialKeys -ErrorAction SilentlyContinue | Stop-Process -Force
}

& $Dotnet build (Join-Path $root 'RadialKeys.slnx') -nologo -v q
if ($LASTEXITCODE) { exit $LASTEXITCODE }

if ($Test) {
    & $Dotnet test (Join-Path $root 'RadialKeys.slnx') --no-build -nologo -v q
    exit $LASTEXITCODE
}
