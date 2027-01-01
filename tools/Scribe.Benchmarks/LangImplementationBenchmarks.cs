using System.Globalization;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging.Abstractions;
using Scribe.Core.Diagnostics;
using Scribe.Core.Models;
using Scribe.Core.PostProcessing;

namespace Scribe.Benchmarks;

/// <summary>
/// One Usage page load with every word pack on (combined.md rows 2 and 8): a complete
/// <see cref="UsageAnalyzer.Compute(IEnumerable{HistoryEntry}, IEnumerable{DictionaryEntry}, DateTimeOffset, DateTimeOffset, Func{DictionaryEntry, bool}, TimeZoneInfo, int, int, PerfFlags)"/>
/// over 5,000 synthetic histories on the new base (PD1 and PD1c included): the old counting, SparseUsageAggregation,
/// UsageTermIndex, and both. The path-like corpus adds delimiter-rich tokens. The setup checks every arm's terms.
/// </summary>
[MemoryDiagnoser]
public class LangUsageSnapshotBenchmarks
{
    private static readonly DateTimeOffset Now = new(2026, 9, 27, 12, 0, 0, TimeSpan.Zero);
    private List<HistoryEntry> _history = null!;
    private List<DictionaryEntry> _terms = null!;
    private PerfFlags _flags = PerfFlags.None;

    public enum Path
    {
        Old,
        Sparse,
        TermIndex,
        Both,
    }

    [ParamsSource(nameof(Arms))]
    public Path Arm { get; set; }

    [ParamsSource(nameof(Corpora))]
    public string Corpus { get; set; } = "all packs";

    public static IEnumerable<Path> Arms => LangBenchmarkSubset.Pick(nameof(Arm), Path.Old, Path.Sparse, Path.TermIndex, Path.Both);

    public static IEnumerable<string> Corpora => LangBenchmarkSubset.Pick(nameof(Corpus), "all packs", "path-like");

    [GlobalSetup]
    public void Setup()
    {
        _flags = Arm switch
        {
            Path.Sparse => PerfFlags.Parse(PerfFlags.SparseUsageAggregation),
            Path.TermIndex => PerfFlags.Parse(PerfFlags.UsageTermIndex),
            Path.Both => PerfFlags.Parse($"{PerfFlags.SparseUsageAggregation},{PerfFlags.UsageTermIndex}"),
            _ => PerfFlags.None,
        };
        _terms = BuiltInDictionaryLibraries.All.SelectMany(pack => pack.Entries).ToList();
        var random = new Random(5_000);
        string[] prose = ["the", "and", "please", "send", "review", "tomorrow", "meeting", "OpenAI", "GitHub", "K8s,", "C#;", ".NET:", "e.g."];
        _history = new List<HistoryEntry>(5_000);
        for (var i = 0; i < 5_000; i++)
        {
            var words = new List<string>();
            for (var w = random.Next(8, 40); w > 0; w--)
            {
                if (Corpus == "path-like" && random.Next(6) == 0)
                {
                    // A delimiter-rich token: a path of known forms and noise.
                    words.Add(string.Join('/', Enumerable.Range(0, random.Next(8, 40)).Select(_ =>
                        random.Next(3) == 0 ? _terms[random.Next(_terms.Count)].Replacement.Replace(' ', '.') : "seg" + random.Next(100))));
                    continue;
                }

                if (random.Next(4) == 0)
                {
                    var term = _terms[random.Next(_terms.Count)];
                    words.Add(random.Next(2) == 0 ? term.Pattern : term.Replacement);
                }
                else
                {
                    words.Add(prose[random.Next(prose.Length)]);
                }
            }

            _history.Add(new HistoryEntry(i + 1, Now.AddMinutes(-random.Next(90 * 24 * 60)), string.Join(' ', words), 9_000, 300));
        }

        var expected = UsageAnalyzer.Compute(_history, _terms, Now.AddDays(-90), Now, null, TimeZoneInfo.Utc, 8, int.MaxValue);
        var actual = UsageAnalyzer.Compute(_history, _terms, Now.AddDays(-90), Now, null, TimeZoneInfo.Utc, 8, int.MaxValue, _flags);
        if (!expected.Terms.SequenceEqual(actual.Terms))
        {
            throw new InvalidOperationException($"The {Arm} counting disagrees with the old counting.");
        }
    }

