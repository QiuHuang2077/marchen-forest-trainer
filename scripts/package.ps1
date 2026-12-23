param(
    [string]$Version = "v1.0.0",
    [string]$ExePath = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $ExePath) { $ExePath = Join-Path $root "build\MarchenForestTrainer.exe" }
if (-not (Test-Path -LiteralPath $ExePath)) { throw "EXE not found: $ExePath" }

$releaseDir = Join-Path $root "release"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
$stage = Join-Path $releaseDir "stage_$Version"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

Copy-Item -LiteralPath $ExePath -Destination (Join-Path $stage "MarchenForestTrainer.exe")
foreach ($name in @("README.md", "README.zh-TW.md", "README.en.md", "README.ja.md", "README.ko.md", "LICENSE", "THIRD_PARTY_NOTICES.md")) {
    Copy-Item -LiteralPath (Join-Path $root $name) -Destination (Join-Path $stage $name)
}
$zip = Join-Path $releaseDir ("MarchenForestTrainer-" + $Version + "-win64.zip")
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip -CompressionLevel Optimal
Remove-Item -LiteralPath $stage -Recurse -Force
Write-Host "Package OK: $zip"
