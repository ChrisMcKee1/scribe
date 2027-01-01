using System.Globalization;
using System.Text.RegularExpressions;
using Scribe.Core.Transcription;
using Scribe.Core.Infrastructure;
using SherpaOnnx;

namespace Scribe.Core.Tests;

public sealed class TranscriptionModelCatalogTests
{
    [Fact]
    public void Default_is_downloadable_multilingual_Parakeet_Ultra()
    {
        var model = TranscriptionModelCatalog.Resolve(null);

        Assert.Equal(TranscriptionModelCatalog.DefaultId, model.Id);
        Assert.Equal(TranscriptionModelArchitecture.NemoTransducer, model.Architecture);
        Assert.False(model.IsBundled);
        Assert.Contains("25", model.Languages);
        var downloadFiles = model.DownloadFiles!;
        Assert.Equal(model.RequiredFiles, downloadFiles.Select(file => file.FileName));
        Assert.Equal(model.DownloadSize, downloadFiles.Sum(file => file.Size));
        Assert.All(downloadFiles, file =>
        {
            Assert.Equal(Uri.UriSchemeHttps, file.DownloadUri.Scheme);
            Assert.Equal(64, file.Sha256.Length);
        });
    }

    [Theory]
    [InlineData("parakeet-tdt-0.6b-v3-int8")]
    [InlineData("Parakeet-TDT-0.6b-v3-int8 ")]
    [InlineData(null)]
    public void A_saved_choice_of_the_old_default_means_the_new_one(string? saved)
    {
        // Every install through 0.6.0 stored v3 by name, and an update replaces v3's files.
        Assert.Equal(TranscriptionModelCatalog.DefaultId, TranscriptionModelCatalog.CurrentId(saved));
        Assert.Equal(TranscriptionModelCatalog.DefaultId, TranscriptionModelCatalog.Resolve(saved).Id);
    }

    [Theory]
    [InlineData(TranscriptionModelCatalog.ParakeetUnifiedEnglishId)]
    [InlineData(TranscriptionModelCatalog.Qwen3Asr06bId)]
    [InlineData(TranscriptionModelCatalog.MaiTranscribe2Id)]
    [InlineData("moonshine-base-en-int8")]
    public void Any_other_saved_model_is_kept(string saved) =>
        Assert.Equal(saved, TranscriptionModelCatalog.CurrentId(saved));

