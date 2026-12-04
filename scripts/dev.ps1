#requires -Version 5.1
<#
.SYNOPSIS
Builds the solution and optionally runs the tests. The build stops the running app, links and reloads
the Logi plugin, and the plugin starts the freshly built app again.
#>
param(
    [switch]$Test,
    [string]$Dotnet = $(if ($env:DOTNET_EXE) { $env:DOTNET_EXE } else { 'dotnet' })
)

$ErrorActionPreference = 'Stop'
$solution = Join-Path (Split-Path $PSScriptRoot -Parent) 'RadialKeys.slnx'

& $Dotnet build $solution -nologo -v q
if ($LASTEXITCODE) { exit $LASTEXITCODE }

if ($Test) {
    & $Dotnet test $solution --no-build -nologo -v q
    exit $LASTEXITCODE
}
