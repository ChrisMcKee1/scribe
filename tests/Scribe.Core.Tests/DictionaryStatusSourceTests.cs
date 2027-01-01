using System.Text.RegularExpressions;

namespace Scribe.Core.Tests;

/// <summary>
/// The Dictionary page's status refreshes: every one the page asks for goes through the scheduler, by one of three helpers,
/// and every bulk edit is a batch.
/// </summary>
public sealed class DictionaryStatusSourceTests
{
    private static string YourWords => Read("src", "Scribe.App", "Settings", "SettingsWindow.YourWords.cs");

    [Fact]
    public void The_scheduler_exists_before_any_row_and_closes_with_the_window()
    {
        var init = Slice(YourWords, "private void InitializeDictionaryGrid()", "private void SetDictionaryEditable(");
        var made = init.IndexOf(
            "_dictionaryStatus = new StatusRefreshScheduler(RefreshDictionaryStatus, work => Dispatcher.BeginInvoke(work));",
            StringComparison.Ordinal);
        Assert.True(made >= 0 && made < init.IndexOf("_rows.CollectionChanged +=", StringComparison.Ordinal), init);
        Assert.Single(Regex.Matches(YourWords, @"_dictionaryStatus = new StatusRefreshScheduler\("));

        var window = Read("src", "Scribe.App", "Settings", "SettingsWindow.xaml.cs");
        var onClosed = Slice(window, "private void OnClosed(object? sender, EventArgs e)", "// --- Themed dialogs");
        Assert.Contains("_dictionaryStatus.Close();", onClosed, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_request_goes_through_the_scheduler()
    {
        Assert.Contains("private void QueueDictionaryStatusRefresh() => _dictionaryStatus.Request();", YourWords, StringComparison.Ordinal);
        Assert.Contains("private void RefreshDictionaryStatusForRowChange() => _dictionaryStatus.RefreshNow();", YourWords, StringComparison.Ordinal);
        Assert.Contains("private IDisposable BatchDictionaryStatus() => _dictionaryStatus.Batch();", YourWords, StringComparison.Ordinal);

        // No posted refresh of its own; the row and cell handlers go through the helpers.
        Assert.DoesNotContain("Dispatcher.BeginInvoke(RefreshDictionaryStatus)", YourWords, StringComparison.Ordinal);
        Assert.Contains("DictionaryGrid.CellEditEnding += (_, _) => QueueDictionaryStatusRefresh();", YourWords, StringComparison.Ordinal);
        var rowChanged = Slice(YourWords, "private void DictionaryRow_PropertyChanged(", "private void QueueDictionaryStatusRefresh()");
        Assert.Contains("QueueDictionaryStatusRefresh();", rowChanged, StringComparison.Ordinal);
        Assert.Contains("e.PropertyName.StartsWith(\"Coverage\", StringComparison.Ordinal)", rowChanged, StringComparison.Ordinal);
        var collection = Slice(YourWords, "private void DictionaryRows_CollectionChanged(", "private void DictionaryRow_PropertyChanged(");
        Assert.Contains("RefreshDictionaryStatusForRowChange();", collection, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("private async void ReviewDictionaryOverlaps_Click(", "private static bool IsRedundantWithWordPack(")]
    [InlineData("private void AddSuggestionRows(", "// --- Dictionary cleanup")]
    [InlineData("private async Task ApplyCleanupAsync(", "// --- Dictionary CSV import / export")]
    [InlineData("private (int Added, int Updated, int Unchanged) MergeImportedEntries(", "private sealed class RedundantDictionaryRowKeyComparer")]
    [InlineData("private void OpenDictionaryWordEditor(", "private static DictionaryEntryBuilder.Row DictionaryEditorRow(")]
    public void Every_bulk_edit_is_one_batch(string start, string end)
    {
        var method = Slice(YourWords, start, end);

        Assert.Single(Regex.Matches(method, @"BatchDictionaryStatus\(\)"));
        Assert.DoesNotMatch(new Regex(@"(?<![.\w])RefreshDictionaryStatus\(\);"), method);
    }

    [Fact]
    public void Suggestions_refresh_before_the_grid_selects_and_scrolls_to_the_first_new_row()
    {
        var method = Slice(YourWords, "private void AddSuggestionRows(", "// --- Dictionary cleanup");
        var batchEnd = method.IndexOf("first ??= row;", StringComparison.Ordinal);
        var select = method.IndexOf("DictionaryGrid.SelectedItem = first;", StringComparison.Ordinal);

        Assert.True(batchEnd > 0 && select > batchEnd);
        Assert.Contains("}\r\n        }\r\n\r\n        if (first is not null)", method.ReplaceLineEndings("\r\n"), StringComparison.Ordinal);
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([RepositoryRoot(), .. parts]));

    private static string Slice(string source, string start, string end)
    {
        var startIndex = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(startIndex >= 0, $"Missing start marker {start}.");
        var endIndex = source.IndexOf(end, startIndex + start.Length, StringComparison.Ordinal);
        Assert.True(endIndex > startIndex, $"Missing end marker {end}.");
        return source[startIndex..endIndex];
    }

    private static string RepositoryRoot()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir, "Scribe.slnx")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}
