using System.Text.Json;
using System.Text.Json.Nodes;

using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Katalog für die API (Task 1.9): angebotene Steuerjahre (AK-1.2), öffentlich nur vollständig verifizierte Abzüge und
/// verifizierte Parameter (AK-6.2), mit unverifizierten Angaben alles, markiert; Vertrag aus <c>TaxBear.Domain</c>.
/// </summary>
public sealed class CatalogExportTests : IDisposable
{
    /// <summary>
    /// Der ganze Testkatalog im JSON der API. Er nutzt fast alle Felder der Katalogdateien; was hier fehlt, sind interne
    /// Angaben: Notizen, Verifizierungsvermerke und vom Register alles ausser Titel, Herausgeber, Fassung und URL.
    /// </summary>
    private const string FixtureJson =
        """
        {
          "taxYear": 2099, "status": "draft", "includesUnverified": true, "taxpayerKind": "natural_person",
          "jurisdictions": { "be": { "taxKinds": ["income", "wealth"] }, "ch": { "taxKinds": ["income"] } },
          "parameters": {
            "be": [
              { "key": "testabzug.max", "kind": "cap", "unit": "CHF", "scope": "person", "value": 1000,
                "source": "be-test-merkblatt", "locator": "Ziffer 1", "verified": false },
              { "key": "testabzug.stichtag", "kind": "date", "unit": "month_day", "scope": "household", "value": "--03-31",
                "source": "be-test-wegleitung", "locator": "S. 2", "verified": false },
              { "key": "testabzug.alter", "kind": "age_limit", "unit": "years", "scope": "child",
                "source": "be-test-merkblatt", "locator": "Ziffer 2", "verified": false },
              { "key": "testabzug.anzahl", "kind": "count", "unit": "count", "scope": "household", "value": 3,
                "source": "be-test-merkblatt", "locator": "Ziffer 3", "verified": false }
            ],
            "ch": [
              { "key": "testabzug.max", "kind": "cap", "unit": "CHF", "scope": "person", "value": 0.7,
                "source": "ch-test-kreisschreiben", "locator": "Ziffer 3", "verified": false }
            ]
          },
          "deductions": [
            {
              "id": "testabzug", "type": "deduction",
              "title": { "de": "Testabzug", "fr": "Déduction test" }, "summary": { "de": "Erfundener Abzug." }, "scope": "person",
              "jurisdictions": {
                "be": { "taxKinds": ["income", "wealth"], "automatic": false, "parameters": ["testabzug.max", "testabzug.stichtag"],
                        "sources": [{ "source": "be-test-merkblatt", "locator": "Ziffer 10" }] },
                "ch": { "taxKinds": ["income"], "automatic": true, "parameters": ["testabzug.max"],
                        "sources": [{ "source": "ch-test-kreisschreiben", "locator": "Ziffer 30" }] }
              },
              "location": { "section": { "de": "Abzüge > Testabzug" }, "formField": { "de": "Formular 9, Ziffer 9.9" },
                            "guideYear": 2098, "source": "be-test-wegleitung", "locator": "S. 20" },
              "taxme": { "path": { "de": "Abzüge > Testseite" }, "detail": { "de": "Abschnitt «Testabschnitt»" },
                         "taxmeYear": 2098, "source": "be-test-taxme", "locator": "Seite «Testabzug»" },
              "assessmentItem": { "value": "9.9", "source": "be-test-wegleitung", "locator": "S. 21" },
              "conditions": [
                { "text": { "de": "Erfundene Bedingung für beide, beim Kanton bis {be:testabzug.max}." },
                  "sources": [{ "source": "be-test-merkblatt", "locator": "Ziffer 11" }, { "source": "ch-test-kreisschreiben", "locator": "Ziffer 31" }] },
                { "text": { "de": "Erfundene Bedingung nur Kanton." }, "jurisdictions": ["be"], "comparison": "one_sided",
                  "sources": [{ "source": "be-test-merkblatt", "locator": "Ziffer 12" }] }
              ],
              "documents": [
                { "text": { "de": "Erfundener Beleg." }, "sources": [{ "source": "be-test-wegleitung", "locator": "S. 22" }] }
              ],
              "messages": { "bitte_pruefen": { "de": "Erfundener Hinweis." } },
              "calculations": { "summe": { "de": "Erfundene Summe {betrag}, höchstens {hoechstbetrag}.", "fr": "Somme inventée {betrag}, au plus {hoechstbetrag}." } },
              "tips": { "frueher_einzahlen": { "text": { "de": "Erfundener Tipp." },
                        "sources": [{ "source": "be-test-merkblatt", "locator": "Ziffer 16" }, { "source": "ch-test-kreisschreiben", "locator": "Ziffer 32" }] } },
              "verified": false,
              "differenceReasons": ["tax_kinds", "parameter_values"]
            },
            {
              "id": "test-checkliste", "type": "checklist",
              "title": { "de": "Testcheckliste" }, "summary": { "de": "Erfundene Checkliste." }, "scope": "person",
              "jurisdictions": {
                "be": { "taxKinds": ["income"], "automatic": false, "sources": [{ "source": "be-test-wegleitung", "locator": "S. 23" }] }
              },
              "items": [
                { "id": "posten-a", "title": { "de": "Posten A" }, "text": { "de": "Erfundener Posten." }, "jurisdictions": ["be"],
                  "sources": [{ "source": "be-test-merkblatt", "locator": "Ziffer 13" }],
                  "details": [{ "text": { "de": "Erfundene Einzelangabe zum Posten." }, "sources": [{ "source": "be-test-merkblatt", "locator": "Ziffer 15" }] }],
                  "documents": [{ "text": { "de": "Erfundener Beleg zum Posten." }, "sources": [{ "source": "be-test-wegleitung", "locator": "S. 24" }] }] }
              ],
              "verified": false,
              "differenceReasons": ["jurisdictions"]
            }
          ],
          "cards": [ { "id": "einstieg", "title": { "de": "Einstieg" } }, { "id": "personen", "title": { "de": "Personen" } },
                     { "id": "kinder", "title": { "de": "Kinder" } }, { "id": "abschluss", "title": { "de": "Abschluss" } } ],
          "questions": [
            { "id": "zivilstand", "card": "einstieg", "type": "choice", "text": { "de": "Zivilstand?" }, "help": { "de": "Erfundene Hilfe." },
              "target": "household.marital_status",
              "options": [ { "value": "single", "text": { "de": "ledig" } }, { "value": "married", "text": { "de": "verheiratet" } } ],
              "allowUnknown": false },
            { "id": "erwerb", "card": "personen", "type": "multi_choice", "text": { "de": "Erwerb?" }, "target": "person.employment", "repeat": "person",
              "options": [ { "value": "employed_main", "text": { "de": "angestellt" } }, { "value": "self_employed_main", "text": { "de": "selbständig" } } ] },
            { "id": "kinder", "card": "einstieg", "type": "list", "text": { "de": "Kinder?" }, "target": "household.children" },
            { "id": "kind-jahrgang", "card": "kinder", "type": "year", "text": { "de": "Jahrgang?" }, "target": "child.birth_year", "repeat": "child",
              "input": { "min": 1900, "max": 2099 }, "allowUnknown": true, "showIf": { "exists": { "field": "household.children" } } },
            { "id": "quellensteuer", "card": "abschluss", "type": "yes_no", "text": { "de": "Quellensteuer?" }, "target": "household.withholding_tax",
              "showIf": { "and": [
                { "any": { "list": "household.children", "where": { "greaterThan": { "field": "child.age", "param": "be:testabzug.alter" } } } },
                { "not": { "any": { "list": "household.children", "where": { "lessThan": { "field": "child.age", "param": "be:testabzug.alter" } } } } },
                { "or": [
                  { "equals": { "field": "household.marital_status", "value": "married" } },
                  { "in": { "field": "household.marital_status", "values": ["single"] } } ] } ] } },
            { "id": "unterstuetzte", "card": "abschluss", "type": "list", "text": { "de": "Unterstützte Personen?" }, "target": "household.supported_persons",
              "showIf": { "or": [
                { "any": { "list": "household.persons", "where": { "in": { "field": "person.employment", "values": ["self_employed_main"] } } } },
                { "count": { "list": "household.children", "atLeast": 2 } },
                { "count": { "list": "household.children", "where": { "exists": { "field": "child.birth_year" } }, "atLeast": "be:testabzug.anzahl" } },
                { "equals": { "field": "household.withholding_tax", "value": true } } ] } }
          ],
          "exits": [
            { "id": "test-ende", "card": "abschluss",
              "condition": { "and": [
                { "equals": { "field": "household.withholding_tax", "value": true } },
                { "exists": { "field": "household.supported_persons" } } ] },
              "text": { "de": "Erfundener Hinweis." }, "source": { "source": "be-test-merkblatt", "locator": "Ziffer 1" } }
          ],
          "sources": [
            { "id": "be-test-wegleitung", "title": "Testwegleitung", "publisher": "Testverwaltung", "version": "Ausgabe 2098",
              "url": "https://example.invalid/wegleitung.pdf" },
            { "id": "be-test-merkblatt", "title": "Testmerkblatt", "publisher": "Testverwaltung", "version": "Fassung 2099",
              "url": "https://example.invalid/merkblatt.html" },
            { "id": "ch-test-kreisschreiben", "title": "Testkreisschreiben", "publisher": "Testamt", "version": "Nr. 99",
              "url": "https://example.invalid/kreisschreiben.pdf" },
            { "id": "be-test-taxme", "title": "Testanwendung", "publisher": "Testverwaltung", "version": "Testversion 2098",
              "url": "https://example.invalid/taxme/demo.jsf" }
          ]
        }
        """;

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Unverified_export_contains_the_whole_catalog_without_internal_details()
    {
        var json = Serialize(Export(includeUnverified: true));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(FixtureJson), JsonNode.Parse(json)), json);
    }

    [Fact]
    public void Public_export_of_an_unverified_catalog_contains_no_deductions_and_no_parameters()
    {
        var catalog = Export(includeUnverified: false);

        Assert.False(catalog.IncludesUnverified);
        Assert.Empty(catalog.Deductions);
        Assert.All(catalog.Parameters.Values, Assert.Empty);
        Assert.Null(catalog.DataAsOf);

        // Die Fragen und Enden haben keine Verifizierung und kommen immer vollständig mit, die Enden mit ihrer Quelle.
        Assert.Equal(6, catalog.Questions.Count);
        Assert.Equal(4, catalog.Cards.Count);
        Assert.All(catalog.Cards, card => Assert.Null(card.Topics));
        Assert.Equal("test-ende", Assert.Single(catalog.Exits).Id);
        Assert.Equal(["be-test-merkblatt"], catalog.Sources.Select(source => source.Id));
    }

    /// <summary>Der Text einer Themenwahl kommt mit der Karte (Task 3.2).</summary>
    [Fact]
    public void Topic_text_is_exported_with_its_card()
    {
        fixture.Replace("questions.yaml", "    title: { de: \"Abschluss\" }\n", "    title: { de: \"Abschluss\" }\n    topics: { de: \"Was trifft zu?\" }\n");

        var card = Export(includeUnverified: false).Cards.Single(card => card.Id == "abschluss");

        Assert.Equal(new CatalogText("Was trifft zu?"), card.Topics);
    }

    /// <summary>AK-6.2: Ist nur ein Teil verifiziert, fehlt der ganze Abzug.</summary>
    [Fact]
    public void Deduction_without_all_its_parameters_verified_stays_hidden()
    {
        fixture.VerifyDeduction("testabzug");
        fixture.VerifyParameter("be", "testabzug.max");
        fixture.VerifyParameter("ch", "testabzug.max");

        Assert.Empty(Export(includeUnverified: false).Deductions);
        Assert.False(Export(includeUnverified: true).Deductions.Single(deduction => deduction.Id == "testabzug").Verified);
    }

    [Fact]
    public void Deduction_with_all_its_parameters_verified_is_public()
    {
        VerifyTestDeduction();

        var catalog = Export(includeUnverified: false);

        var deduction = Assert.Single(catalog.Deductions);
        Assert.Equal("testabzug", deduction.Id);
        Assert.True(deduction.Verified);
        Assert.Equal(["testabzug.max", "testabzug.stichtag"], catalog.Parameters["be"].Select(parameter => parameter.Key));
        Assert.Equal(["testabzug.max"], catalog.Parameters["ch"].Select(parameter => parameter.Key));
        Assert.All(catalog.Parameters.Values.SelectMany(list => list), parameter => Assert.True(parameter.Verified));

        // Mit unverifizierten Angaben bleibt der Abzug verifiziert; die Checkliste ist es nicht.
        var all = Export(includeUnverified: true);
        Assert.Equal([true, false], all.Deductions.Select(entry => entry.Verified));
        Assert.False(all.Parameters["be"].Single(parameter => parameter.Key == "testabzug.alter").Verified);
    }

    [Fact]
    public void Public_export_names_only_the_sources_of_delivered_entries()
    {
        fixture.VerifyParameter("ch", "testabzug.max");

        var catalog = Export(includeUnverified: false);

        // be-test-merkblatt nennt das Ende des Fragebogens; die Quellen der unverifizierten Einträge fehlen.
        Assert.Equal(["be-test-merkblatt", "ch-test-kreisschreiben"], catalog.Sources.Select(source => source.Id));
        Assert.Equal(new CatalogSource("ch-test-kreisschreiben", "Testkreisschreiben", "Testamt", "Nr. 99", "https://example.invalid/kreisschreiben.pdf"), catalog.Sources[1]);
        Assert.Equal(["testabzug.max"], catalog.Parameters["ch"].Select(parameter => parameter.Key));
        Assert.Empty(catalog.Parameters["be"]);
    }

    /// <summary>Eine Quelle, die nur ein Tipp nennt, liefert der Export mit, damit die Tippkarte sie zeigen kann (Task 4.1b).</summary>
    [Fact]
    public void Source_named_only_by_a_tip_is_exported()
    {
        fixture.Append(
            "sources.yaml",
            """
              - id: be-test-tippquelle
                title: "Testquelle zum Tipp"
                publisher: "Testverwaltung"
                jurisdictions: [be]
                kind: merkblatt
                version: "Fassung 2099"
                url: https://example.invalid/tipp.html
                retrieved: 2099-02-01
                media_type: text/html
                size: 4000
                sha256: "4444444444444444444444444444444444444444444444444444444444444444"
                archive_file: be-test-tippquelle.html
                archive_url: null
                archive_note: "Erfunden für den Test."
                topics: [abzuege]
            """);
        fixture.Replace("deductions.yaml", "{ source: be-test-merkblatt, locator: \"Ziffer 16\" }", "{ source: be-test-tippquelle, locator: \"Ziffer 1\" }");

        var catalog = Export(includeUnverified: true);

        Assert.Equal(["be-test-tippquelle", "ch-test-kreisschreiben"], catalog.Deductions[0].Tips!["frueher_einzahlen"].Sources.Select(source => source.Source));
        Assert.Equal(new CatalogSource("be-test-tippquelle", "Testquelle zum Tipp", "Testverwaltung", "Fassung 2099", "https://example.invalid/tipp.html"), Assert.Single(catalog.Sources, source => source.Id == "be-test-tippquelle"));
    }

    /// <summary>AK-1.2: Stand der Daten ist das jüngste Verifizierungsdatum der gelieferten Einträge.</summary>
    [Fact]
    public void Data_as_of_is_the_newest_verification_date_of_the_delivered_entries()
    {
        fixture.VerifyParameter("be", "testabzug.max", "2099-06-01");
        fixture.VerifyParameter("be", "testabzug.stichtag", "2099-06-02");
        fixture.VerifyParameter("ch", "testabzug.max", "2099-06-03");
        fixture.VerifyDeduction("testabzug", "2099-06-20");

        Assert.Equal("2099-06-20", Export(includeUnverified: false).DataAsOf);
        Assert.Equal("2099-06-20", Export(includeUnverified: true).DataAsOf);
    }

    [Fact]
    public void Data_as_of_ignores_entries_that_are_not_delivered()
    {
        // Der Abzug ist verifiziert, aber nicht alle seine Parameter: Öffentlich fehlt er, sein Datum zählt nicht.
        fixture.VerifyParameter("ch", "testabzug.max", "2099-06-03");
        fixture.VerifyDeduction("testabzug", "2099-06-20");

        Assert.Equal("2099-06-03", Export(includeUnverified: false).DataAsOf);
        Assert.Equal("2099-06-20", Export(includeUnverified: true).DataAsOf);
    }

    [Fact]
    public void Draft_years_are_offered_only_with_unverified_entries()
    {
        var result = Validate(fixture);

        Assert.Empty(CatalogExport.OfferedYears(result, includeUnverified: false));
        Assert.Equal([CatalogFixture.Year], CatalogExport.OfferedYears(result, includeUnverified: true).Select(year => year.TaxYear));
    }

    [Fact]
    public void Published_years_are_offered()
    {
        fixture.Publish();
        var result = Validate(fixture);

        Assert.Equal([CatalogFixture.Year], CatalogExport.OfferedYears(result, includeUnverified: false).Select(year => year.TaxYear));
        Assert.Equal("published", CatalogExport.Export(result.Years.Single(), includeUnverified: false).Status);
    }

    /// <summary>
    /// Spec 002, AK-1.3: Ein Steuerjahr ohne Fragekarten bietet TaxBear nie an, weder veröffentlicht noch als Entwurf im
    /// Demo-Modus; wer es wählte, käme ohne eine Frage zu einer leeren Auswertung.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Years_without_question_cards_are_never_offered(bool published)
    {
        fixture.Write("questions.yaml", "cards: []\nquestions: []");
        if (published)
        {
            fixture.Publish();
        }

        var result = Validate(fixture);

        Assert.Equal(published ? "published" : "draft", result.Years.Single().Catalog?.Status);
        Assert.Empty(Assert.Single(result.Years).Questions!.Cards);
        Assert.Empty(CatalogExport.OfferedYears(result, includeUnverified: false));
        Assert.Empty(CatalogExport.OfferedYears(result, includeUnverified: true));
    }

    [Fact]
    public void Offered_year_carries_status_and_data_as_of()
    {
        VerifyTestDeduction();
        fixture.Publish();

        Assert.Equal(new OfferedTaxYear(CatalogFixture.Year, "published", "2099-06-30"), CatalogExport.Offered(Export(includeUnverified: false)));
    }

    /// <summary>Der Client liest das JSON mit demselben Vertrag; der Weg hin und zurück verliert nichts.</summary>
    [Fact]
    public void Json_survives_the_round_trip_through_the_contract()
    {
        var json = Serialize(Export(includeUnverified: true));

        var read = JsonSerializer.Deserialize(json, CatalogContractJsonContext.Default.TaxYearCatalog);

        Assert.NotNull(read);
        Assert.Equal(json, Serialize(read));
    }

    /// <summary>
    /// Der Client liest zuerst den Katalog ohne Abzüge und die Abzüge erst für die Auswertung (Task 5.4b); zusammen ergeben
    /// die beiden Lesesichten genau den Katalog.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Questionnaire_and_deductions_parts_make_up_the_catalog(bool includeUnverified)
    {
        VerifyTestDeduction();
        var json = Serialize(Export(includeUnverified));

        var (questionnaire, deductions) = ReadParts(json);

        Assert.NotEmpty(deductions);
        Assert.NotEmpty(questionnaire.Questions);
        Assert.Equal(json, Serialize(questionnaire.With(deductions)));
    }

    /// <summary>Liest die beiden Lesesichten des Clients aus dem JSON der API.</summary>
    internal static (CatalogQuestionnairePart Questionnaire, IReadOnlyList<CatalogDeduction> Deductions) ReadParts(string json)
    {
        var questionnaire = JsonSerializer.Deserialize(json, CatalogContractJsonContext.Default.CatalogQuestionnairePart);
        var deductions = JsonSerializer.Deserialize(json, CatalogContractJsonContext.Default.CatalogDeductionsPart);
        Assert.NotNull(questionnaire);
        Assert.NotNull(deductions);
        return (questionnaire, deductions.Deductions);
    }

    [Fact]
    public void Export_requires_a_complete_catalog()
    {
        fixture.Delete("questions.yaml");
        var year = Validate(fixture).Years.Single();

        var exception = Assert.Throws<InvalidOperationException>(() => CatalogExport.Export(year, includeUnverified: true));

        Assert.Equal("Der Katalog 2099 ist unvollständig (questions.yaml); zuerst catalog validate ausführen.", exception.Message);
    }

    internal static string Serialize(TaxYearCatalog catalog) =>
        JsonSerializer.Serialize(catalog, CatalogContractJsonContext.Default.TaxYearCatalog);

    private TaxYearCatalog Export(bool includeUnverified)
    {
        var result = Validate(fixture);
        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Issues));
        return CatalogExport.Export(result.Years.Single(), includeUnverified);
    }

    private void VerifyTestDeduction()
    {
        fixture.VerifyParameter("be", "testabzug.max");
        fixture.VerifyParameter("be", "testabzug.stichtag");
        fixture.VerifyParameter("ch", "testabzug.max");
        fixture.VerifyDeduction("testabzug");
    }
}

