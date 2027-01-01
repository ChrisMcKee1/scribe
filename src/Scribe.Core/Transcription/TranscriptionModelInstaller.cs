using System.Diagnostics;
using System.Security.Cryptography;
using Scribe.Core.Infrastructure;

namespace Scribe.Core.Transcription;

public interface ITranscriptionModelInstaller
{
    bool IsInstalled(TranscriptionModel model);
    Task InstallAsync(
        TranscriptionModel model,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class TranscriptionModelInstaller(AppPaths paths, ModelLocator locator)
    : ITranscriptionModelInstaller
{
    // A download that stops sending must not hold the gate, and so every later download, for good.
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);

    // Older than any download in progress, here or in another copy of Scribe sharing the folder.
    private static readonly TimeSpan AbandonedAfter = TimeSpan.FromDays(1);

    private const string StagingPrefix = ".install-";

    private readonly SemaphoreSlim _installGate = new(1, 1);

    public bool IsInstalled(TranscriptionModel model) => locator.Resolve(model).AsrComplete;

    public async Task InstallAsync(
        TranscriptionModel model,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        var hasDirectFiles = model.DownloadFiles is { Count: > 0 };
        var hasArchive = model.DownloadUri is not null &&
            !string.IsNullOrWhiteSpace(model.ArchiveSha256) &&
            !string.IsNullOrWhiteSpace(model.ArchiveDirectory);
        if (model.IsBundled || (!hasDirectFiles && !hasArchive))
        {
            throw new InvalidOperationException("This speech model does not have a downloadable package.");
        }

        var alreadyInstalled = IsInstalled(model);
        await _installGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var stagingRoot = Path.Combine(paths.ModelsDir, $"{StagingPrefix}{Guid.NewGuid():N}");
        try
        {
            // The download this one waited for may have been for the same model, which could be loaded by now.
            if (!alreadyInstalled && IsInstalled(model))
            {
                progress?.Report(1);
                return;
            }

            DeleteAbandonedStaging(paths.ModelsDir, DateTime.UtcNow);
            Directory.CreateDirectory(stagingRoot);
            string extracted;
            if (hasDirectFiles)
            {
                extracted = Path.Combine(stagingRoot, "model");
                Directory.CreateDirectory(extracted);
                await DownloadFilesAsync(
                    model.DownloadFiles!,
                    extracted,
                    progress,
                    cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var archivePath = Path.Combine(stagingRoot, "model.tar.bz2");
                await DownloadAsync(
                    model.DownloadUri!,
                    archivePath,
                    expectedSize: null,
                    value => progress?.Report(value),
                    cancellationToken).ConfigureAwait(false);
                await VerifyHashAsync(
                    archivePath,
                    model.ArchiveSha256!,
                    cancellationToken).ConfigureAwait(false);
                await ExtractAsync(archivePath, stagingRoot, cancellationToken).ConfigureAwait(false);
                extracted = Path.Combine(stagingRoot, model.ArchiveDirectory!);
            }

            var extractedSet = ModelSet.ForDirectory(extracted, model.RequiredFiles);
            if (!extractedSet.AsrComplete)
            {
                throw new InvalidDataException(
                    $"The downloaded model is incomplete. Missing: {string.Join(", ", extractedSet.MissingAsrFiles())}.");
            }

            var destination = Path.Combine(paths.ModelsDir, model.Id);
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }
            Directory.Move(extracted, destination);
            progress?.Report(1);
        }
        finally
        {
            try
            {
                if (Directory.Exists(stagingRoot))
                {
                    Directory.Delete(stagingRoot, recursive: true);
                }
            }
            catch
            {
                // A cleanup failure must not hide a successful install or the actionable root error.
            }
            _installGate.Release();
        }
    }

    /// <summary>Deletes what a download left behind when Scribe was closed or crashed in the middle of it.</summary>
    internal static void DeleteAbandonedStaging(string modelsDirectory, DateTime utcNow)
    {
        try
        {
            foreach (var folder in new DirectoryInfo(modelsDirectory).EnumerateDirectories(StagingPrefix + "*"))
            {
                if (utcNow - folder.LastWriteTimeUtc > AbandonedAfter)
                {
                    folder.Delete(recursive: true);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Leftovers only cost disk space; the next download tries again.
        }
    }

    private static async Task DownloadFilesAsync(
        IReadOnlyList<TranscriptionModelFile> files,
        string destination,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var totalSize = files.Sum(file => file.Size);
        long completed = 0;
        foreach (var file in files)
        {
            var path = Path.Combine(destination, file.FileName);
            await DownloadAsync(
                file.DownloadUri,
                path,
                file.Size,
                value => progress?.Report((completed + (value * file.Size)) / totalSize),
                cancellationToken).ConfigureAwait(false);
            await VerifyHashAsync(path, file.Sha256, cancellationToken).ConfigureAwait(false);
            completed += file.Size;
        }
    }

    private static async Task DownloadAsync(
        Uri downloadUri,
        string destination,
        long? expectedSize,
        Action<double>? progress,
        CancellationToken cancellationToken)
    {
        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(StallTimeout);
        try
        {
            await CopyAsync(client, downloadUri, destination, expectedSize, progress, stall).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("The model download stopped sending data.");
        }
    }

    // Every read that returns data puts the stall deadline off again.
    private static async Task CopyAsync(
        HttpClient client,
        Uri downloadUri,
        string destination,
        long? expectedSize,
        Action<double>? progress,
        CancellationTokenSource stall)
    {
        var cancellationToken = stall.Token;
        using var response = await client.GetAsync(
            downloadUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var expectedLength = expectedSize ?? response.Content.Headers.ContentLength;
        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var output = new FileStream(
            destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 128, useAsync: true);
        var buffer = new byte[1024 * 128];
        long total = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            stall.CancelAfter(StallTimeout);
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            total += read;
            if (expectedLength > 0)
            {
                progress?.Invoke(Math.Min(0.9, total / (double)expectedLength.Value * 0.9));
            }
        }

        if (expectedLength is > 0 && total != expectedLength)
        {
            throw new InvalidDataException(
                $"The model download was truncated ({total} of {expectedLength} bytes).");
        }
    }

    private static async Task VerifyHashAsync(
        string archivePath,
        string expectedSha256,
        CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(archivePath);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        var actual = Convert.ToHexStringLower(hash);
        if (!string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("The downloaded model failed SHA-256 verification.");
        }
    }

    private static async Task ExtractAsync(
        string archivePath,
        string destination,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(SystemExecutables.Tar)
        {
            WorkingDirectory = Environment.SystemDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add("-xjf");
        startInfo.ArgumentList.Add(archivePath);
        startInfo.ArgumentList.Add("-C");
        startInfo.ArgumentList.Add(destination);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Windows could not start tar.exe to unpack the model.");
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Best effort: cancellation still returns promptly if the extractor already exited.
            }
            throw;
        }
        var error = await errorTask.ConfigureAwait(false);
        if (process.ExitCode != 0)
        {
            throw new InvalidDataException($"The model archive could not be unpacked: {error.Trim()}");
        }
    }
}
