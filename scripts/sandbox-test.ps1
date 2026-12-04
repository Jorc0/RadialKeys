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

$guest = 'C:\Users\WDAGUtilityAccount\Desktop\radialkeys'
Set-Content "$work\run.ps1" -Encoding UTF8 -Value @'
$ErrorActionPreference = 'Continue'
$base = Split-Path $MyInvocation.MyCommand.Path
$exe = Join-Path $base 'app\RadialKeys.exe'
$out = Join-Path $base 'out'
$env:RADIALKEYS_HOME = Join-Path $env:LOCALAPPDATA 'RadialKeys'
$report = @()
$report += "dotnet on PATH: $([bool](Get-Command dotnet -ErrorAction SilentlyContinue))"
$report += "Program Files\dotnet exists: $(Test-Path "$env:ProgramFiles\dotnet")"
foreach ($t in 'default', 'high-contrast') {
    foreach ($lang in 'en', 'es') {
        & $exe --preview $t (Join-Path $out "$t-$lang.png") $lang | Out-Null
        $report += "preview $t $lang exit $LASTEXITCODE"
    }
}
& $exe --preview default (Join-Path $out 'stick-en.png') en stick | Out-Null
Start-Process $exe
Start-Sleep 6
$report += "running: $([bool](Get-Process RadialKeys -ErrorAction SilentlyContinue))"
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(400, 400)
& $exe --open
Start-Sleep 2
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
[System.Drawing.Graphics]::FromImage($bmp).CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$bmp.Save((Join-Path $out 'open.png'))
$report += "screen: $($bounds.Width)x$($bounds.Height)"
& $exe --close
Start-Sleep 1
& $exe --quit
Start-Sleep 2
$report += "stopped: $(-not (Get-Process RadialKeys -ErrorAction SilentlyContinue))"
Copy-Item (Join-Path $env:RADIALKEYS_HOME 'logs\radialkeys.log') $out -ErrorAction SilentlyContinue
Copy-Item (Join-Path $env:RADIALKEYS_HOME 'settings.json') $out -ErrorAction SilentlyContinue
$report | Set-Content (Join-Path $out 'report.txt')
'done' | Set-Content (Join-Path $out 'done.txt')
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
