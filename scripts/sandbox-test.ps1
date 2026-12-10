#requires -Version 5.1
<#
.SYNOPSIS
Smoke test of the Release build on a clean Windows: runs the self-contained app inside Windows Sandbox (no .NET,
no Logi software) and collects theme previews, a screenshot of the open keyboard and the app log.

.DESCRIPTION
Needs the "Windows Sandbox" optional feature. Build first with scripts/pack.ps1. Results land in artifacts/sandbox.
#>
param([int]$TimeoutSeconds = 240)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$app = Join-Path $root 'bin\plugin\Release\bin\app'
$work = Join-Path $root 'artifacts\sandbox'
$sandbox = Join-Path $env:windir 'System32\WindowsSandbox.exe'

if (-not (Test-Path (Join-Path $app 'RadialKeys.exe'))) { throw "Build the Release package first (scripts/pack.ps1)." }
if (-not (Test-Path $sandbox)) { throw "Windows Sandbox is not enabled." }

Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$work\app", "$work\out" | Out-Null
Copy-Item "$app\*" "$work\app" -Recurse
Copy-Item (Join-Path $PSScriptRoot 'smoke-test.ps1') $work

$guest = 'C:\Users\WDAGUtilityAccount\Desktop\radialkeys'
Set-Content "$work\run.ps1" -Encoding UTF8 -Value @'
$base = Split-Path $MyInvocation.MyCommand.Path
& (Join-Path $base 'smoke-test.ps1') -App (Join-Path $base 'app') -Out (Join-Path $base 'out')
'done' | Set-Content (Join-Path $base 'out\done.txt')
Stop-Computer -Force
'@

Set-Content "$work\RadialKeys.wsb" -Encoding UTF8 -Value @"
<Configuration>
  <Networking>Disable</Networking>
  <MappedFolders>
    <MappedFolder><HostFolder>$work</HostFolder><SandboxFolder>$guest</SandboxFolder><ReadOnly>false</ReadOnly></MappedFolder>
  </MappedFolders>
  <LogonCommand><Command>powershell -NoProfile -ExecutionPolicy Bypass -File $guest\run.ps1</Command></LogonCommand>
</Configuration>
"@

Start-Process $sandbox "$work\RadialKeys.wsb"
$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while (-not (Test-Path "$work\out\done.txt")) {
    if ((Get-Date) -gt $deadline) { throw "Sandbox run did not finish in $TimeoutSeconds s; partial results in $work\out." }
    Start-Sleep 3
}

Get-Content "$work\out\report.txt"
Get-ChildItem "$work\out" | Select-Object Name, Length | Format-Table -AutoSize | Out-String
