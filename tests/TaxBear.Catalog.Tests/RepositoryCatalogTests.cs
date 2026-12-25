using TaxBear.Catalog.Model;
using TaxBear.Tests.Shared;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Der Katalog im Repository ist gültig (Task 1.5) und umfasst die Steuerjahre 2026 und 2027 (AK-2.8). Die Prüfungen
/// des Quellenregisters aus Task 1.1 laufen seit Task 1.5 im Lader und sind hier mit enthalten.
/// </summary>
public sealed class RepositoryCatalogTests
{
    private static readonly Lazy<CatalogValidationResult> Result = new(() =>
        CatalogValidator.Validate(RepositoryLayout.PathOf("catalog"), DateOnly.FromDateTime(DateTime.UtcNow)));

    public static TheoryData<int> Years()
    {
        var years = new TheoryData<int>();
        foreach (var year in Result.Value.Years)
        {
            years.Add(year.TaxYear);
        }

        return years;
    }

    /// <summary>Steuerjahre des Katalogs im Repository.</summary>
    internal static IReadOnlyList<int> TaxYears() => [.. Result.Value.Years.Select(year => year.TaxYear)];

    /// <summary>Ergebnis eines Steuerjahrs, für die Tests zum Inhalt des Katalogs.</summary>
    internal static CatalogYearResult YearOf(int year) => Result.Value.Years.Single(result => result.TaxYear == year);

    /// <summary>Quellen aus dem Register eines Steuerjahrs, für die Archivtests.</summary>
    internal static IReadOnlyList<SourceEntry> SourcesOf(int year) =>
        YearOf(year).Sources?.Sources
            ?? throw new InvalidOperationException($"Das Quellenregister {year} ist nicht lesbar; siehe catalog validate.");

    [Fact]
    public void Catalog_in_the_repository_is_valid()
    {
        var issues = Result.Value.Issues;

        Assert.True(issues.Count == 0, string.Join(Environment.NewLine, issues));
    }

    [Fact]
    public void Catalog_covers_the_tax_years_2026_and_2027()
    {
        Assert.Equal([2026, 2027], Result.Value.Years.Select(year => year.TaxYear));
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Every_year_has_its_own_source_register(int year)
    {
        var result = Result.Value.Years.Single(candidate => candidate.TaxYear == year);

        Assert.Equal(year, result.Sources?.TaxYear);
        Assert.NotEmpty(result.Sources!.Sources);
    }

    /// <summary>
    /// Zum Gesamtjahreseinkommen der unterstützten Person zählt die erhaltene Unterstützung (TaxInfo «Unterstützungsbedürftige
    /// erwerbsunfähige Personen», Ziffer 2). Die Frage sagt das wie die Bedingung auf der Karte (Task 2.13b).
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Income_of_a_supported_person_includes_the_support(int year)
    {
        var question = Assert.Single(YearOf(year).Questions!.Questions, candidate => candidate.Id == "einkommen-unterstuetzte");

        Assert.Equal(
            "Optional. Davon hängt der Unterstützungsabzug ab. Zähle auch die Unterstützung dazu, die die Person erhält.",
            question.Help!.De);
    }

    /// <summary>
    /// Das Präfix der Quellen-ID nennt die Seite des Herausgebers (<c>be-</c> Kanton, <c>ch-</c> Bund). Darauf stützt sich die
    /// Prüfung der einseitigen Angaben (Entscheidungsprotokoll vom 2026-12-11, Task 1.8c).
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Source_prefix_names_the_side_of_the_publisher(int year)
    {
        var mismatches = SourcesOf(year)
            .Where(source => source.Id.StartsWith("be-", StringComparison.Ordinal) != source.Publisher.Contains("Kanton", StringComparison.Ordinal))
            .Select(source => $"{source.Id}: {source.Publisher}");

        Assert.Empty(mismatches);
    }
}
