using Microsoft.Extensions.Logging;
using Scribe.Core.Diagnostics;
using Scribe.Overlay.Logging;

namespace Scribe.Core.Tests;

/// <summary>
/// The shared daily log under its two real writers, the app's <see cref="DailyLogFile"/> and the overlay's
/// <c>OverlayLog</c>, compiled in from its source: what each does when the day's file is renamed, replaced, locked or gone.
/// </summary>
public sealed class SharedDailyLogTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 9, 21);
    private static readonly DateTime Noon = Day.ToDateTime(new TimeOnly(12, 0));
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("scribe-sharedlog-");

    public void Dispose()
    {
        try { _folder.Delete(recursive: true); } catch { /* best effort */ }
    }

    private string LogsDir => Path.Combine(_folder.FullName, "logs");

    private string DayPath => ScribeLogFiles.PathFor(LogsDir, Day);

    [Fact]
    public void A_day_file_renamed_or_replaced_between_writes_takes_the_next_lines_from_both_writers()
    {
        var file = OpenFile();
        file.Write([Record("before")]);
        OverlayLog.AppendLineForTests(DayPath, "helper before");

        var moved = DayPath + ".moved";
        File.Move(DayPath, moved);
        file.Write([Record("after the rename")]);
        OverlayLog.AppendLineForTests(DayPath, "helper after the rename");

        Assert.Equal(["before", "helper before"], File.ReadAllLines(moved));
        Assert.Equal(["after the rename", "helper after the rename"], File.ReadAllLines(DayPath));

        File.Delete(DayPath);
        File.WriteAllText(DayPath, "replacement\r\n");
        file.Write([Record("after the replacement")]);
        OverlayLog.AppendLineForTests(DayPath, "helper after the replacement");

        Assert.Equal(["replacement", "after the replacement", "helper after the replacement"], File.ReadAllLines(DayPath));
    }

    [Fact]
    public void A_deleted_folder_is_recreated_by_the_app_and_left_to_the_next_day_by_the_helper()
    {
        var file = OpenFile();
        file.Write([Record("first")]);
        Directory.Delete(LogsDir, recursive: true);

        // The helper makes its folder only when its day changes (OverlayLog.Path): its attempts fail, and it gives up.
        OverlayLog.AppendLineForTests(DayPath, "helper while the folder is gone");
        Assert.False(Directory.Exists(LogsDir));

        file.Write([Record("second")]);
        OverlayLog.AppendLineForTests(DayPath, "helper after the app made it again");

        Assert.Equal(["second", "helper after the app made it again"], File.ReadAllLines(DayPath));
    }

    [Fact]
    public void A_file_locked_against_writers_or_made_read_only_is_retried_then_given_up_by_both_writers()
    {
        var file = OpenFile();
        using (new FileStream(DayPath, FileMode.OpenOrCreate, FileAccess.Read, FileShare.Read))
        {
            file.Write([Record("lost while locked")]);
            OverlayLog.AppendLineForTests(DayPath, "helper lost while locked");
        }

        File.SetAttributes(DayPath, FileAttributes.ReadOnly);
        try
        {
            file.Write([Record("lost while read-only")]);
            OverlayLog.AppendLineForTests(DayPath, "helper lost while read-only");
        }
        finally
        {
            File.SetAttributes(DayPath, FileAttributes.Normal);
        }

        file.Write([Record("after")]);
        OverlayLog.AppendLineForTests(DayPath, "helper after");

        Assert.Equal(["after", "helper after"], File.ReadAllLines(DayPath));
    }

    private DailyLogFile OpenFile() =>
        DailyLogFile.Open(LogsDir, null, retryDelay: TimeSpan.Zero, clock: () => Noon);

    private static LogRecord Record(string text) => new(Noon, LogLevel.Information, text);
}
