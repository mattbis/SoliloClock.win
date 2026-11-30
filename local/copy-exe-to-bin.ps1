param(
    [string]$Source = "$PSScriptRoot/../artifacts/win-x64/SoliloClock.exe",
    [string]$Destination = 'C:\usr\bin'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$source = (Resolve-Path $Source).Path
$target = Join-Path $Destination 'SoliloClock.exe'

Write-Host "Copying $source to $target ..."

# Windows locks a running executable, so close the test instance first.
$running = Get-Process -Name 'SoliloClock' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "Stopping the running SoliloClock instance (PID $($running.Id -join ', ')) ..."
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 5 -ErrorAction SilentlyContinue
}

New-Item -ItemType Directory -Path $Destination -Force | Out-Null
Copy-Item -LiteralPath $source -Destination $target -Force

Write-Host "Copied: $target"
