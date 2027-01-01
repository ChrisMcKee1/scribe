using Scribe.Core.Diagnostics;
using Scribe.Core.Libraries;
using Scribe.Core.Models;
using Scribe.Core.Persistence;
using Scribe.Core.Tests.Libraries.Composition;
using static Scribe.Core.Tests.TextPostProcessorReferencePipelineTests;

namespace Scribe.Core.Tests;

// The usage counting's work (review finding LANG-IR-01): the output oracles in UsageAnalyzerTests.Equivalence.cs pass with
// either saving gone, so these count what the counting did (UsageAnalyzer.UsageWork). The first two call the core overload,
// which returns the work; the third takes the Usage page's own route, UsageReport.Build, and observes the work there
// (UsageAnalyzer.ObserveWork). Each expected count is worked out by hand from the fixture.
public sealed partial class UsageAnalyzerTests
{
    [Fact]
    public void A_dictation_s_counts_reach_only_the_terms_it_names()
    {
        var (terms, texts) = SparseFixture();

        // Each of the 30 dictations reaches its two terms, and "quux" its two owners (three dictations): never the other 120.
        Assert.Equal((30 * 2) + (3 * 2), Work(texts, terms).OwnerVisits);
    }

    [Fact]
    public void A_phrase_regex_runs_only_on_the_dictations_the_search_finds_it_in()
    {
        var (terms, texts) = TermIndexFixture();
        Assert.Equal(2L + 3 + 1 + 4 + 1, Work(texts, terms).PhraseRegexRuns);

        // Without the dictation that is not sound, "kube ctl" is never needed, so its regex is never built.
        var sound = Work([.. texts.Where(text => !text.Contains('\u212A'))], terms);
        Assert.Equal((3, 2L + 3 + 1 + 1), (sound.PhraseRegexesBuilt, sound.PhraseRegexRuns));
    }

    [Fact]
    public void The_usage_page_s_report_does_only_the_counting_work_it_needs()
    {
        // The route the Usage page takes: UsageReport.Build as the Settings window calls it (with the library service, a
        // vocabulary source), then UsageReport's analyzer, then the ordinary Compute, then the core. The counts are the core
        // tests' own.
        var (sparseTerms, sparseTexts) = SparseFixture();
        Assert.Equal((30 * 2) + (3 * 2), ThroughTheUsagePage(sparseTexts, sparseTerms).OwnerVisits);

        var (phraseTerms, phraseTexts) = TermIndexFixture();
        var phrases = ThroughTheUsagePage(phraseTexts, phraseTerms);
        Assert.Equal(2L + 3 + 1 + 4 + 1, phrases.PhraseRegexRuns);
        Assert.Equal(4, phrases.PhraseRegexesBuilt);
    }

    // The core overload's work for these dictations, whose snapshot must be the old code's.
    private static UsageAnalyzer.UsageWork Work(IReadOnlyList<string> texts, IReadOnlyList<DictionaryEntry> terms)
    {
        var history = UsageEquivalenceCorpus.History(texts);
        var since = UsageEquivalenceCorpus.Now.AddDays(-90);
        var snapshot = UsageAnalyzer.Compute(
            history, terms, since, UsageEquivalenceCorpus.Now, UsageEquivalenceCorpus.MayShare, TimeZoneInfo.Utc, 8, int.MaxValue, out var work);
        Assert.Contains(snapshot.Terms, term => term.Covered);
        UsageEquivalenceCorpus.AssertSameSnapshot(
            UsageAnalyzerMemoryTests.Oracle.Compute(
                history, terms, since, UsageEquivalenceCorpus.Now, UsageEquivalenceCorpus.MayShare, TimeZoneInfo.Utc, 8, int.MaxValue),
            snapshot,
            "work fixture");
        return work;
    }