    [Fact]
    public void Parakeet_Ultra_ships_with_the_attribution_its_license_asks_for()
    {
        var repository = RepositoryRoot();
        var notice = File.ReadAllText(Path.Combine(
            repository, "src", "Scribe.App", "ModelLicenses", "PARAKEET-ULTRA-NOTICE.txt"));

        // CC-BY-4.0 section 3(a): who made it, the license, where it came from and that it was changed.
        Assert.Contains("https://huggingface.co/moondream/parakeet-ultra", notice, StringComparison.Ordinal);
        Assert.Contains("NVIDIA Corporation", notice, StringComparison.Ordinal);
        Assert.Contains("https://creativecommons.org/licenses/by/4.0/", notice, StringComparison.Ordinal);
        Assert.Contains("Changes:", notice, StringComparison.Ordinal);
        Assert.Contains(
            "'PARAKEET-ULTRA-NOTICE.txt'",
            File.ReadAllText(Path.Combine(repository, "scripts", "Model-Manifest.ps1")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void App_and_packaging_download_the_same_immutable_default_model()
    {
        var repository = RepositoryRoot();
        var downloader = File.ReadAllText(Path.Combine(repository, "scripts", "Download-Models.ps1"));
        var manifest = File.ReadAllText(Path.Combine(repository, "scripts", "Model-Manifest.ps1"));
        var source = Regex.Match(downloader, @"\$AsrBase\s*=\s*'([^']+)'");
        Assert.True(source.Success);
        var baseUrl = source.Groups[1].Value;
        Assert.Matches(@"/resolve/[0-9a-f]{40}$", baseUrl);

        foreach (var file in TranscriptionModelCatalog.Resolve(null).DownloadFiles!)
        {
            Assert.Equal(new Uri($"{baseUrl}/{file.FileName}"), file.DownloadUri);
            Assert.Matches(
                $@"Path\s*=\s*'{Regex.Escape(file.FileName)}';\s*Size\s*=\s*{file.Size.ToString(CultureInfo.InvariantCulture)};\s*Sha256\s*=\s*'{file.Sha256}'",
                manifest);
        }
    }

    [Theory]
    [InlineData("moonshine-base-en-int8")]
    [InlineData("moonshine-tiny-en-int8")]
    public void Optional_models_have_pinned_https_archives(string id)
    {
        var model = TranscriptionModelCatalog.Resolve(id);

        Assert.False(model.IsBundled);
        Assert.Equal(Uri.UriSchemeHttps, model.DownloadUri!.Scheme);
        Assert.Equal(64, model.ArchiveSha256!.Length);
        Assert.Equal(TranscriptionModelArchitecture.Moonshine, model.Architecture);
        Assert.NotEmpty(model.RequiredFiles);
        Assert.True(TranscriptionModelCatalog.IsRetired(model));
        Assert.DoesNotContain(model, TranscriptionModelCatalog.Curated);
    }

    [Theory]
    [InlineData(TranscriptionModelCatalog.MoonshineV2BaseId, "sherpa-onnx-moonshine-base-en-quantized-2026-02-27")]
    [InlineData(TranscriptionModelCatalog.MoonshineV2TinyId, "sherpa-onnx-moonshine-tiny-en-quantized-2026-02-27")]
    public void Moonshine_v2_downloads_a_pinned_archive_with_its_ort_files(string id, string archiveDirectory)
    {
        var model = TranscriptionModelCatalog.Resolve(id);

        Assert.Equal(id, model.Id);
        Assert.Contains(model, TranscriptionModelCatalog.Curated);
        Assert.False(TranscriptionModelCatalog.IsRetired(model));
        Assert.Equal(TranscriptionModelArchitecture.MoonshineV2, model.Architecture);
        Assert.Equal(["encoder_model.ort", "decoder_model_merged.ort", "tokens.txt"], model.RequiredFiles);
        Assert.Equal(new Uri($"https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/{archiveDirectory}.tar.bz2"), model.DownloadUri);
        Assert.Equal(archiveDirectory, model.ArchiveDirectory);
        Assert.Matches("^[0-9a-f]{64}$", model.ArchiveSha256!);
    }

    [Fact]
    public void Moonshine_v2_configuration_sets_only_the_encoder_and_merged_decoder()
    {
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.MoonshineV2BaseId);
        var directory = Path.Combine(Path.GetTempPath(), "moonshine-v2");
        var models = ModelSet.ForDirectory(directory, model.RequiredFiles);
        var config = new OfflineRecognizerConfig();

        TranscriptionService.ConfigureModel(ref config, model, models);

        Assert.Equal(Path.Combine(directory, "encoder_model.ort"), config.ModelConfig.Moonshine.Encoder);
        Assert.Equal(Path.Combine(directory, "decoder_model_merged.ort"), config.ModelConfig.Moonshine.MergedDecoder);
        Assert.True(string.IsNullOrEmpty(config.ModelConfig.Moonshine.Preprocessor));
        Assert.True(string.IsNullOrEmpty(config.ModelConfig.Moonshine.UncachedDecoder));
        Assert.True(string.IsNullOrEmpty(config.ModelConfig.Moonshine.CachedDecoder));
    }

    [Fact]
    public void A_retired_model_is_listed_only_while_it_is_the_saved_choice()
    {
        var none = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var fresh = Scribe.Core.Settings.TranscriptionModelChoices.Build(null, none);
        Assert.DoesNotContain(fresh, choice => choice.Id == "moonshine-base-en-int8");
        Assert.Contains(fresh, choice => choice.Id == TranscriptionModelCatalog.MoonshineV2BaseId);

        var kept = Scribe.Core.Settings.TranscriptionModelChoices.Build(
            "moonshine-base-en-int8", new HashSet<string>(["moonshine-base-en-int8"], StringComparer.OrdinalIgnoreCase));
        var selected = Assert.Single(kept, choice => choice.IsSelected);
        Assert.Equal("moonshine-base-en-int8", selected.Id);
        Assert.True(selected.IsInstalled);
        Assert.Contains("older version", selected.Label);
    }

    [Fact]
    public void Parakeet_Unified_ships_in_its_own_folder_and_downloads_only_as_a_fallback()
    {
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.ParakeetUnifiedEnglishId);
        var parakeet = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.DefaultId);

        Assert.Equal(TranscriptionModelCatalog.ParakeetUnifiedEnglishId, model.Id);
        Assert.Equal(TranscriptionModelArchitecture.NemoTransducer, model.Architecture);
        Assert.Equal(parakeet.RequiredFiles, model.RequiredFiles);
        Assert.Equal("English", model.Languages);
        Assert.Equal(model.Id, model.BundledDirectory);
        Assert.Null(parakeet.BundledDirectory);

        // Not IsBundled: a build without its folder (a source tree that predates it) can still download it.
        Assert.False(model.IsBundled);
        Assert.Null(model.DownloadUri);
        Assert.Equal(model.RequiredFiles, model.DownloadFiles!.Select(file => file.FileName));
        Assert.Equal(model.DownloadSize, model.DownloadFiles!.Sum(file => file.Size));
    }

