param(
    [string]$Runtime = 'win-x64',
    [switch]$FrameworkDependent,
    [switch]$Compress,
    # 0 picks a budget from the shape: 175 MiB self-contained, 90 MiB compressed,
    # 40 MiB framework-dependent. A publish over budget still produces the exe and
    # exits non-zero, so the size stays visible instead of silently creeping.
    [int]$SizeBudgetMb = 0
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/SoliloClock.App/SoliloClock.App.csproj'
$output = Join-Path $root "artifacts/$Runtime"

$arguments = @(
    'publish', $project,
    '-c', 'Release',
    '-r', $Runtime,
    '--self-contained', $(if ($FrameworkDependent) { 'false' } else { 'true' }),
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    # ReadyToRun inflates the download for a startup gain this utility does not need.
    '-p:PublishReadyToRun=false'
)

if ($Compress) {
    # Opt-in for personal/testing builds: packing the assemblies makes the exe much
    # smaller, at the cost of a little first-start unpacking. Release packaging
    # stays uncompressed unless this switch is passed explicitly.
    $arguments += '-p:EnableCompressionInSingleFile=true'
}

$arguments += @('-o', $output)

Write-Host "Publishing SoliloClock to $output ..."
dotnet @arguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$exe = Join-Path $output 'SoliloClock.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    Write-Error "Publish finished without producing $exe"
    exit 1
}

$budget = if ($SizeBudgetMb -gt 0) {
    $SizeBudgetMb
} elseif ($FrameworkDependent) {
    40
} elseif ($Compress) {
    90
} else {
    175
}

$sizeMb = [math]::Round((Get-Item -LiteralPath $exe).Length / 1MB, 1)
$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  SoliloClock.exe" | Set-Content -LiteralPath "$exe.sha256" -Encoding ascii

Write-Host "Published: $exe"
Write-Host "Size:      $sizeMb MiB (budget $budget MiB)"
Write-Host "SHA256:    $hash"

if ($sizeMb -gt $budget) {
    Write-Warning "SoliloClock.exe is $sizeMb MiB, over the $budget MiB budget."
    exit 1
}
