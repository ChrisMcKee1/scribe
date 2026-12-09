namespace Scribe.Core.Transcription;

public enum TranscriptionModelArchitecture
{
    NemoTransducer,
    Moonshine,
    MaiCloud,

    /// <summary>Qwen3-ASR: a convolutional front end, encoder and LLM decoder with a Hugging Face tokenizer folder.</summary>
    Qwen3Asr,
}

public sealed record TranscriptionModel(
    string Id,
    string DisplayName,
    string Description,
    string Languages,
    long DownloadSize,
    TranscriptionModelArchitecture Architecture,
    IReadOnlyList<string> RequiredFiles,
    Uri? DownloadUri = null,
    string? ArchiveSha256 = null,
    string? ArchiveDirectory = null,
    IReadOnlyList<TranscriptionModelFile>? DownloadFiles = null,
    // The folder under a models directory that holds this model when it ships with the app. Null for the default model,
    // which sits at the root of that directory, and for a model that only downloads.
    string? BundledDirectory = null)
{
    public bool IsBundled => !IsCloud && DownloadUri is null && DownloadFiles is null;

    public bool IsCloud => Architecture == TranscriptionModelArchitecture.MaiCloud;
}

public sealed record TranscriptionModelFile(
    string FileName,
    Uri DownloadUri,
    long Size,
    string Sha256);

public static class TranscriptionModelCatalog
{
    public const string DefaultId = "parakeet-tdt-0.6b-v3-int8";
    public const string ParakeetUnifiedEnglishId = "parakeet-unified-en-0.6b-int8";
    public const string Qwen3Asr06bId = "qwen3-asr-0.6b-int8";
    public const string MaiTranscribe2Id = "mai-transcribe-2";
    public const string MaiTranscribe2ModelName = "MAI-Transcribe-2";
    private const string ParakeetBaseUrl =
        "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8/resolve/2bda32ec70b097a55adaa07d9a7173915b43cc78/";

    private static readonly string[] TransducerFiles =
        ["encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt"];

    private static readonly string[] MoonshineFiles =
        ["preprocess.onnx", "encode.int8.onnx", "uncached_decode.int8.onnx", "cached_decode.int8.onnx", "tokens.txt"];

    private static readonly string[] Qwen3AsrFiles =
    [
        "conv_frontend.onnx", "encoder.int8.onnx", "decoder.int8.onnx",
        Path.Combine("tokenizer", "vocab.json"), Path.Combine("tokenizer", "merges.txt"),
        Path.Combine("tokenizer", "tokenizer_config.json"),
    ];

    public static TranscriptionModel MaiTranscribe2 { get; } = new(
        MaiTranscribe2Id,
        "MAI-Transcribe-2 (Microsoft Foundry)",
        "Cloud speech recognition across 60 languages with vocabulary hints.",
        "60 languages",
        0,
        TranscriptionModelArchitecture.MaiCloud,
        []);

    public static IReadOnlyList<TranscriptionModel> Curated { get; } =
    [
        new(
            DefaultId,
            "Parakeet TDT 0.6B v3 (recommended)",
            "Multilingual model. Best general-purpose choice.",
            "25 European languages",
            670_478_772,
            TranscriptionModelArchitecture.NemoTransducer,
            TransducerFiles,
            DownloadFiles:
            [
                File(
                    "encoder.int8.onnx",
                    652_184_281,
                    "acfc2b4456377e15d04f0243af540b7fe7c992f8d898d751cf134c3a55fd2247"),
                File(
                    "decoder.int8.onnx",
                    11_845_275,
                    "179e50c43d1a9de79c8a24149a2f9bac6eb5981823f2a2ed88d655b24248db4e"),
                File(
                    "joiner.int8.onnx",
                    6_355_277,
                    "3164c13fc2821009440d20fcb5fdc78bff28b4db2f8d0f0b329101719c0948b3"),
                File(
                    "tokens.txt",
                    93_939,
                    "d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d"),
            ]),
        // Same file names and model type as the default (a NeMo transducer), so sherpa-onnx loads it unchanged. Measured
        // against it on 2026-11-01 (AsrCheck and the scenario suite): more English words right, less punctuation, a
        // decode within a few percent. English only, under the NVIDIA Open Model License rather than CC-BY-4.0, whose
        // agreement and Notice ship beside it (src/Scribe.App/ModelLicenses). It ships with the app in its own folder,
        // which scripts/Model-Manifest.ps1 lists; the archive is the fallback for a build without it.
        new(
            ParakeetUnifiedEnglishId,
            "Parakeet Unified 0.6B (English)",
            "English-only model. Gets more English words right, with less punctuation.",
            "English",
            663_043_117,
            TranscriptionModelArchitecture.NemoTransducer,
            TransducerFiles,
            new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-unified-en-0.6b-int8-non-streaming.tar.bz2"),
            "99f63605b3a85a54c250c0869670a687b7d6598a47bf2421515e1f839a76e150",
            "sherpa-onnx-nemo-parakeet-unified-en-0.6b-int8-non-streaming",
            BundledDirectory: ParakeetUnifiedEnglishId),
        new(
            "moonshine-base-en-int8",
            "Moonshine Base INT8",
            "Fast, accurate English-only model for CPU dictation.",
            "English",
            250_807_309,
            TranscriptionModelArchitecture.Moonshine,
            MoonshineFiles,
            new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-moonshine-base-en-int8.tar.bz2"),
            "21870cecaa2e44e4e2bf63e02d1072bed183ccd10284871353bd9d24dad14e5e",
            "sherpa-onnx-moonshine-base-en-int8"),
        new(
            "moonshine-tiny-en-int8",
            "Moonshine Tiny INT8",
            "Smallest and fastest option for English-only dictation.",
            "English",
            107_600_538,
            TranscriptionModelArchitecture.Moonshine,
            MoonshineFiles,
            new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-moonshine-tiny-en-int8.tar.bz2"),
            "d5fe6ec4334fef36255b2a4010412cad4c007e33103fec62fb5d17cad88086f2",
            "sherpa-onnx-moonshine-tiny-en-int8"),
        // Measured on 2026-12-09 against Parakeet v3 through AsrCheck: Parakeet types nothing or nonsense for Chinese,
        // Cantonese, Japanese and Arabic, which this decodes nearly word for word; on German, Spanish, French and Russian
        // Parakeet is as accurate and five to six times faster. About 5x realtime on the CPU (a 20 s dictation takes
        // 3 to 6 s), and no collapse from 5 s to 90 s. Apache-2.0.
        new(
            Qwen3Asr06bId,
            "Qwen3-ASR 0.6B (30 languages)",
            "Multilingual model, including Chinese, Japanese, Korean and Arabic. Finds the language itself.",
            "30 languages",
            878_702_423,
            TranscriptionModelArchitecture.Qwen3Asr,
            Qwen3AsrFiles,
            new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-qwen3-asr-0.6B-int8-2026-03-25.tar.bz2"),
            "393f8a14e2f5fb96746aaab342997a40641001fbd5bf9592a080a8329178ee96",
            "sherpa-onnx-qwen3-asr-0.6B-int8-2026-03-25"),
    ];

    public static TranscriptionModel Resolve(string? id)
    {
        if (string.Equals(id?.Trim(), MaiTranscribe2Id, StringComparison.OrdinalIgnoreCase))
        {
            return MaiTranscribe2;
        }

        return Curated.FirstOrDefault(model => string.Equals(model.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? Curated[0];
    }

    private static TranscriptionModelFile File(string name, long size, string sha256) =>
        new(name, new Uri(ParakeetBaseUrl + name), size, sha256);
}
