using System.Text.RegularExpressions;

namespace Scribe.Core.Tests;

/// <summary>
/// When the Settings window reads its pages' data: History and Diagnostics when their page shows, never in the constructor,
/// and the failures only the page shown.
/// </summary>
public sealed class SettingsPageDataSourceTests
{
    private static string Window => Read("src", "Scribe.App", "Settings", "SettingsWindow.xaml.cs");

    [Fact]
    public void The_constructor_starts_none_of_the_three_reads()
    {
        var constructor = Slice(Window, "public SettingsWindow(", "RefreshAiStatus();");

        Assert.DoesNotMatch(new Regex(@"(?<![\w.])(?:LoadHistory|LoadFailures|LoadPerformanceStats)\("), constructor);
    }

    [Fact]
    public void Diagnostics_refreshes_failures_on_each_visit_and_defers_speed_until_its_first_visit()
    {
        var showPage = Slice(Window, "internal void ShowPage(SettingsPage page, string? focusName = null)", "private void ShowSection(Grid section)");

        Assert.Contains("if (page == SettingsPage.History)\r\n        {\r\n            LoadHistory();", showPage.ReplaceLineEndings("\r\n"), StringComparison.Ordinal);
        var diagnostics = Slice(showPage, "else if (page == SettingsPage.Diagnostics)", "else if (page == SettingsPage.Usage)");
        Assert.Equal(
            "{ ShowCurrentCleanupProblem(); if (string.IsNullOrWhiteSpace(focusName)) { DiagnosticsScrollViewer.ScrollToTop(); } LoadFailures(); if (!_diagnosticsDataRequested) { _diagnosticsDataRequested = true; LoadPerformanceStats(); } }",
            Collapse(diagnostics[diagnostics.IndexOf('{', StringComparison.Ordinal)..]));

        // Before any read the page says it is loading (InitializeReadOnlySections), so a late read shows nothing untrue.
        var sections = Slice(Window, "SetFailuresListState(\"Loading...\", showGrid: false);", "private void SetFailuresListState(");
        Assert.Contains("ShowPerformanceStats(null, statsFailed: false, DiagnosticsSpeedReadState.Reading);", sections, StringComparison.Ordinal);
    }

    [Fact]
    public void The_failures_read_only_the_page_they_show_and_the_count_comes_from_the_same_read()
    {
        var load = Slice(Window, "private async void LoadFailures()", "private async void ClearFailuresButton_Click(");

        Assert.Contains("page = await Task.Run(() => _failureLog.GetRecentPage(20, 10_000));", load, StringComparison.Ordinal);
        Assert.DoesNotContain("GetRecent(", load, StringComparison.Ordinal);
        Assert.Contains("foreach (var failure in page.Recent)", load, StringComparison.Ordinal);
        Assert.Contains("$\"Showing the 20 most recent of {page.Count:N0} failures.\"", load, StringComparison.Ordinal);
    }

    private static string Collapse(string text) => Regex.Replace(text, @"\s+", " ").Trim();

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
