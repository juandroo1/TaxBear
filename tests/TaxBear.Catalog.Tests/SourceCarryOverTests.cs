using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Quellen ohne Jahr übernimmt das Register des Folgejahrs, solange sie gelten (Task 1.10; plan.md, Entscheidungsprotokoll
/// vom 2026-12-11). Eine unveränderte Quelle steht dort als Kopie des Eintrags aus dem Vorjahr, und kein Register führt
/// eine Fassung, die in seinem Steuerjahr nicht gilt (AK-6.5).
/// </summary>
public sealed partial class SourceCarryOverTests
{
    private static readonly string[] Months =
        ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"];

    [Fact]
    public void Copied_sources_keep_the_entry_of_the_previous_year()
    {
        var previous = RepositoryCatalogTests.SourcesOf(2026).ToDictionary(source => source.Id);
        var copies = RepositoryCatalogTests.SourcesOf(2027)
            .Where(source => previous.TryGetValue(source.Id, out var original) && original.Sha256 == source.Sha256)
            .ToList();

        Assert.NotEmpty(copies);
        Assert.All(copies, copy =>
        {
            var original = previous[copy.Id];
            Assert.Equal(Comparable(original), Comparable(copy));
            Assert.Subset(original.Jurisdictions.ToHashSet(), copy.Jurisdictions.ToHashSet());
        });
    }

    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Sources_are_in_force_during_their_tax_year(int year)
    {
        var problems = new List<string>();

        foreach (var source in RepositoryCatalogTests.SourcesOf(year))
        {
            foreach (Match match in ValidFrom().Matches(source.Version))
            {
                if (DateOf(match.Groups["date"].Value) > new DateOnly(year, 12, 31))
                {
                    problems.Add($"{source.Id}: «{match.Value}» liegt nach dem Steuerjahr {year}.");
                }
            }

            foreach (Match match in ValidUntil().Matches(source.Version))
            {
                if (DateOf(match.Groups["date"].Value) < new DateOnly(year, 1, 1))
                {
                    problems.Add($"{source.Id}: «{match.Value}» liegt vor dem Steuerjahr {year}.");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Register_2027_replaces_circular_11_with_11a()
    {
        // Das Kreisschreiben Nr. 11a ersetzt Nr. 11 ab der Steuerperiode 2027 (KS 11a, Ziffer 7). Nr. 11 trägt kein
        // Enddatum in der Fassung, deshalb prüft das der Test ausdrücklich.
        var sources = RepositoryCatalogTests.SourcesOf(2027);

        Assert.DoesNotContain(sources, source => source.Id == "ch-ks-11");
        Assert.Contains(sources, source => source.Id == "ch-ks-11a");
    }

    [Theory]
    [InlineData("1. Januar 2027", 2027, 1, 1)]
    [InlineData("31. Mai 2027", 2027, 5, 31)]
    [InlineData("1. März 2026", 2026, 3, 1)]
    [InlineData("01.01.2024", 2024, 1, 1)]
    [InlineData("2005", 2005, 1, 1)]
    public void Dates_in_versions_are_read_without_culture(string text, int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), DateOf(text));
    }

    private static object Comparable(SourceEntry source) => new
    {
        source.Title,
        source.Publisher,
        source.Kind,
        source.Version,
        source.Url,
        source.Retrieved,
        source.MediaType,
        source.Size,
        source.ArchiveFile,
        source.ArchiveUrl,
        source.ArchiveNote,
        Topics = string.Join(", ", source.Topics),
    };

    private static DateOnly DateOf(string text)
    {
        var value = text.Trim();
        var written = WrittenDate().Match(value);
        if (written.Success)
        {
            var month = Array.IndexOf(Months, written.Groups["month"].Value) + 1;
            if (month == 0)
            {
                throw new FormatException($"Unbekannter Monat in der Fassung: «{text}».");
            }

            return new DateOnly(int.Parse(written.Groups["year"].Value, CultureInfo.InvariantCulture), month,
                int.Parse(written.Groups["day"].Value, CultureInfo.InvariantCulture));
        }

        if (DateOnly.TryParseExact(value, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var numeric))
        {
            return numeric;
        }

        if (value.Length == 4 && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var onlyYear))
        {
            return new DateOnly(onlyYear, 1, 1);
        }

        throw new FormatException($"Unbekanntes Datum in der Fassung: «{text}».");
    }

    [GeneratedRegex(@"(?:Stand(?: am)?|in Kraft (?:ab|seit)|gilt ab (?:dem Steuerjahr|der Steuerperiode)) (?<date>[^,;()""]+)")]
    private static partial Regex ValidFrom();

    [GeneratedRegex(@"in Kraft bis (?<date>[^,;()""]+)")]
    private static partial Regex ValidUntil();

    [GeneratedRegex(@"^(?<day>\d{1,2})\. (?<month>\p{L}+) (?<year>\d{4})$")]
    private static partial Regex WrittenDate();
}
