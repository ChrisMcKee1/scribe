#requires -Version 5.1
<#
.SYNOPSIS
    Downloads the Scribe speech models into src/Scribe.App/models (gitignored).

.DESCRIPTION
    Fetches the offline ASR model (Moondream's Parakeet Ultra 0.6B, int8) from HuggingFace, the
    English-only Parakeet Unified 0.6B (int8) and the Silero VAD v5 model from the sherpa-onnx
    GitHub release. Parakeet Unified goes into its own folder, parakeet-unified-en-0.6b-int8.

    The script is idempotent and resumable:
      * Files already present with the expected size (and SHA-256, where known) are skipped.
      * Partial downloads are kept as <file>.part and resumed via curl's -C - flag.
      * SHA-256 is verified for the large ONNX files; mismatches abort with guidance.

    Total download is about 1.2 GB. Models are written under -ModelsDir
    (default: ../src/Scribe.App/models, copied to the app's output at build time).

.PARAMETER ModelsDir
    Destination directory. Defaults to the app's 'src/Scribe.App/models' folder, where the build
    copies them next to the executable (and into the published installer).

.PARAMETER Force
    Re-download every file even if a valid copy already exists.

.EXAMPLE
    pwsh ./scripts/Download-Models.ps1
#>
[CmdletBinding()]
param(
    [string]$ModelsDir = (Join-Path $PSScriptRoot '..\src\Scribe.App\models'),
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

# Keep the source revision aligned with the manifest's hashes when upstream replaces its main branch.
$AsrBase  = 'https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-ultra-int8/resolve/4b0343cafa24552cee726dedd0c36d7aaf97d87d'
# The repository of the sherpa-onnx maintainer who exported the model, at the commit with the files Scribe has shipped since 0.5.17.
$UnifiedBase = 'https://huggingface.co/csukuangfj2/sherpa-onnx-nemo-parakeet-unified-en-0.6b-int8-non-streaming/resolve/8c3a10fb13408c7a7054f6898958bf1c64a8d6c7'
$UnifiedFolder = 'parakeet-unified-en-0.6b-int8/'
$VadBase  = 'https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models'

. (Join-Path $PSScriptRoot 'Model-Manifest.ps1')

# Manifest: relative path under ModelsDir, source URL, expected size, optional SHA-256.
$Manifest = @(
    $ScribeRuntimeModelManifest | ForEach-Object {
        $url = if ($_.Path -eq 'silero_vad_v5.onnx') { "$VadBase/$($_.Path)" }
            elseif ($_.Path.StartsWith($UnifiedFolder)) { "$UnifiedBase/$($_.Path.Substring($UnifiedFolder.Length))" }
            else { "$AsrBase/$($_.Path)" }
        [pscustomobject]@{ Path = $_.Path; Url = $url; Size = $_.Size; Sha256 = $_.Sha256 }
    }
    # The model card files NVIDIA ships with the model, kept beside it.
    foreach ($document in 'bias.md', 'explainability.md', 'privacy.md', 'safety.md') {
        [pscustomobject]@{ Path = "$UnifiedFolder$document"; Url = "$UnifiedBase/$document"; Size = $null; Sha256 = $null }
    }
    [pscustomobject]@{ Path = 'test_wavs/en.wav';  Url = "$AsrBase/test_wavs/en.wav";  Size = $null;     Sha256 = $null }
    [pscustomobject]@{ Path = 'test_wavs/de.wav';  Url = "$AsrBase/test_wavs/de.wav";  Size = $null;     Sha256 = $null }
    [pscustomobject]@{ Path = 'test_wavs/es.wav';  Url = "$AsrBase/test_wavs/es.wav";  Size = $null;     Sha256 = $null }
    [pscustomobject]@{ Path = 'test_wavs/fr.wav';  Url = "$AsrBase/test_wavs/fr.wav";  Size = $null;     Sha256 = $null }
)

$Curl = Join-Path $env:SystemRoot 'System32\curl.exe'
if (-not (Test-Path $Curl)) { $Curl = 'curl.exe' }   # fall back to PATH

function Test-Existing {
    param([string]$Dest, [Nullable[long]]$Size, [string]$Sha256)
    if (-not (Test-Path $Dest)) { return $false }
    $info = Get-Item $Dest
    if ($null -ne $Size -and $info.Length -ne $Size) { return $false }
    if ($Sha256) {
        $actual = (Get-FileHash $Dest -Algorithm SHA256).Hash
        if ($actual -ne $Sha256.ToUpperInvariant()) { return $false }
    }
    return $true
}

function Get-PartTag {
    param([string]$Url)
    if ($Url -match '/resolve/([0-9a-f]{8})') { $Matches[1] } else { 'asset' }
}

Write-Host "Scribe model downloader" -ForegroundColor Cyan
$resolved = [System.IO.Path]::GetFullPath($ModelsDir)
Write-Host "  Destination : $resolved"
Write-Host "  Files       : $($Manifest.Count)  (about 1.2 GB total)"
Write-Host ""

$downloaded = 0; $skipped = 0
foreach ($item in $Manifest) {
    $dest = Join-Path $resolved $item.Path
    $parent = Split-Path $dest -Parent
    if (-not (Test-Path $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }

    if (-not $Force -and (Test-Existing -Dest $dest -Size $item.Size -Sha256 $item.Sha256)) {
        Write-Host ("  [skip] {0}" -f $item.Path) -ForegroundColor DarkGray
        $skipped++
        continue
    }

    Write-Host ("  [get ] {0}" -f $item.Path) -ForegroundColor Yellow
    # Resumes only its own partial file: a model that replaced another keeps its file names, and resuming onto the old
    # model's file would splice the two together. The commit in the name keeps two versions' partial files apart.
    $part = "$dest.$(Get-PartTag $item.Url).part"
    if ($Force -and (Test-Path $part)) { Remove-Item $part -Force }
    $curlArgs = @('-L', '--fail', '--retry', '5', '--retry-delay', '2', '-C', '-', '-o', $part, $item.Url)
    & $Curl @curlArgs
    if ($LASTEXITCODE -ne 0) { throw "Download failed for $($item.Path) (curl exit $LASTEXITCODE)." }

    if ($null -ne $item.Size) {
        $len = (Get-Item $part).Length
        if ($len -ne $item.Size) { throw "Size mismatch for $($item.Path): got $len, expected $($item.Size). Re-run with -Force." }
    }
    if ($item.Sha256) {
        $actual = (Get-FileHash $part -Algorithm SHA256).Hash
        if ($actual -ne $item.Sha256.ToUpperInvariant()) {
            throw "SHA-256 mismatch for $($item.Path).`n  expected $($item.Sha256)`n  actual   $actual`nRe-run with -Force."
        }
        Write-Host ("         sha256 ok") -ForegroundColor DarkGreen
    }
    Move-Item $part $dest -Force
    $downloaded++
}

Write-Host ""
Write-Host ("Done. {0} downloaded, {1} already present." -f $downloaded, $skipped) -ForegroundColor Green
Write-Host "Models ready under: $resolved"