    [Theory]
    [InlineData(TranscriptionModelCatalog.DefaultId)]
    [InlineData(TranscriptionModelCatalog.ParakeetUnifiedEnglishId)]
    public void A_model_that_ships_downloads_from_a_fixed_commit_that_the_script_uses_too(string id)
    {
        // A release archive can be replaced in place, and was: every build without a cached copy then stopped.
        var script = File.ReadAllText(Path.Combine(RepositoryRoot(), "scripts", "Download-Models.ps1"));
        foreach (var file in TranscriptionModelCatalog.Resolve(id).DownloadFiles!)
        {
            Assert.Matches("^https://huggingface\\.co/.+/resolve/[0-9a-f]{40}/[^/]+$", file.DownloadUri.AbsoluteUri);
            Assert.Contains($"'{file.DownloadUri.AbsoluteUri[..^(file.FileName.Length + 1)]}'", script, StringComparison.Ordinal);
            Assert.Matches("^[0-9a-f]{64}$", file.Sha256);
        }
    }

    [Fact]
    public void A_model_that_ships_with_the_app_is_found_in_its_own_folder()
    {
        var root = Path.Combine(Path.GetTempPath(), $"scribe-bundled-model-{Guid.NewGuid():N}");
        var paths = new AppPaths(root);
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.ParakeetUnifiedEnglishId)
            with { Id = "probe-model", BundledDirectory = "probe-folder" };
        try
        {
            var locator = new ModelLocator(paths);

            // Nowhere yet: the answer is the folder a download would fill, so Settings offers it.
            Assert.False(locator.Resolve(model).AsrComplete);
            Assert.Equal(Path.Combine(paths.ModelsDir, "probe-model"), locator.Resolve(model).Directory);

            var bundled = Path.Combine(paths.ModelsDir, "probe-folder");
            Directory.CreateDirectory(bundled);
            foreach (var file in model.RequiredFiles)
            {
                File.WriteAllBytes(Path.Combine(bundled, file), [0]);
            }

            var set = locator.ResolveOrDefault(model, out var usedFallback);

            Assert.False(usedFallback);
            Assert.True(set.AsrComplete);
            Assert.Equal(bundled, set.Directory);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void The_release_manifest_ships_every_model_the_catalog_says_ships_with_the_app()
    {
        var repository = RepositoryRoot();
        var manifest = File.ReadAllText(Path.Combine(repository, "scripts", "Model-Manifest.ps1"));
        var bundled = TranscriptionModelCatalog.Curated.Where(model => model.BundledDirectory is not null).ToList();
        Assert.NotEmpty(bundled);

        foreach (var model in bundled)
        {
            long total = 0;
            foreach (var file in model.RequiredFiles)
            {
                var entry = Regex.Match(
                    manifest,
                    $@"Path\s*=\s*'{Regex.Escape($"{model.BundledDirectory}/{file}")}';\s*Size\s*=\s*(\d+);");
                Assert.True(entry.Success, $"{model.Id}: {file} is not in Model-Manifest.ps1.");
                total += long.Parse(entry.Groups[1].Value, CultureInfo.InvariantCulture);
            }

            // The size Settings shows is what the folder holds.
            Assert.Equal(model.DownloadSize, total);
        }

        // The NVIDIA Open Model License (section 3.1): every copy carries the agreement and a Notice text file.
        var licenses = Path.Combine(
            repository, "src", "Scribe.App", "ModelLicenses", TranscriptionModelCatalog.ParakeetUnifiedEnglishId);
        Assert.True(new FileInfo(Path.Combine(licenses, "NVIDIA-Open-Model-License.pdf")).Length > 0);
        Assert.Contains(
            "Licensed by NVIDIA Corporation under the NVIDIA Open Model License",
            File.ReadAllText(Path.Combine(licenses, "NOTICE.txt")),
            StringComparison.Ordinal);
        Assert.Contains(
            $"'{TranscriptionModelCatalog.ParakeetUnifiedEnglishId}/NOTICE.txt'", manifest, StringComparison.Ordinal);
    }

    [Fact]
    public void Qwen3_ASR_downloads_a_pinned_archive_and_names_its_tokenizer_folder()
    {
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.Qwen3Asr06bId);

        Assert.Equal(TranscriptionModelCatalog.Qwen3Asr06bId, model.Id);
        Assert.Equal(TranscriptionModelArchitecture.Qwen3Asr, model.Architecture);
        Assert.False(model.IsBundled);
        Assert.False(model.IsCloud);
        Assert.Equal(Uri.UriSchemeHttps, model.DownloadUri!.Scheme);
        Assert.Equal(64, model.ArchiveSha256!.Length);
        Assert.EndsWith(model.ArchiveDirectory + ".tar.bz2", model.DownloadUri.AbsolutePath, StringComparison.Ordinal);
        // The vocabulary is a Hugging Face tokenizer folder; there is no tokens.txt to require.
        Assert.DoesNotContain(ModelSet.TokensFile, model.RequiredFiles);
        Assert.Contains(Path.Combine("tokenizer", "vocab.json"), model.RequiredFiles);
    }