/// <summary>Export des Katalogs im Repository: jeder Eintrag kommt mit, öffentlich genau die vollständig verifizierten.</summary>
public sealed class RepositoryCatalogExportTests
{
    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Every_entry_is_exported_with_its_verification_and_difference_note(int taxYear)
    {
        var year = RepositoryCatalogTests.YearOf(taxYear);
        var verified = year.FullyVerifiedDeductions();

        var all = CatalogExport.Export(year, includeUnverified: true);
        var published = CatalogExport.Export(year, includeUnverified: false);

        Assert.Equal(year.Deductions!.Deductions.Select(deduction => deduction.Id), all.Deductions.Select(deduction => deduction.Id));
        Assert.All(all.Deductions, deduction => Assert.Equal(verified.Contains(deduction.Id), deduction.Verified));
        Assert.All(
            year.Deductions.Deductions,
            entry => Assert.Equal(
                DifferenceNote.Applies(year, entry),
                all.Deductions.Single(deduction => deduction.Id == entry.Id).DifferenceReasons.Count > 0));
        Assert.Equal(verified.Order(StringComparer.Ordinal), published.Deductions.Select(deduction => deduction.Id).Order(StringComparer.Ordinal));
        Assert.All(published.Parameters.Values.SelectMany(list => list), parameter => Assert.True(parameter.Verified));
    }

    /// <summary>Die Lesesichten des Clients ergeben auch für die Kataloge im Repository genau den Katalog (Task 5.4b).</summary>
    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Questionnaire_and_deductions_parts_make_up_the_catalog(int taxYear)
    {
        foreach (var includeUnverified in new[] { true, false })
        {
            var json = CatalogExportTests.Serialize(CatalogExport.Export(RepositoryCatalogTests.YearOf(taxYear), includeUnverified));

            var (questionnaire, deductions) = CatalogExportTests.ReadParts(json);

            Assert.Equal(json, CatalogExportTests.Serialize(questionnaire.With(deductions)));
        }
    }
}
