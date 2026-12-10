#requires -Version 5.1
<#
.SYNOPSIS
Builds the Release package (self-contained app inside) and writes artifacts/RadialKeys_<major>_<minor>[_<patch>].lplug4,
verified with LogiPluginTool.
#>
param(
    [string]$Dotnet = $(if ($env:DOTNET_EXE) { $env:DOTNET_EXE } else { 'dotnet' }),
    [string]$PluginTool = 'logiplugintool'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

& $Dotnet build (Join-Path $root 'RadialKeys.slnx') -c Release -nologo -v q
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& $Dotnet test (Join-Path $root 'RadialKeys.slnx') -c Release --no-build -nologo -v q
if ($LASTEXITCODE) { exit $LASTEXITCODE }

$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version
$metadata = Join-Path $root 'bin\plugin\Release\metadata\LoupedeckPackage.yaml'
$packaged = Select-String -Path $metadata -Pattern '^version:\s*(\S+)' | ForEach-Object { $_.Matches[0].Groups[1].Value }
if ($packaged -ne $version) { throw "Version mismatch: Directory.Build.props says $version, $metadata says $packaged." }
$parts = $version.Split('.')
$suffix = if ($parts[2] -ne '0') { "$($parts[0])_$($parts[1])_$($parts[2])" } else { "$($parts[0])_$($parts[1])" }
$output = Join-Path $root "artifacts\RadialKeys_$suffix.lplug4"
New-Item -ItemType Directory -Force (Split-Path $output) | Out-Null
Remove-Item $output -ErrorAction SilentlyContinue

& $PluginTool pack (Join-Path $root 'bin\plugin\Release\') $output
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& $PluginTool verify $output
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Write-Host "$output ($([math]::Round((Get-Item $output).Length / 1MB, 1)) MB)"
