using Bunit;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Domain.Catalog;
using TaxBear.Web.Client.Resources;
using TaxBear.Web.Components.Shared;
using TaxBear.Web.Content;

using PageTexts = TaxBear.Web.Resources.Pages;

namespace TaxBear.Web.Tests.Content;

/// <summary>Steuerjahr, Stand der Daten und Wegleitungen auf Startseite und «So funktioniert TaxBear» (Task 5.1, AK-1.2).</summary>
public sealed class OfferedYearTextTests : IDisposable
{
    private readonly ServiceProvider provider = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();

    private IStringLocalizer<PageTexts> Texts => provider.GetRequiredService<IStringLocalizer<PageTexts>>();

    private IStringLocalizer<Texts> ValueTexts => provider.GetRequiredService<IStringLocalizer<Texts>>();

    public void Dispose() => provider.Dispose();

    [Fact]
    public void Year_names_the_tax_year_and_the_year_of_the_return() =>
        Assert.Equal("Steuerjahr 2026, Steuererklärung 2027", OfferedYearText.Year(Texts, 2026));

    [Theory]
    [InlineData("published", "2027-01-15", "Stand der Daten: 15. Januar 2027")]
    [InlineData("published", null, "Stand der Daten: noch nichts verifiziert")]
    [InlineData("draft", "2027-01-15", "Entwurf, Stand der Daten: 15. Januar 2027")]
    [InlineData("draft", null, "Entwurf, Stand der Daten: noch nichts verifiziert")]
    public void Status_names_the_date_of_the_data_and_marks_drafts(string status, string? dataAsOf, string expected) =>
        Assert.Equal(expected, OfferedYearText.Status(Texts, ValueTexts, Catalog(status, dataAsOf)));

    /// <summary>Nur Wegleitungen vor dem Steuerjahr, je einmal und aufsteigend; Einträge ohne Ort zählen nicht.</summary>
    [Fact]
    public void Older_guide_years_are_those_before_the_tax_year()
    {
        Assert.Equal([2024, 2025], OfferedYearText.OlderGuideYears(Catalog("published", null, 2025, null, 2026, 2025, 2024)));
        Assert.Empty(OfferedYearText.OlderGuideYears(Catalog("published", null, 2026, null)));
    }

    /// <summary>Ebenso die Jahre von TaxMe-Online (Task 7.6), unabhängig vom Ort in der Steuererklärung.</summary>
    [Fact]
    public void Older_taxme_years_are_those_before_the_tax_year()
    {
        var catalog = Catalog("published", null) with
        {
            Deductions =
            [
                Deduction("a", 2024) with { Taxme = Taxme(2025) },
                Deduction("b", null) with { Taxme = Taxme(2026) },
                Deduction("c", null) with { Taxme = Taxme(2024) },
                Deduction("d", 2024) with { Taxme = Taxme(2025) },
                Deduction("e", 2026),
            ],
        };

        Assert.Equal([2024, 2025], OfferedYearText.OlderTaxmeYears(catalog));
        Assert.Equal([2024], OfferedYearText.OlderGuideYears(catalog));
        Assert.Empty(OfferedYearText.OlderTaxmeYears(Catalog("published", null, 2025, 2026)));
    }

    private static CatalogTaxme Taxme(int year) => new(new CatalogText("Abzüge"), null, year, "quelle", "Seite «Abzüge»");

    private static TaxYearCatalog Catalog(string status, string? dataAsOf, params int?[] guideYears) =>
        new(
            2026,
            status,
            dataAsOf,
            IncludesUnverified: status != "published",
            "natural_person",
            new Dictionary<string, CatalogJurisdiction>(StringComparer.Ordinal),
            new Dictionary<string, IReadOnlyList<CatalogParameter>>(StringComparer.Ordinal),
            [.. guideYears.Select((year, index) => Deduction($"abzug-{index}", year))],
            [],
            [],
            [],
            []);