    [Fact]
    public void Qwen3_ASR_configuration_names_every_file_and_leaves_room_for_a_whole_chunk()
    {
        var directory = Path.Combine(Path.GetTempPath(), "scribe-qwen3-config");
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.Qwen3Asr06bId);
        var models = ModelSet.ForDirectory(directory, model.RequiredFiles);
        var config = new OfflineRecognizerConfig();
        config.ModelConfig.Tokens = models.TokensPath;

        TranscriptionService.ConfigureModel(ref config, model, models);

        var qwen = config.ModelConfig.Qwen3Asr;
        Assert.Equal(Path.Combine(directory, "conv_frontend.onnx"), qwen.ConvFrontend);
        Assert.Equal(Path.Combine(directory, "encoder.int8.onnx"), qwen.Encoder);
        Assert.Equal(Path.Combine(directory, "decoder.int8.onnx"), qwen.Decoder);
        Assert.Equal(Path.Combine(directory, "tokenizer"), qwen.Tokenizer);
        Assert.Equal(string.Empty, config.ModelConfig.Tokens);
        Assert.Equal(string.Empty, config.ModelConfig.Transducer.Encoder);
        // sherpa-onnx's 128-token default can stop inside a 30 s chunk; a cut decode would be typed as if whole.
        Assert.True(qwen.MaxNewTokens >= 512);
        Assert.True(qwen.MaxTotalLen > qwen.MaxNewTokens);
        // Sampling stays at the library's near-greedy defaults, so the same audio gives the same text.
        Assert.True(qwen.Temperature <= 1e-5f);
    }

    [Fact]
    public void Qwen3_ASR_is_complete_only_with_its_tokenizer_folder()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"scribe-qwen3-files-{Guid.NewGuid():N}");
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.Qwen3Asr06bId);
        try
        {
            Directory.CreateDirectory(Path.Combine(directory, "tokenizer"));
            foreach (var file in model.RequiredFiles)
            {
                File.WriteAllBytes(Path.Combine(directory, file), [0]);
            }

            var set = ModelSet.ForDirectory(directory, model.RequiredFiles);
            Assert.True(set.AsrComplete);

            File.Delete(Path.Combine(directory, "tokenizer", "merges.txt"));
            Assert.Equal([Path.Combine("tokenizer", "merges.txt")], set.MissingAsrFiles());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Unknown_model_falls_back_to_default()
    {
        Assert.Equal(
            TranscriptionModelCatalog.DefaultId,
            TranscriptionModelCatalog.Resolve("not-a-real-model").Id);
    }

    [Fact]
    public void Parakeet_configuration_updates_the_recognizer_struct()
    {
        var directory = Path.Combine(Path.GetTempPath(), "scribe-parakeet-config");
        var model = TranscriptionModelCatalog.Resolve(TranscriptionModelCatalog.DefaultId);
        var models = ModelSet.ForDirectory(directory, model.RequiredFiles);
        var config = new OfflineRecognizerConfig();

        TranscriptionService.ConfigureModel(ref config, model, models);

        Assert.Equal(models.EncoderPath, config.ModelConfig.Transducer.Encoder);
        Assert.Equal(models.DecoderPath, config.ModelConfig.Transducer.Decoder);
        Assert.Equal(models.JoinerPath, config.ModelConfig.Transducer.Joiner);
        Assert.Equal("nemo_transducer", config.ModelConfig.ModelType);
    }

    [Fact]
    public void Model_set_validates_the_selected_architectures_files()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"scribe-model-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var model = TranscriptionModelCatalog.Resolve("moonshine-tiny-en-int8");
            foreach (var file in model.RequiredFiles)
            {
                File.WriteAllBytes(Path.Combine(directory, file), [0]);
            }

            var set = ModelSet.ForDirectory(directory, model.RequiredFiles);

            Assert.True(set.AsrComplete);
            File.Delete(Path.Combine(directory, model.RequiredFiles[0]));
            Assert.False(set.AsrComplete);
            Assert.Equal([model.RequiredFiles[0]], set.MissingAsrFiles());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string RepositoryRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Scribe.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        return root.FullName;
    }
}
