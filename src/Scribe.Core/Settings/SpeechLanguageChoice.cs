using Scribe.Core.Transcription;

namespace Scribe.Core.Settings;

/// <summary>What the Dictation page's language choice shows for the saved speech model.</summary>
public enum SpeechLanguageMode
{
    /// <summary>Parakeet Ultra, the default: English and about 24 other European languages.</summary>
    SeveralLanguages,

    /// <summary>Parakeet Unified: English only.</summary>
    EnglishOnly,

    /// <summary>Any other model, chosen on the Advanced page. Neither option is selected.</summary>
    Other,
}

/// <summary>
/// The Dictation page's two-option shortcut to the speech model. It writes the same setting as the Advanced page's model
/// list, so the two can never disagree: choosing an option picks its model there, and a model picked there that is
/// neither one leaves both options clear.
/// </summary>
/// <remarks>
/// Measured on 2027-01-01 (docs/model-leaderboard.md) against Parakeet Ultra, the default: the two tie on 1,400 clips of
/// recorded English, and Ultra gets more right with other voices in the room and punctuates more. Parakeet Unified writes
/// "three thirty" as 3:30 where Ultra writes 3.30, and never answers in another language. It ships with the app, so
/// switching needs no download.
/// </remarks>
public static class SpeechLanguageChoice
{
    public const string Title = "Languages you dictate in";

    public const string SeveralLanguagesLabel = "Several languages (recommended)";

    public const string SeveralLanguagesDescription =
        "Uses Parakeet, which understands English and about 24 other European languages and switches between them on its own.";

    public const string EnglishOnlyLabel = "English only";

    public const string EnglishOnlyDescription =
        "Uses Parakeet Unified, which knows only English. It's about as accurate, writes times like 3:30 and adds less " +
        "punctuation. It comes with Scribe, so there's nothing to download.";

    public const string AppliesNote = "Save, and your next dictation uses it. No restart needed.";

    public static SpeechLanguageMode ModeFor(string? modelId)
    {
        var model = TranscriptionModelCatalog.Resolve(modelId);
        if (model.IsCloud)
        {
            return SpeechLanguageMode.Other;
        }

        return model.Id switch
        {
            TranscriptionModelCatalog.DefaultId => SpeechLanguageMode.SeveralLanguages,
            TranscriptionModelCatalog.ParakeetUnifiedEnglishId => SpeechLanguageMode.EnglishOnly,
            _ => SpeechLanguageMode.Other,
        };
    }

    public static string ModelIdFor(SpeechLanguageMode mode) => mode switch
    {
        SpeechLanguageMode.SeveralLanguages => TranscriptionModelCatalog.DefaultId,
        SpeechLanguageMode.EnglishOnly => TranscriptionModelCatalog.ParakeetUnifiedEnglishId,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Only the two options name a model."),
    };

    /// <summary>
    /// The line under the options: which model is in use when it is neither option, and that English only needs a
    /// download when this build does not have Parakeet Unified. Empty when there is nothing to add.
    /// </summary>
    public static string StatusLine(string? modelId, string otherModelLabel, bool englishOnlyInstalled)
    {
        if (ModeFor(modelId) == SpeechLanguageMode.Other)
        {
            return $"You're using {otherModelLabel}, chosen on the Advanced page. Pick an option above to switch back to Parakeet.";
        }

        return englishOnlyInstalled
            ? string.Empty
            : "Parakeet Unified isn't on this PC yet. Download it on the Advanced page before choosing English only.";
    }
}
