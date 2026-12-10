#requires -Version 5.1
<#
.SYNOPSIS
Smoke test of a built app folder: theme previews, opening the keyboard under the cursor, a screenshot and quitting.
Writes report.txt, PNGs and the app home (settings, log) to -Out and exits 1 if any check fails.

.DESCRIPTION
Runs inside Windows Sandbox (scripts/sandbox-test.ps1) and in CI on a runner whose .NET install has been removed,
to prove the self-contained build needs nothing on the machine.
#>
param(
    [Parameter(Mandatory)][string]$App,
    [Parameter(Mandatory)][string]$Out
)

$ErrorActionPreference = 'Continue'
$exe = Join-Path (Resolve-Path $App) 'RadialKeys.exe'
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$env:RADIALKEYS_HOME = Join-Path $Out 'home'
$log = Join-Path $env:RADIALKEYS_HOME 'logs\radialkeys.log'

$report = [System.Collections.Generic.List[string]]::new()
$failed = [System.Collections.Generic.List[string]]::new()
function Check([string]$name, [bool]$ok) {
    $report.Add("${name}: $(if ($ok) { 'ok' } else { 'FAILED' })")
    if (-not $ok) { $failed.Add($name) }
}
function Wait-Until([scriptblock]$condition, [int]$seconds) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while (-not (& $condition)) {
        if ((Get-Date) -gt $deadline) { return $false }
        Start-Sleep -Milliseconds 250
    }
    return $true
}

$report.Add("dotnet on PATH: $([bool](Get-Command dotnet -ErrorAction SilentlyContinue))")
$report.Add("Program Files\dotnet exists: $(Test-Path "$env:ProgramFiles\dotnet")")

# A GUI executable returns at once; piping it makes PowerShell wait for the exit code.
foreach ($theme in 'default', 'high-contrast') {
    foreach ($lang in 'en', 'es') {
        $png = Join-Path $Out "$theme-$lang.png"
        & $exe --preview $theme $png $lang | Out-Null
        Check "preview $theme $lang" ($LASTEXITCODE -eq 0 -and (Test-Path $png))
    }
}
$png = Join-Path $Out 'stick-en.png'
& $exe --preview default $png en stick | Out-Null
Check 'preview stick' ($LASTEXITCODE -eq 0 -and (Test-Path $png))

Start-Process $exe
Check 'starts' (Wait-Until { Test-Path $log } 30)

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
[System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(($bounds.Width / 2), ($bounds.Height / 2))
& $exe --open | Out-Null
Check 'opens' (Wait-Until { Select-String -Path $log -Pattern 'Open at' -Quiet } 15)
Start-Sleep 1
$bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
[System.Drawing.Graphics]::FromImage($bmp).CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$bmp.Save((Join-Path $Out 'open.png'))
$report.Add("screen: $($bounds.Width)x$($bounds.Height)")

& $exe --close | Out-Null
& $exe --quit | Out-Null
Check 'quits' (Wait-Until { -not (Get-Process RadialKeys -ErrorAction SilentlyContinue) } 15)
Check 'no errors in log' (-not (Select-String -Path $log -Pattern ' ERROR ' -Quiet))

$report | Set-Content (Join-Path $Out 'report.txt')
$report
if ($failed.Count) { Write-Error "Smoke test failed: $($failed -join ', ')"; exit 1 }
