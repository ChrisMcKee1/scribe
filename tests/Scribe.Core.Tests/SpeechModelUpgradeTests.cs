using Scribe.Core.Models;
using Scribe.Core.Persistence;
using Scribe.Core.Settings;
using Scribe.Core.Transcription;

namespace Scribe.Core.Tests;

/// <summary>
/// What an install that stored the old default speech model gets after the update that replaces its files: the new
/// default, with nothing in Settings reading as changed or missing. Any other saved model stays.
/// </summary>
public sealed class SpeechModelUpgradeTests
{
    [Fact]
    public void An_install_that_stored_Parakeet_v3_gets_the_new_default()
    {
        var settings = Load("""{"transcriptionModelId":"parakeet-tdt-0.6b-v3-int8","showOverlay":false}""");

        Assert.False(settings.ShowOverlay); // the stored document was read, not replaced
        Assert.Equal(TranscriptionModelCatalog.DefaultId, settings.TranscriptionModelId);
        Assert.Equal(SpeechLanguageMode.SeveralLanguages, SpeechLanguageChoice.ModeFor(settings.TranscriptionModelId));

        var choices = TranscriptionModelChoices.Build(
            settings.TranscriptionModelId, new HashSet<string> { TranscriptionModelCatalog.DefaultId });
        Assert.Equal(TranscriptionModelCatalog.DefaultId, Assert.Single(choices, choice => choice.IsSelected).Id);
        Assert.DoesNotContain(choices, choice => choice.Id == TranscriptionModelCatalog.ParakeetV3Id);
    }

    [Theory]
    [InlineData(TranscriptionModelCatalog.ParakeetUnifiedEnglishId)]
    [InlineData(TranscriptionModelCatalog.Qwen3Asr06bId)]
    [InlineData("moonshine-tiny-en-int8")]
    public void An_install_that_chose_another_model_keeps_it(string id) =>
        Assert.Equal(id, Load($$"""{"transcriptionModelId":"{{id}}"}""").TranscriptionModelId);

    private static AppSettings Load(string document)
    {
        using var db = ScribeDatabase.CreateInMemory();
        var repository = new SettingsRepository(db);
        repository.Set("app_settings", document);
        var settings = repository.Load();
        Assert.False(repository.LastLoadFailed);
        return settings;
    }
}
