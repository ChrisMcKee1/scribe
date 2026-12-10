using Microsoft.Extensions.Logging.Abstractions;
using Scribe.Core.Settings;
using Scribe.Core.Transcription;

namespace Scribe.Core.Tests;

public sealed class SpeechLanguageChoiceTests
{
    [Theory]
    [InlineData(null, SpeechLanguageMode.SeveralLanguages)]
    [InlineData("", SpeechLanguageMode.SeveralLanguages)]
    [InlineData(TranscriptionModelCatalog.DefaultId, SpeechLanguageMode.SeveralLanguages)]
    [InlineData(TranscriptionModelCatalog.ParakeetUnifiedEnglishId, SpeechLanguageMode.EnglishOnly)]
    [InlineData(TranscriptionModelCatalog.MoonshineV2BaseId, SpeechLanguageMode.Other)]
    [InlineData(TranscriptionModelCatalog.Qwen3Asr06bId, SpeechLanguageMode.Other)]
    [InlineData("moonshine-tiny-en-int8", SpeechLanguageMode.Other)]
    [InlineData(TranscriptionModelCatalog.MaiTranscribe2Id, SpeechLanguageMode.Other)]
    public void Each_saved_model_shows_as_one_option_or_neither(string? modelId, SpeechLanguageMode expected)
    {
        Assert.Equal(expected, SpeechLanguageChoice.ModeFor(modelId));
    }

    [Fact]
    public void Each_option_picks_its_model_and_reads_back_as_itself()
    {
        foreach (var mode in new[] { SpeechLanguageMode.SeveralLanguages, SpeechLanguageMode.EnglishOnly })
        {
            Assert.Equal(mode, SpeechLanguageChoice.ModeFor(SpeechLanguageChoice.ModelIdFor(mode)));
        }

        Assert.Equal(TranscriptionModelCatalog.DefaultId, SpeechLanguageChoice.ModelIdFor(SpeechLanguageMode.SeveralLanguages));
        Assert.Equal(
            TranscriptionModelCatalog.ParakeetUnifiedEnglishId,
            SpeechLanguageChoice.ModelIdFor(SpeechLanguageMode.EnglishOnly));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpeechLanguageChoice.ModelIdFor(SpeechLanguageMode.Other));
    }

    [Fact]
    public void The_status_line_names_another_model_and_a_missing_download()
    {
        Assert.Equal(string.Empty, SpeechLanguageChoice.StatusLine(TranscriptionModelCatalog.DefaultId, "x", englishOnlyInstalled: true));
        Assert.Contains(
            "Moonshine Base",
            SpeechLanguageChoice.StatusLine(TranscriptionModelCatalog.MoonshineV2BaseId, "Moonshine Base, English only", true));
        Assert.Contains(
            "Download it on the Advanced page",
            SpeechLanguageChoice.StatusLine(TranscriptionModelCatalog.DefaultId, "x", englishOnlyInstalled: false));
    }

    [Fact]
    public void Switching_to_another_model_on_this_PC_releases_the_loaded_one_and_loads_the_new_one_next()
    {
        var options = new TranscriptionOptions { ModelId = TranscriptionModelCatalog.DefaultId };
        var loads = new List<string>();
        using var service = new TranscriptionService(
            () =>
            {
                loads.Add(options.ModelId);
                return new FakeRecognizer(options.ModelId ?? string.Empty);
            },
            NullLogger<TranscriptionService>.Instance,
            options: options);

        service.Initialize();
        Assert.True(service.UseModel(TranscriptionModelCatalog.ParakeetUnifiedEnglishId));
        Assert.False(service.IsReady);
        Assert.Equal(TranscriptionModelCatalog.ParakeetUnifiedEnglishId, options.ModelId);

        service.Initialize();
        Assert.Equal([TranscriptionModelCatalog.DefaultId, TranscriptionModelCatalog.ParakeetUnifiedEnglishId], loads);
    }

    [Fact]
    public void The_same_model_or_one_that_loads_the_same_recognizer_releases_nothing()
    {
        var options = new TranscriptionOptions { ModelId = TranscriptionModelCatalog.DefaultId };
        var loads = 0;
        using var service = new TranscriptionService(
            () =>
            {
                loads++;
                return new FakeRecognizer(TranscriptionModelCatalog.DefaultId);
            },
            NullLogger<TranscriptionService>.Instance,
            options: options);

        service.Initialize();
        Assert.False(service.UseModel(TranscriptionModelCatalog.DefaultId));

        // Cloud speech falls back to the default on this PC, so the loaded Parakeet stays.
        Assert.False(service.UseModel(TranscriptionModelCatalog.MaiTranscribe2Id));
        Assert.Equal(TranscriptionModelCatalog.MaiTranscribe2Id, options.ModelId);
        Assert.True(service.IsReady);
        Assert.Equal(1, loads);
    }

    [Fact]
    public void A_switch_while_nothing_is_loaded_only_records_the_choice()
    {
        var options = new TranscriptionOptions { ModelId = TranscriptionModelCatalog.DefaultId };
        using var service = new TranscriptionService(
            () => new FakeRecognizer(options.ModelId ?? string.Empty),
            NullLogger<TranscriptionService>.Instance,
            options: options);

        Assert.False(service.UseModel(TranscriptionModelCatalog.ParakeetUnifiedEnglishId));
        Assert.Equal(TranscriptionModelCatalog.ParakeetUnifiedEnglishId, options.ModelId);
        Assert.False(service.IsReady);
    }

    private sealed class FakeRecognizer(string modelId) : ISpeechRecognizer
    {
        public string ModelId { get; } = modelId;

        public string Decode(float[] samples, int sampleRate) => string.Empty;

        public void Dispose()
        {
        }
    }
}