    // 120 terms with two single-token forms of their own ("zorblat7" spoken, "Zorblat7x" written), and two more sharing the
    // spoken form "quux". Each of 30 dictations names two of the terms, and every tenth also says "quux".
    private static (List<DictionaryEntry> Terms, List<string> Texts) SparseFixture()
    {
        var terms = new List<DictionaryEntry>();
        for (var i = 0; i < 120; i++)
        {
            terms.Add(DictionaryEntry.New($"zorblat{i}", $"Zorblat{i}x"));
        }

        terms.Add(DictionaryEntry.New("quux", "Quuxa"));
        terms.Add(DictionaryEntry.New("quux", "Quuxb"));
        var texts = Enumerable.Range(0, 30)
            .Select(d => $"please file zorblat{d} and Zorblat{d + 40}x today" + (d % 10 == 0 ? ", quux" : string.Empty))
            .ToList();
        return (terms, texts);
    }

    // Four phrases (the written forms are single tokens): three ASCII, which the search judges, and the non-ASCII
    // "caf\u00e9 au lait", which runs on every dictation, as every phrase does in a dictation holding U+212A.
    private static (List<DictionaryEntry> Terms, List<string> Texts) TermIndexFixture()
    {
        List<DictionaryEntry> terms =
        [
            DictionaryEntry.New("next js", "Nextjs"), DictionaryEntry.New("dev ops", "DevOps"),
            DictionaryEntry.New("kube ctl", "Kubectl"), DictionaryEntry.New("caf\u00e9 au lait", "Coffee"),
        ];
        List<string> texts =
        [
            "we use next js here",          // next js and the non-ASCII phrase: 2
            "dev ops and NEXT JS",          // next js, dev ops and the non-ASCII phrase: 3
            "plain words only",             // the non-ASCII phrase: 1
            "the \u212Aube ctl tool",       // not sound: all 4
            "caf\u00e9 au lait please",     // the non-ASCII phrase: 1
        ];
        return (terms, texts);
    }

    // One Usage page load of these dictations, with these terms as the saved dictionary and no word pack: the report the
    // window builds, and the work its one term count did.
    private static UsageAnalyzer.UsageWork ThroughTheUsagePage(IReadOnlyList<string> texts, IReadOnlyList<DictionaryEntry> terms)
    {
        var observed = new List<UsageAnalyzer.UsageWork>();
        UsageReport.Result report;
        using (UsageAnalyzer.ObserveWork(observed.Add))
        {
            report = UsageReport.Build(
                new RecentHistory(UsageEquivalenceCorpus.History(texts)), new DictionaryStub(terms), new FakeVocabularySource(LibraryVocabulary.Empty),
                enabledLibraryIds: [], periodDays: 90, UsageEquivalenceCorpus.Now, CancellationToken.None);
        }

        Assert.Contains(report.Snapshot.Terms, term => term.Covered);
        return Assert.Single(observed);
    }

    // Retained history as the report reads it: the newest entries first, up to the limit asked for.
    private sealed class RecentHistory(IReadOnlyList<HistoryEntry> entries) : IHistoryRepository
    {
        public HistoryEntry Add(HistoryEntry entry) => throw new NotSupportedException();

        public HistoryEntry Add(HistoryEntry entry, CapturedAudio? audio) => throw new NotSupportedException();

        public long AddAudioBlob(CapturedAudio audio) => throw new NotSupportedException();

        public IReadOnlyList<HistoryEntry> GetRecent(int limit = 100) => [.. entries.Take(limit)];

        public IReadOnlyList<HistoryEntry> GetOlder(DateTimeOffset beforeUtc, long beforeId, int limit) => throw new NotSupportedException();

        public IReadOnlyList<HistoryEntry> Search(string query, int limit) => throw new NotSupportedException();

        public CapturedAudio? GetAudio(long blobId) => throw new NotSupportedException();

        public void SetAiRating(long id, AiRating rating) => throw new NotSupportedException();

        public void Delete(long id) => throw new NotSupportedException();

        public void Clear() => throw new NotSupportedException();

        public int PruneOlderThan(DateTimeOffset cutoffUtc) => throw new NotSupportedException();
    }
}