    private static CatalogDeduction Deduction(string id, int? guideYear) =>
        new(
            id,
            "deduction",
            new CatalogText("Titel"),
            new CatalogText("Kurz"),
            "person",
            new Dictionary<string, CatalogDeductionJurisdiction>(StringComparer.Ordinal),
            guideYear is { } year ? new CatalogLocation(null, null, year, "quelle", "S. 1") : null,
            Taxme: null,
            AssessmentItem: null,
            Conditions: null,
            Documents: null,
            Items: null,
            Messages: null,
            Calculations: null,
            Tips: null,
            Verified: true,
            DifferenceReasons: []);
}

/// <summary>Angaben zum Betreiber aus <c>.env</c> (Entscheidungsprotokoll vom 2026-12-14, Task 5.1).</summary>
public sealed class OperatorInfoTests
{
    [Fact]
    public void Without_settings_the_operator_is_empty()
    {
        var info = OperatorInfo.From(Configuration([]));

        Assert.Equal(new OperatorInfo(null, null, null), info);
        Assert.True(info.IsEmpty);
    }

    [Fact]
    public void Blank_settings_count_as_missing_and_values_are_trimmed()
    {
        var info = OperatorInfo.From(Configuration(new()
        {
            [OperatorInfo.NameSetting] = "  Test Betrieb ",
            [OperatorInfo.AddressSetting] = "   ",
            [OperatorInfo.EmailSetting] = string.Empty,
        }));

        Assert.Equal(new OperatorInfo("Test Betrieb", null, null), info);
        Assert.False(info.IsEmpty);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}

/// <summary>Ein Satz mit Link an der Stelle von {0} (Task 5.1).</summary>
public sealed class LinkedTextTests : BunitContext
{
    [Fact]
    public void Link_takes_the_place_of_the_placeholder()
    {
        var text = Render<LinkedText>(parameters => parameters
            .Add(component => component.Text, "Mehr dazu unter {0}.")
            .Add(component => component.Link, "Datenschutz")
            .Add(component => component.Href, "/datenschutz"));

        text.MarkupMatches("""Mehr dazu unter <a href="/datenschutz">Datenschutz</a>.""");
        Assert.Equal("Mehr dazu unter Datenschutz.", TextOf(text));
    }

    [Fact]
    public void Without_placeholder_the_link_follows_the_text()
    {
        var text = Render<LinkedText>(parameters => parameters
            .Add(component => component.Text, "Mehr dazu:")
            .Add(component => component.Link, "Impressum")
            .Add(component => component.Href, "/impressum"));

        text.MarkupMatches("""Mehr dazu: <a href="/impressum">Impressum</a>""");
        Assert.Equal("Mehr dazu: Impressum", TextOf(text));
    }

    /// <summary>Der Text genau so, wie er erscheint; der Vergleich des Markups übergeht Leerzeichen.</summary>
    private static string TextOf(IRenderedComponent<LinkedText> text) =>
        string.Concat(text.Nodes.Select(node => node.TextContent));
}

/// <summary>
/// Ohne Quellen kein Bereich «Quellen», etwa beim Entwurf 2027 ohne Einträge im Entwicklungsmodus (Task 5.1). Die Liste
/// mit Quellen prüfen die Tests der Seite «So funktioniert TaxBear».
/// </summary>
public sealed class SourceDetailsTests : BunitContext
{
    public SourceDetailsTests() => Services.AddLocalization();

    [Fact]
    public void Without_sources_the_section_is_missing()
    {
        var details = Render<SourceDetails>(parameters => parameters.Add(component => component.Sources, []));

        details.MarkupMatches(string.Empty);
    }

    [Fact]
    public void With_sources_the_section_counts_them()
    {
        var details = Render<SourceDetails>(parameters => parameters.Add(
            component => component.Sources,
            [new CatalogSource("be-test", "Testquelle", "Testverwaltung", "Fassung 2099", "https://example.invalid/quelle.pdf")]));

        Assert.Equal("Quellen (1)", details.Find("details.year-sources > summary").TextContent);
        Assert.Single(details.FindAll("ul.source-list > li"));
    }
}
