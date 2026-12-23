param(
    [Parameter(Mandatory=$true)][string]$PfxPath,
    [Parameter(Mandatory=$true)][string]$Password,
    [string]$ExePath = "",
    [string]$TimestampUrl = "http://timestamp.digicert.com"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $ExePath) { $ExePath = Join-Path $root "build\MarchenForestTrainer.exe" }
if (-not (Test-Path -LiteralPath $ExePath)) { throw "EXE not found: $ExePath" }
if (-not (Test-Path -LiteralPath $PfxPath)) { throw "PFX not found: $PfxPath" }
$sec = ConvertTo-SecureString $Password -AsPlainText -Force
$cert = Get-PfxCertificate -FilePath $PfxPath -Password $sec
$result = Set-AuthenticodeSignature -FilePath $ExePath -Certificate $cert -TimestampServer $TimestampUrl
if ($result.Status -ne "Valid") { throw "Sign failed: $($result.Status) $($result.StatusMessage)" }
Write-Host "Signed OK: $ExePath"
