using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Parameter <c>parameters.&lt;steuerhoheit&gt;.yaml</c>. Im Testkatalog: be 0 testabzug.max, 1 testabzug.stichtag,
/// 2 testabzug.alter, 3 testabzug.anzahl; ch 0 testabzug.max.
/// </summary>
public sealed class ParameterValidationTests : IDisposable
{
    private const string Canton = "parameters.be.yaml";
    private const string Federal = "parameters.ch.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Keys_do_not_repeat()
    {
        fixture.Append(
            Canton,
            """
              - key: testabzug.max
                kind: cap
                unit: CHF
                scope: person
                value: 2000
                source: be-test-merkblatt
                locator: "Ziffer 9"
                verified: null
            """);

        SingleIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/4/key", "Der Schlüssel «testabzug.max» kommt mehrfach vor.");
    }

    [Fact]
    public void Source_must_be_in_the_register()
    {
        fixture.Replace(Canton, "source: be-test-wegleitung", "source: be-test-unbekannt");

        SingleIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/1/source", "Die Quelle «be-test-unbekannt» steht nicht im Register 2099 (sources.yaml).");
    }

    [Fact]
    public void Source_must_cover_the_jurisdiction()
    {
        fixture.Replace(Federal, "source: ch-test-kreisschreiben", "source: be-test-merkblatt");

        SingleIssue(fixture, CatalogIssueCode.Content, Federal, "/parameters/0/source", "Die Quelle «be-test-merkblatt» gilt laut Register für be, hier geht es um ch.");
    }

    /// <summary>AK-6.5: Ein Katalog nutzt nur Quellen aus dem Register seines eigenen Steuerjahrs.</summary>
    [Fact]
    public void Sources_come_only_from_the_register_of_the_own_tax_year()
    {
        var previous = Directory.CreateDirectory(Path.Combine(fixture.Directory, "2098"));
        foreach (var file in Directory.GetFiles(fixture.YearDirectory))
        {
            var content = File.ReadAllText(file).Replace("tax_year: 2099", "tax_year: 2098", StringComparison.Ordinal);
            File.WriteAllText(Path.Combine(previous.FullName, Path.GetFileName(file)), content);
        }

        File.AppendAllText(
            Path.Combine(previous.FullName, "sources.yaml"),
            """
              - id: be-nur-2098
                title: "Quelle nur im Register 2098"
                publisher: "Testverwaltung"
                jurisdictions: [be]
                kind: merkblatt
                version: "Fassung 2098"
                url: https://example.invalid/nur-2098.pdf
                retrieved: 2098-03-01
                media_type: application/pdf
                size: 4000
                sha256: "4444444444444444444444444444444444444444444444444444444444444444"
                archive_file: be-nur-2098.pdf
                archive_url: null
                archive_note: "Erfunden für den Test."
                topics: [abzuege]

            """.ReplaceLineEndings("\n"));
        fixture.Replace(Canton, "source: be-test-wegleitung", "source: be-nur-2098");

        SingleIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/1/source", "Die Quelle «be-nur-2098» steht nicht im Register 2099");
    }

    [Theory]
    [InlineData("\"--02-30\"")]
    [InlineData("331")]
    public void Month_and_day_are_a_valid_date_in_quotes(string value)
    {
        fixture.Replace(Canton, "value: \"--03-31\"", $"value: {value}");

        SingleIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/1/value", "Bei der Einheit month_day steht der Wert als gültiges --MM-TT");
    }

    [Fact]
    public void Amounts_are_numbers_without_quotes()
    {
        fixture.Replace(Canton, "value: 1000", "value: \"1000\"");

        SingleIssue(fixture, CatalogIssueCode.Schema, Canton, "/parameters/0/value", "Der Wert «1000» hat nicht die erwartete Form");
    }

    [Fact]
    public void Values_are_not_negative()
    {
        fixture.Replace(Canton, "value: 1000", "value: -5");

        SingleIssue(fixture, CatalogIssueCode.Schema, Canton, "/parameters/0/value", "Die Zahl -5 ist kleiner als 0.");
    }

    [Fact]
    public void Calendar_years_are_whole_numbers()
    {
        fixture.Replace(Canton, "unit: month_day\n    scope: household\n    value: \"--03-31\"", "unit: calendar_year\n    scope: household\n    value: 2098.5");

        SingleIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/1/value", "Bei der Einheit calendar_year ist der Wert eine ganze Zahl.");
    }

    /// <summary>Stufen wie die Pflegestufe sind ganze Zahlen (Entscheidungsprotokoll vom 2026-12-11).</summary>
    [Theory]
    [InlineData("3", true)]
    [InlineData("3.5", false)]
    public void Levels_are_whole_numbers(string value, bool valid)
    {
        fixture.Replace(Canton, "kind: cap\n    unit: CHF\n    scope: person\n    value: 1000", $"kind: threshold\n    unit: level\n    scope: person\n    value: {value}");

        if (valid)
        {
            Valid(fixture);
        }
        else
        {
            SingleIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/0/value", "Bei der Einheit level ist der Wert eine ganze Zahl.");
        }
    }

    /// <summary>Folgefehler in questions.yaml: Die Anzeigebedingungen vergleichen child.age (years) mit diesem Parameter.</summary>
    [Fact]
    public void Age_limit_has_the_unit_years()
    {
        fixture.Replace(Canton, "kind: age_limit\n    unit: years", "kind: age_limit\n    unit: count");

        HasIssue(fixture, CatalogIssueCode.Content, Canton, "/parameters/2/unit", "Zur Art age_limit gehört die Einheit years.");
        HasIssue(fixture, CatalogIssueCode.Content, "questions.yaml", "/questions/4/show_if/and/0/any/where/greater_than/param", "Der Parameter be:testabzug.alter hat die Einheit count");
    }

    [Theory]
    [InlineData("kind: date\n    unit: month_day", "kind: cap\n    unit: month_day", 1, "Die Einheit month_day gehört zur Art date.")]
    [InlineData("kind: cap\n    unit: CHF\n    scope: person\n    value: 1000", "kind: date\n    unit: CHF\n    scope: person\n    value: 1000", 0, "Zur Art date gehören die Einheiten month_day und calendar_year.")]
    [InlineData("kind: cap\n    unit: CHF\n    scope: person\n    value: 1000", "kind: percent\n    unit: CHF\n    scope: person\n    value: 1000", 0, "Zur Art percent gehört die Einheit percent.")]
    public void Kind_and_unit_fit_together(string old, string replacement, int index, string message)
    {
        fixture.Replace(Canton, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Content, Canton, $"/parameters/{index}/unit", message);
    }

    [Fact]
    public void Unknown_unit_is_reported()
    {
        fixture.Replace(Federal, "unit: CHF", "unit: EUR");

        SingleIssue(fixture, CatalogIssueCode.Schema, Federal, "/parameters/0/unit", "Der Wert «EUR» ist nicht erlaubt.");
    }

    [Fact]
    public void Key_has_parts_separated_by_points()
    {
        fixture.Replace(Federal, "key: testabzug.max", "key: Testabzug-Max");

        SingleIssue(fixture, CatalogIssueCode.Schema, Federal, "/parameters/0/key", "Teile aus Kleinbuchstaben, Ziffern und Unterstrichen, getrennt durch Punkte");
    }
}
