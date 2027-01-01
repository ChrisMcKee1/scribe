using Microsoft.Extensions.Logging.Abstractions;
using Scribe.Core.Infrastructure;
using Scribe.Core.Models;
using Scribe.Core.Transcription;

namespace Scribe.Core.Tests;

public sealed class SpeechModelAvailabilityTests
{
    [Theory]
    [InlineData(true)] // Save, with the choice unchanged
    [InlineData(false)] // nothing to save: the next dictation
    public void A_chosen_model_replaces_the_default_standing_in_for_it_once_it_has_been_downloaded(bool saved)
    {
        var options = new TranscriptionOptions { ModelId = TranscriptionModelCatalog.ParakeetUnifiedEnglishId };
        var installed = false;
        var loads = new List<Recognizer>();
        using var service = new TranscriptionService(
            () =>
            {
                loads.Add(new Recognizer(installed ? options.ModelId! : TranscriptionModelCatalog.DefaultId));
                return loads[^1];
            },
            NullLogger<TranscriptionService>.Instance,
            options: options,
            isInstalled: _ => installed);

        service.Initialize();
        service.Initialize();
        Assert.False(service.UseModel(options.ModelId)); // still missing, so nothing to change
        Assert.Equal(TranscriptionModelCatalog.DefaultId, Assert.Single(loads).ModelId);

        installed = true;
        if (saved)
        {
            Assert.True(service.UseModel(options.ModelId));
            service.Initialize();
        }

        service.Transcribe(new CapturedAudio(new float[16_000], 16_000));
        Assert.False(service.UseModel(options.ModelId));

        Assert.Equal(2, loads.Count);
        Assert.True(loads[0].Disposed);
        Assert.Equal(TranscriptionModelCatalog.ParakeetUnifiedEnglishId, loads[1].ModelId);
        Assert.False(loads[1].Disposed);
    }

    [Fact]
    public void Only_abandoned_download_folders_are_deleted()
    {
        var root = Directory.CreateTempSubdirectory("scribe-models-");
        try
        {
            var now = DateTime.UtcNow;
            var abandoned = root.CreateSubdirectory(".install-old");
            File.WriteAllText(Path.Combine(abandoned.FullName, "part"), "x");
            abandoned.LastWriteTimeUtc = now.AddDays(-2);
            var active = root.CreateSubdirectory(".install-new");
            var model = root.CreateSubdirectory("moonshine");
            model.LastWriteTimeUtc = now.AddDays(-30);

            TranscriptionModelInstaller.DeleteAbandonedStaging(root.FullName, now);

            Assert.False(Directory.Exists(abandoned.FullName));
            Assert.True(Directory.Exists(active.FullName));
            Assert.True(Directory.Exists(model.FullName));
            TranscriptionModelInstaller.DeleteAbandonedStaging(Path.Combine(root.FullName, "missing"), now);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private sealed class Recognizer(string modelId) : ISpeechRecognizer
    {
        public string ModelId { get; } = modelId;

        public bool Disposed { get; private set; }

        public string Decode(float[] samples, int sampleRate) => string.Empty;

        public void Dispose() => Disposed = true;
    }
}
