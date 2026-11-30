param(
    [string]$Runtime = 'win-x64',
    [switch]$FrameworkDependent,
    [switch]$Compress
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
    '-p:IncludeNativeLibrariesForSelfExtract=true'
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

Write-Host "Published: $(Join-Path $output 'SoliloClock.exe')"
