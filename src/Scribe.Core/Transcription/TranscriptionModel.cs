namespace Scribe.Core.Transcription;

public enum TranscriptionModelArchitecture
{
    NemoTransducer,
    Moonshine,
    MaiCloud,

    /// <summary>Moonshine v2: an encoder and one merged decoder, as .ort files, with no preprocessor.</summary>
    MoonshineV2,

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
    public const string DefaultId = "parakeet-ultra-0.6b-int8";

    /// <summary>The default through 0.6.0. An update replaces its files, so a saved choice of it means the default.</summary>
    public const string ParakeetV3Id = "parakeet-tdt-0.6b-v3-int8";

    public const string ParakeetUnifiedEnglishId = "parakeet-unified-en-0.6b-int8";
    public const string Qwen3Asr06bId = "qwen3-asr-0.6b-int8";
    public const string MoonshineV2BaseId = "moonshine-v2-base-en";
    public const string MoonshineV2TinyId = "moonshine-v2-tiny-en";
    public const string MaiTranscribe2Id = "mai-transcribe-2";
    public const string MaiTranscribe2ModelName = "MAI-Transcribe-2";

    // The export with the encoder's weights inside encoder.int8.onnx. The release archive splits them into a second file.
    private const string ParakeetBaseUrl =
        "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-ultra-int8/resolve/4b0343cafa24552cee726dedd0c36d7aaf97d87d/";

    // The sherpa-onnx maintainer's own copy of the release archive, at the commit with the files this app ships: upstream
    // replaced the archive itself with a re-export on 2026-12-25.
    private const string ParakeetUnifiedBaseUrl =
        "https://huggingface.co/csukuangfj2/sherpa-onnx-nemo-parakeet-unified-en-0.6b-int8-non-streaming/resolve/8c3a10fb13408c7a7054f6898958bf1c64a8d6c7/";

    private static readonly string[] TransducerFiles =
        ["encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt"];

    private static readonly string[] MoonshineFiles =
        ["preprocess.onnx", "encode.int8.onnx", "uncached_decode.int8.onnx", "cached_decode.int8.onnx", "tokens.txt"];