    [Benchmark]
    public UsageAnalyzer.Snapshot Compute() =>
        UsageAnalyzer.Compute(_history, _terms, Now.AddDays(-90), Now, null, TimeZoneInfo.Utc, 8, 16, _flags);
}

/// <summary>
/// The case relations <see cref="SpokenFormFold"/> builds on its first use (combined.md row 14): the staged builder
/// against the builder it replaced, copied here as the old arm, both with the real hash.
/// </summary>
[MemoryDiagnoser]
public class LangCaseRelationBenchmarks
{
    [Benchmark(Baseline = true)]
    public int OldBuilder() => ReferenceBuildCaseRelated().Count;

    [Benchmark]
    public int StagedBuilder() =>
        SpokenFormFold.BuildCaseRelated(static c => string.GetHashCode(new ReadOnlySpan<char>(in c), StringComparison.OrdinalIgnoreCase)).Count;

    // SpokenFormFold.BuildCaseRelated before the staging change (a list for every distinct hash).
    private static Dictionary<char, List<char>> ReferenceBuildCaseRelated()
    {
        var related = new Dictionary<char, List<char>>();
        void Link(char a, char b)
        {
            if (a == b)
            {
                return;
            }

            Add(a, b);
            Add(b, a);
        }

        void Add(char from, char to)
        {
            if (!related.TryGetValue(from, out var list))
            {
                related[from] = list = [];
            }

            if (!list.Contains(to))
            {
                list.Add(to);
            }
        }

        var buckets = new Dictionary<int, List<char>>();
        for (var i = 0; i <= char.MaxValue; i++)
        {
            var c = (char)i;
            if (char.IsSurrogate(c))
            {
                continue;
            }

            Link(c, char.ToUpperInvariant(c));
            Link(c, char.ToLowerInvariant(c));
            var hash = string.GetHashCode(new ReadOnlySpan<char>(in c), StringComparison.OrdinalIgnoreCase);
            if (!buckets.TryGetValue(hash, out var bucket))
            {
                buckets[hash] = bucket = [];
            }

            bucket.Add(c);
        }

        foreach (var bucket in buckets.Values.Where(b => b.Count > 1))
        {
            for (var i = 0; i < bucket.Count; i++)
            {
                for (var j = i + 1; j < bucket.Count; j++)
                {
                    if (string.Equals(bucket[i].ToString(), bucket[j].ToString(), StringComparison.OrdinalIgnoreCase))
                    {
                        Link(bucket[i], bucket[j]);
                    }
                }
            }
        }

        Link('\u0130', 'i');
        Link('\u0131', 'i');
        return related;
    }
}

/// <summary>
/// Lets one run take a subset of a parameter's values, so each run in the shared bench lane stays under a minute: an
/// environment variable named SCRIBE_BENCH_ and the parameter's name in capitals (SCRIBE_BENCH_MAXCHARACTERS) holds the values
/// to keep, separated by commas, compared without case. Unset or empty keeps every value, so a plain run measures them all,
/// and so does a list that names none of them: BenchmarkDotNet reads every class's sources, and two classes have an Arm.
/// </summary>
internal static class LangBenchmarkSubset
{
    public static IEnumerable<T> Pick<T>(string parameter, params T[] values)
    {
        var only = Environment.GetEnvironmentVariable("SCRIBE_BENCH_" + parameter.ToUpperInvariant());
        if (string.IsNullOrWhiteSpace(only))
        {
            return values;
        }

        var wanted = only.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var kept = values
            .Where(value => wanted.Contains(Convert.ToString(value, CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase))
            .ToList();
        return kept.Count > 0 ? kept : values;
    }
}