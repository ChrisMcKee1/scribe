# Runtime model payload shared by the downloader and release preflight.
# Each file is fetched from an address whose content upstream cannot replace: a Hugging Face repository at a fixed commit. The VAD is
# the exception, a GitHub release asset. Parakeet Unified was one too until upstream replaced the archive on 2026-12-25
# with a re-exported encoder, which failed its check and stopped every build that had no cached copy.
$ScribeRuntimeModelManifest = @(
    [pscustomobject]@{ Path = 'encoder.int8.onnx'; Size = 653312951; Sha256 = '11c856ea0e80397aeff33bdb14ff80e7adf67d331da1797626a9c57b16aa1250' }
    [pscustomobject]@{ Path = 'decoder.int8.onnx'; Size = 11845274;  Sha256 = '1fab98fe6c12aded87d2da66272cc9e148d0a0044ce3850a12fe56302ec4a922' }
    [pscustomobject]@{ Path = 'joiner.int8.onnx';  Size = 6355277;   Sha256 = '8a71aaccfdba3d451775507a889afd2257d2e754463fd81095a8c8f290f924c2' }
    [pscustomobject]@{ Path = 'tokens.txt';        Size = 93939;     Sha256 = 'd58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d' }
    [pscustomobject]@{ Path = 'silero_vad_v5.onnx'; Size = 2313101; Sha256 = '6b99cbfd39246b6706f98ec13c7c50c6b299181f2474fa05cbc8046acc274396' }
    # Parakeet Unified (English), TranscriptionModelCatalog.ParakeetUnifiedEnglishId, under the NVIDIA Open Model License.
    [pscustomobject]@{ Path = 'parakeet-unified-en-0.6b-int8/encoder.int8.onnx'; Size = 654040552; Sha256 = '6716910b7a0833997fec7a410494c995d70124001a0e9b66d6370d6aced577e0' }
    [pscustomobject]@{ Path = 'parakeet-unified-en-0.6b-int8/decoder.int8.onnx'; Size = 7257753;   Sha256 = 'a5e223392c90e75f8144cdb5eb95af7625db389e39edef2bd1a9c872b3298fe6' }
    [pscustomobject]@{ Path = 'parakeet-unified-en-0.6b-int8/joiner.int8.onnx';  Size = 1735860;   Sha256 = '869f43f7d24595c55581ad3bf249a935fb8a71389fbdaa7504b9f46f93140f8a' }
    [pscustomobject]@{ Path = 'parakeet-unified-en-0.6b-int8/tokens.txt';        Size = 8952;      Sha256 = 'dc0b4584ab2e4ddbf888425c076c61b736e7356a015250db7d307e6f1a8188ff' }
)

# Files that must ship with a model's weights. The NVIDIA Open Model License (section 3.1) requires every copy of the
# model to carry the agreement and a Notice text file, and CC-BY-4.0 asks for the attribution that Parakeet Ultra's
# notice gives; the app project copies them from src/Scribe.App/ModelLicenses.
$ScribeModelLicenseManifest = @(
    'PARAKEET-ULTRA-NOTICE.txt'
    'parakeet-unified-en-0.6b-int8/NVIDIA-Open-Model-License.pdf'
    'parakeet-unified-en-0.6b-int8/NOTICE.txt'
)

function Test-ScribeRuntimeModels {
    param(
        [Parameter(Mandatory)] [string]$ModelsDir,
        [switch]$VerifyHashes,
        # Set for a published payload, which must carry each model's license files as well as its weights.
        [switch]$RequireLicenses
    )

    $errors = @()
    foreach ($item in $ScribeRuntimeModelManifest) {
        $path = Join-Path $ModelsDir $item.Path
        if (-not (Test-Path $path -PathType Leaf)) {
            $errors += "Missing runtime model: $path"
            continue
        }

        $length = (Get-Item $path).Length
        if ($length -ne $item.Size) {
            $errors += "Wrong size for $($item.Path): got $length, expected $($item.Size)"
            continue
        }

        if ($VerifyHashes -and $item.Sha256) {
            $actual = (Get-FileHash $path -Algorithm SHA256).Hash
            if ($actual -ne $item.Sha256.ToUpperInvariant()) {
                $errors += "SHA-256 mismatch for $($item.Path)"
            }
        }
    }

    if ($RequireLicenses) {
        foreach ($license in $ScribeModelLicenseManifest) {
            $path = Join-Path $ModelsDir $license
            if (-not (Test-Path $path -PathType Leaf) -or (Get-Item $path).Length -eq 0) {
                $errors += "Missing model license file: $path"
            }
        }
    }

    if ($errors.Count -gt 0) {
        throw ($errors -join [Environment]::NewLine)
    }
}