    private static readonly string[] MoonshineV2Files =
        ["encoder_model.ort", "decoder_model_merged.ort", "tokens.txt"];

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
        // Moondream's post-training of Parakeet TDT 0.6B v3: the same architecture, tokenizer, languages and file names, so
        // everything that held for v3 holds here. It replaced v3 as the default on 2027-01-01 (docs/model-leaderboard.md):
        // fewer word errors, text where v3 returned none with other voices in the room, and a faster decode. CC-BY-4.0.
        new(
            DefaultId,
            "Parakeet Ultra 0.6B (recommended)",
            "Multilingual model. Best general-purpose choice.",
            "25 European languages",
            671_607_441,
            TranscriptionModelArchitecture.NemoTransducer,
            TransducerFiles,
            DownloadFiles:
            [
                File(
                    "encoder.int8.onnx",
                    653_312_951,
                    "11c856ea0e80397aeff33bdb14ff80e7adf67d331da1797626a9c57b16aa1250"),
                File(
                    "decoder.int8.onnx",
                    11_845_274,
                    "1fab98fe6c12aded87d2da66272cc9e148d0a0044ce3850a12fe56302ec4a922"),
                File(
                    "joiner.int8.onnx",
                    6_355_277,
                    "8a71aaccfdba3d451775507a889afd2257d2e754463fd81095a8c8f290f924c2"),
                File(
                    "tokens.txt",
                    93_939,
                    "d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d"),
            ]),
        // Same file names and model type as the default (a NeMo transducer), so sherpa-onnx loads it unchanged. Measured
        // against v3 on 2026-11-01 (AsrCheck and the scenario suite): more English words right, less punctuation, a
        // decode within a few percent. English only, under the NVIDIA Open Model License rather than CC-BY-4.0, whose
        // agreement and Notice ship beside it (src/Scribe.App/ModelLicenses). It ships with the app in its own folder,
        // which scripts/Model-Manifest.ps1 lists; the download is the fallback for a build without it.
        new(
            ParakeetUnifiedEnglishId,
            "Parakeet Unified 0.6B (English)",
            "English-only model. About as accurate in English as the default, with less punctuation.",
            "English",
            663_043_117,
            TranscriptionModelArchitecture.NemoTransducer,
            TransducerFiles,
            DownloadFiles:
            [
                UnifiedFile(
                    "encoder.int8.onnx",
                    654_040_552,
                    "6716910b7a0833997fec7a410494c995d70124001a0e9b66d6370d6aced577e0"),
                UnifiedFile(
                    "decoder.int8.onnx",
                    7_257_753,
                    "a5e223392c90e75f8144cdb5eb95af7625db389e39edef2bd1a9c872b3298fe6"),
                UnifiedFile(
                    "joiner.int8.onnx",
                    1_735_860,
                    "869f43f7d24595c55581ad3bf249a935fb8a71389fbdaa7504b9f46f93140f8a"),
                UnifiedFile(
                    "tokens.txt",
                    8_952,
                    "dc0b4584ab2e4ddbf888425c076c61b736e7356a015250db7d307e6f1a8188ff"),
            ],
            BundledDirectory: ParakeetUnifiedEnglishId),
        // Moonshine v2 replaced v1 with the move to sherpa-onnx 2.x, whose #3976 fixed its decoder mask. Measured on
        // 2026-12-09 through AsrCheck on 2.0.3: every fixture, length (5 s to 90 s) and noise or reverb case decodes, as
        // v1 does; Tiny is about 30 MB against 108 MB and decodes about 1.6 times as fast, Base about 111 MB against
        // 251 MB (v1 Base was not timed). The v1 models stay in Retired, so an install that chose one keeps it.
        new(
            MoonshineV2BaseId,
            "Moonshine v2 Base (English)",
            "Fast English-only model for CPU dictation.",
            "English",
            111_266_225,
            TranscriptionModelArchitecture.MoonshineV2,
            MoonshineV2Files,
            new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-moonshine-base-en-quantized-2026-02-27.tar.bz2"),
            "43232c1d13013d37317163baec3135bd771a186a4356f28c889bab453bb0e891",
            "sherpa-onnx-moonshine-base-en-quantized-2026-02-27"),
        new(
            MoonshineV2TinyId,
            "Moonshine v2 Tiny (English)",
            "Smallest and fastest option for English-only dictation.",
            "English",
            29_858_559,
            TranscriptionModelArchitecture.MoonshineV2,
            MoonshineV2Files,
            new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-moonshine-tiny-en-quantized-2026-02-27.tar.bz2"),
            "9ec31b342d8fa3240c3b81b8f82e1cf7e3ac467c93ca5a999b741d5887164f8d",
            "sherpa-onnx-moonshine-tiny-en-quantized-2026-02-27"),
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

    // No longer offered, but still resolved and listed for an install that has one selected, so that choice keeps
    // working after an update instead of falling back to Parakeet.
    public static IReadOnlyList<TranscriptionModel> Retired { get; } =
    [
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
    ];

    /// <summary>
    /// The id a saved choice means today. Every install up to 0.6.0 stored Parakeet v3 by name, chosen or not, so it reads
    /// as the default; an older build that meets the new id falls back to its own default, v3.
    /// </summary>
    public static string CurrentId(string? id) =>
        id is null || string.Equals(id.Trim(), ParakeetV3Id, StringComparison.OrdinalIgnoreCase) ? DefaultId : id;

    public static TranscriptionModel Resolve(string? id)
    {
        if (string.Equals(id?.Trim(), MaiTranscribe2Id, StringComparison.OrdinalIgnoreCase))
        {
            return MaiTranscribe2;
        }

        return Curated.FirstOrDefault(model => string.Equals(model.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? Retired.FirstOrDefault(model => string.Equals(model.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? Curated[0];
    }

    public static bool IsRetired(TranscriptionModel model) => Retired.Contains(model);

    private static TranscriptionModelFile File(string name, long size, string sha256) =>
        new(name, new Uri(ParakeetBaseUrl + name), size, sha256);

    private static TranscriptionModelFile UnifiedFile(string name, long size, string sha256) =>
        new(name, new Uri(ParakeetUnifiedBaseUrl + name), size, sha256);
}
