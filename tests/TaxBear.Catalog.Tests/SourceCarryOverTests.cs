using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Quellen ohne Jahr übernimmt das Register des Folgejahrs, solange sie gelten (Task 1.10; plan.md, Entscheidungsprotokoll
/// vom 2026-12-11). Für jedes neue Register werden sie neu abgerufen; ist die Datei gleich, steht dort eine Kopie des
/// Eintrags aus dem Vorjahr, nur mit neuerem Abrufdatum (Entscheidungsprotokoll vom 2026-12-16, Task 7.3). Kein Register
/// führt eine Fassung, die in seinem Steuerjahr nicht gilt (AK-6.5).
/// </summary>
public sealed partial class SourceCarryOverTests
{
    private static readonly string[] Months =
        ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"];

    /// <summary>Steuerjahre im Repository, deren Vorjahr auch einen Katalog hat.</summary>
    public static TheoryData<int> YearsWithPreviousYear()
    {
        var years = new TheoryData<int>();
        var all = RepositoryCatalogTests.TaxYears();
        foreach (var year in all.Where(year => all.Contains(year - 1)))
        {
            years.Add(year);
        }

        return years;
    }

    /// <summary>Eine Quelle mit derselben ID und Prüfsumme wie im Register des Vorjahrs ist eine Kopie seines Eintrags.</summary>
    [Theory]
    [MemberData(nameof(YearsWithPreviousYear))]
    public void Copied_sources_keep_the_entry_of_the_previous_year(int year)
    {
        var previous = RepositoryCatalogTests.SourcesOf(year - 1).ToDictionary(source => source.Id);
        var copies = RepositoryCatalogTests.SourcesOf(year)
            .Where(source => previous.TryGetValue(source.Id, out var original) && original.Sha256 == source.Sha256)
            .ToList();

        Assert.NotEmpty(copies);
        var problems = copies.SelectMany(copy => CopyProblems(previous[copy.Id], copy)).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>
    /// Eine Kopie darf ein neueres Abrufdatum haben und Steuerhoheiten weglassen, sonst nichts ändern; der Vermerk
    /// (<c>note</c>) zählt nicht.
    /// </summary>
    [Fact]
    public void A_copy_differs_only_in_a_newer_retrieval_and_fewer_jurisdictions()
    {
        var original = new SourceEntry(
            "be-test", "Testquelle", "Steuerverwaltung des Kantons Bern", ["be", "ch"], "merkblatt", "Stand 1. Januar 2026",
            "https://example.org/test.pdf", "2026-12-10", "application/pdf", 100, new string('a', 64), "be-test.pdf", null, null,
            ["test"], null);

        Assert.Empty(CopyProblems(original, original));
        Assert.Empty(CopyProblems(original, original with { Retrieved = "2027-12-01", Jurisdictions = ["be"], Note = "neu abgerufen" }));
        Assert.Equal(
            ["be-test: Das Abrufdatum 2026-12-09 liegt vor dem im Register des Vorjahrs (2026-12-10)."],
            CopyProblems(original, original with { Retrieved = "2026-12-09" }));
        Assert.Equal(
            ["be-test: Die Steuerhoheit «xx» fehlt im Eintrag des Vorjahrs."],
            CopyProblems(original, original with { Jurisdictions = ["be", "xx"] }));
        Assert.StartsWith(
            "be-test: Der Eintrag weicht vom Register des Vorjahrs ab:",
            Assert.Single(CopyProblems(original, original with { Version = "Stand 1. Januar 2027" })),
            StringComparison.Ordinal);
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

    /// <summary>Abweichungen einer Kopie vom Eintrag des Vorjahrs; leer, wenn sie ihn richtig übernimmt.</summary>
    private static List<string> CopyProblems(SourceEntry original, SourceEntry copy)
    {
        var problems = new List<string>();
        if (!Comparable(original).Equals(Comparable(copy)))
        {
            problems.Add($"{copy.Id}: Der Eintrag weicht vom Register des Vorjahrs ab: {Comparable(copy)} statt {Comparable(original)}.");
        }

        if (RetrievedOn(copy) < RetrievedOn(original))
        {
            problems.Add($"{copy.Id}: Das Abrufdatum {copy.Retrieved} liegt vor dem im Register des Vorjahrs ({original.Retrieved}).");
        }

        problems.AddRange(copy.Jurisdictions
            .Where(jurisdiction => !original.Jurisdictions.Contains(jurisdiction, StringComparer.Ordinal))
            .Select(jurisdiction => $"{copy.Id}: Die Steuerhoheit «{jurisdiction}» fehlt im Eintrag des Vorjahrs."));
        return problems;
    }

    private static DateOnly RetrievedOn(SourceEntry source) =>
        DateOnly.ParseExact(source.Retrieved, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static object Comparable(SourceEntry source) => new
    {
        source.Title,
        source.Publisher,
        source.Kind,
        source.Version,
        source.Url,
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
