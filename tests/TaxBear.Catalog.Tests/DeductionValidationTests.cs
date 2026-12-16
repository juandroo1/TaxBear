using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>Abzüge, Hinweise und Checklisten <c>deductions.yaml</c>. Im Testkatalog: 0 testabzug, 1 test-checkliste.</summary>
public sealed class DeductionValidationTests : IDisposable
{
    private const string Deductions = "deductions.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Ids_do_not_repeat()
    {
        fixture.Replace(Deductions, "id: test-checkliste", "id: testabzug");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/id", "Die ID «testabzug» kommt mehrfach vor.");
    }

    [Fact]
    public void Checklist_needs_items()
    {
        fixture.Replace(Deductions, "type: deduction", "type: checklist");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0", "Eine Checkliste braucht Posten (items).");
    }

    [Fact]
    public void Only_checklists_have_items()
    {
        fixture.Replace(Deductions, "type: checklist", "type: hint");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items", "Posten (items) gibt es nur bei Checklisten (type: checklist).");
    }

    [Fact]
    public void Jurisdiction_must_be_part_of_the_catalog()
    {
        fixture.Replace(Deductions, "  ch:\n        tax_kinds: [income]", "  zh:\n        tax_kinds: [income]");

        HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/jurisdictions/zh", "Die Steuerhoheit «zh» fehlt in catalog.yaml.");
    }

    [Fact]
    public void Tax_kind_must_exist_for_the_jurisdiction()
    {
        fixture.Replace(Deductions, "tax_kinds: [income]\n        automatic: true", "tax_kinds: [income, wealth]\n        automatic: true");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/jurisdictions/ch/tax_kinds", "Die Steuerart «wealth» gibt es laut catalog.yaml bei «ch» nicht.");
    }

    [Fact]
    public void Parameters_must_exist()
    {
        fixture.Replace(Deductions, "parameters: [testabzug.max]", "parameters: [testabzug.fehlt]");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/jurisdictions/ch/parameters/0", "Den Parameter «testabzug.fehlt» gibt es in parameters.ch.yaml nicht.");
    }

    [Fact]
    public void Sources_must_cover_the_jurisdiction()
    {
        fixture.Replace(Deductions, "{ source: ch-test-kreisschreiben, locator: \"Ziffer 30\" }", "{ source: be-test-merkblatt, locator: \"Ziffer 30\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/jurisdictions/ch/sources/0/source", "Die Quelle «be-test-merkblatt» gilt laut Register für be, hier geht es um ch.");
    }

    [Fact]
    public void Location_needs_a_section_or_a_form_field()
    {
        fixture.Replace(Deductions, "      section: { de: \"Abzüge > Testabzug\" }\n      form_field: { de: \"Formular 9, Ziffer 9.9\" }\n", string.Empty);

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/location", "Der Ort braucht einen Abschnitt (section), eine Ziffer im Formular (form_field) oder beides.");
    }

    [Fact]
    public void Location_with_only_a_form_field_is_valid()
    {
        fixture.Replace(Deductions, "      section: { de: \"Abzüge > Testabzug\" }\n", string.Empty);

        Valid(fixture);
    }

    /// <summary>AK-3.2: Der Ort stammt aus der Wegleitung des Steuerjahrs oder, solange sie fehlt, des Vorjahrs.</summary>
    [Theory]
    [InlineData(2099, true)]
    [InlineData(2098, true)]
    [InlineData(2097, false)]
    [InlineData(2100, false)]
    public void Guide_is_from_the_tax_year_or_the_year_before(int guideYear, bool valid)
    {
        fixture.Replace(Deductions, "guide_year: 2098", $"guide_year: {guideYear}");

        if (valid)
        {
            Valid(fixture);
        }
        else
        {
            SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/location/guide_year", "Die Wegleitung ist die des Steuerjahrs 2099 oder, solange sie fehlt, des Vorjahrs (AK-3.2).");
        }
    }

    [Fact]
    public void Location_comes_from_a_guide()
    {
        fixture.Replace(Deductions, "source: be-test-wegleitung\n      locator: \"S. 20\"", "source: be-test-merkblatt\n      locator: \"S. 20\"");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/location/source", "Der Ort in der Steuererklärung stammt aus einer Wegleitung; «be-test-merkblatt» ist ein Dokument der Art merkblatt.");
    }

    [Fact]
    public void Location_comes_from_a_guide_of_the_canton()
    {
        fixture.Replace(Deductions, "source: be-test-wegleitung\n      locator: \"S. 20\"", "source: ch-test-kreisschreiben\n      locator: \"S. 20\"");

        HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/location/source", "Die Quelle «ch-test-kreisschreiben» gilt laut Register für ch, hier geht es um be.");
    }

    /// <summary>Ort in TaxMe-Online (Task 7.6): Pfad, Jahr, Quelle und Fundstelle sind Pflicht, Abschnitt oder Feld nicht.</summary>
    [Theory]
    [InlineData("      path: { de: \"Abzüge > Testseite\" }\n", "", "/deductions/0/taxme", "Das Pflichtfeld «path» fehlt.")]
    [InlineData("      taxme_year: 2098\n", "", "/deductions/0/taxme", "Das Pflichtfeld «taxme_year» fehlt.")]
    [InlineData("      source: be-test-taxme\n", "", "/deductions/0/taxme", "Das Pflichtfeld «source» fehlt.")]
    [InlineData("      locator: \"Seite «Testabzug»\"\n", "", "/deductions/0/taxme", "Das Pflichtfeld «locator» fehlt.")]
    [InlineData("      taxme_year: 2098\n", "      taxme_year: 2098\n      guide_year: 2098\n", "/deductions/0/taxme/guide_year", "Das Feld «guide_year» ist hier nicht vorgesehen.")]
    public void Taxme_has_a_path_a_year_and_a_source(string old, string replacement, string pointer, string message)
    {
        fixture.Replace(Deductions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, pointer, message);
    }

    [Fact]
    public void Taxme_without_detail_is_valid()
    {
        fixture.Replace(Deductions, "      detail: { de: \"Abschnitt «Testabschnitt»\" }\n", string.Empty);

        Valid(fixture);
    }

    /// <summary>AK-3.2: Der Ort in TaxMe-Online stammt aus TaxMe-Online des Steuerjahrs oder, solange es fehlt, des Vorjahrs.</summary>
    [Theory]
    [InlineData(2099, true)]
    [InlineData(2098, true)]
    [InlineData(2097, false)]
    [InlineData(2100, false)]
    public void Taxme_is_from_the_tax_year_or_the_year_before(int taxmeYear, bool valid)
    {
        fixture.Replace(Deductions, "taxme_year: 2098", $"taxme_year: {taxmeYear}");

        if (valid)
        {
            Valid(fixture);
        }
        else
        {
            SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/taxme/taxme_year", "TaxMe-Online ist das des Steuerjahrs 2099 oder, solange es fehlt, des Vorjahrs (AK-3.2).");
        }
    }

    [Fact]
    public void Taxme_comes_from_an_application()
    {
        fixture.Replace(Deductions, "source: be-test-taxme", "source: be-test-wegleitung");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/taxme/source", "Der Ort in TaxMe-Online stammt aus Bildschirmfotos der Anwendung (Art anwendung); «be-test-wegleitung» ist ein Dokument der Art wegleitung.");
    }

    [Fact]
    public void Taxme_comes_from_a_source_of_the_canton()
    {
        fixture.Replace(Deductions, "source: be-test-taxme", "source: ch-test-kreisschreiben");

        HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/taxme/source", "Die Quelle «ch-test-kreisschreiben» gilt laut Register für ch, hier geht es um be.");
    }

    [Fact]
    public void Statement_jurisdictions_belong_to_the_deduction()
    {
        fixture.Replace(Deductions, "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be]", "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be, ch]");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items/0/jurisdictions", "Der Abzug gilt nicht für «ch».");
    }

    [Fact]
    public void Statement_sources_cover_its_jurisdictions()
    {
        fixture.Replace(Deductions, "{ source: be-test-merkblatt, locator: \"Ziffer 12\" }", "{ source: ch-test-kreisschreiben, locator: \"Ziffer 12\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/sources/0/source", "Die Quelle «ch-test-kreisschreiben» gilt laut Register für ch, hier geht es um be.");
    }

    /// <summary>
    /// Jede Steuerhoheit einer Angabe braucht eine Quelle, die das Register für sie führt; eine Quelle für beide genügt
    /// (Entscheidungsprotokoll vom 2026-12-11, Task 1.8b).
    /// </summary>
    [Theory]
    [InlineData("{ source: ch-test-kreisschreiben, locator: \"Ziffer 31\" }", "/deductions/0/conditions/0/sources")]
    [InlineData("{ source: be-test-wegleitung, locator: \"S. 22\" }", "/deductions/0/documents/0/sources")]
    [InlineData("{ source: ch-test-kreisschreiben, locator: \"Ziffer 32\" }", "/deductions/0/tips/frueher_einzahlen/sources")]
    public void Each_jurisdiction_of_a_statement_needs_a_source(string source, string pointer)
    {
        fixture.Replace(Deductions, source, "{ source: be-test-merkblatt, locator: \"Ziffer 99\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, pointer, "Für «ch» nennt die Angabe keine Quelle, die laut Register für diese Steuerhoheit gilt.");
    }

    /// <summary>Eine unbekannte Quelle meldet der Lader einmal, ohne zusätzlich die fehlende Quelle der Steuerhoheit.</summary>
    [Theory]
    [InlineData("Ziffer 31", "/deductions/0/conditions/0/sources/1/source")]
    [InlineData("Ziffer 32", "/deductions/0/tips/frueher_einzahlen/sources/1/source")]
    public void Unknown_statement_source_is_reported_once(string locator, string pointer)
    {
        fixture.Replace(Deductions, $"{{ source: ch-test-kreisschreiben, locator: \"{locator}\" }}", $"{{ source: ch-test-unbekannt, locator: \"{locator}\" }}");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, pointer, "Die Quelle «ch-test-unbekannt» steht nicht im Register 2099 (sources.yaml).");
    }

    /// <summary>Tipps fürs nächste Jahr haben einen Schlüssel in snake_case, einen Text und Quellen mit Fundstelle (Task 4.1b).</summary>
    [Theory]
    [InlineData("frueher_einzahlen:", "frueher-einzahlen:", "/deductions/0/tips/frueher-einzahlen", "Das Feld «frueher-einzahlen» ist hier nicht vorgesehen.")]
    [InlineData("        text: { de: \"Erfundener Tipp.\" }\n", "", "/deductions/0/tips/frueher_einzahlen", "Das Pflichtfeld «text» fehlt.")]
    [InlineData("{ source: ch-test-kreisschreiben, locator: \"Ziffer 32\" }", "{ source: ch-test-kreisschreiben }", "/deductions/0/tips/frueher_einzahlen/sources/1", "Das Pflichtfeld «locator» fehlt.")]
    [InlineData("        text: { de: \"Erfundener Tipp.\" }\n", "        text: { de: \"Erfundener Tipp.\" }\n        note: \"Neu.\"\n", "/deductions/0/tips/frueher_einzahlen/note", "Das Feld «note» ist hier nicht vorgesehen.")]
    public void Tips_have_a_key_a_text_and_sources(string old, string replacement, string pointer, string message)
    {
        fixture.Replace(Deductions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, pointer, message);
    }

    [Fact]
    public void Tip_needs_sources()
    {
        fixture.Replace(
            Deductions,
            "        sources:\n          - { source: be-test-merkblatt, locator: \"Ziffer 16\" }\n          - { source: ch-test-kreisschreiben, locator: \"Ziffer 32\" }\n",
            string.Empty);

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/0/tips/frueher_einzahlen", "Das Pflichtfeld «sources» fehlt.");
    }

    [Fact]
    public void Checklist_for_canton_and_confederation_is_valid()
    {
        fixture.ChecklistForCantonAndConfederation();

        Valid(fixture);
    }

    /// <summary>Posten, Einzelangaben und Belege eines Postens brauchen je Steuerhoheit eine Quelle wie Bedingungen (Task 1.8b).</summary>
    [Theory]
    [InlineData("Ziffer 13", "/deductions/1/items/0/sources")]
    [InlineData("Ziffer 15", "/deductions/1/items/0/details/0/sources")]
    [InlineData("S. 24", "/deductions/1/items/0/documents/0/sources")]
    public void Each_jurisdiction_of_a_checklist_item_needs_a_source(string locator, string pointer)
    {
        fixture.ChecklistForCantonAndConfederation();
        fixture.Replace(Deductions, $"{{ source: be-test-wegleitung, locator: \"{locator}\" }}", $"{{ source: be-test-merkblatt, locator: \"{locator}\" }}");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, pointer, "Für «ch» nennt die Angabe keine Quelle, die laut Register für diese Steuerhoheit gilt.");
    }

    [Fact]
    public void Checklist_item_ids_do_not_repeat()
    {
        fixture.Replace(
            Deductions,
            "locator: \"S. 24\" }\n",
            "locator: \"S. 24\" }\n      - id: posten-a\n        title: { de: \"Posten B\" }\n        text: { de: \"Zweiter Posten.\" }\n        sources:\n          - { source: be-test-merkblatt, locator: \"Ziffer 14\" }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items/1/id", "Die ID «posten-a» kommt in dieser Checkliste mehrfach vor.");
    }

    /// <summary>Einzelangaben eines Postens prüft <c>catalog validate</c> wie Bedingungen (Entscheidungsprotokoll vom 2026-12-11).</summary>
    [Fact]
    public void Checklist_item_details_belong_to_the_item_jurisdictions()
    {
        fixture.Replace(Deductions, "{ de: \"Erfundene Einzelangabe zum Posten.\" }", "{ de: \"Erfundene Einzelangabe zum Posten.\" }\n            jurisdictions: [ch]");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items/0/details/0/jurisdictions", "Der Abzug gilt nicht für «ch».");
    }

    [Fact]
    public void Checklist_item_detail_sources_cover_their_jurisdictions()
    {
        fixture.Replace(Deductions, "{ source: be-test-merkblatt, locator: \"Ziffer 15\" }", "{ source: ch-test-kreisschreiben, locator: \"Ziffer 15\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items/0/details/0/sources/0/source", "Die Quelle «ch-test-kreisschreiben» gilt laut Register für ch, hier geht es um be.");
    }

    [Fact]
    public void Checklist_item_details_need_sources()
    {
        fixture.Replace(
            Deductions,
            "{ de: \"Erfundene Einzelangabe zum Posten.\" }\n            sources:\n              - { source: be-test-merkblatt, locator: \"Ziffer 15\" }\n",
            "{ de: \"Erfundene Einzelangabe zum Posten.\" }\n");

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/1/items/0/details/0", "Das Pflichtfeld «sources» fehlt.");
    }

    [Fact]
    public void Message_keys_are_snake_case()
    {
        fixture.Replace(Deductions, "bitte_pruefen:", "bitte-pruefen:");

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/0/messages/bitte-pruefen", "Das Feld «bitte-pruefen» ist hier nicht vorgesehen.");
    }

    [Theory]
    [InlineData("\"9a\"", "Der Wert «9a» hat nicht die erwartete Form: Ziffer aus Zahlen mit Punkten, z. B. 6.1, in Anführungszeichen.")]
    [InlineData("9.9", "Falscher Typ: erwartet Text, gefunden Zahl.")]
    public void Assessment_item_is_a_number_with_points_in_quotes(string value, string message)
    {
        fixture.Replace(Deductions, "value: \"9.9\"", $"value: {value}");

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/0/assessment_item/value", message);
    }

    /// <summary>AK-6.1: Werte stehen in Texten nur als Platzhalter, und der Parameter gehört zum Abzug. Geprüft wird jeder Text.</summary>
    [Theory]
    [InlineData("fr: \"Déduction test\" }", "fr: \"Déduction test {be:testabzug.alter}\" }", "/deductions/0/title/fr")]
    [InlineData("{ de: \"Erfundener Abzug.\" }", "{ de: \"Erfundener Abzug bis {be:testabzug.alter}.\" }", "/deductions/0/summary/de")]
    [InlineData("{ de: \"Abzüge > Testabzug\" }", "{ de: \"Abzüge > {be:testabzug.alter}\" }", "/deductions/0/location/section/de")]
    [InlineData("{ de: \"Formular 9, Ziffer 9.9\" }", "{ de: \"Formular 9, {be:testabzug.alter}\" }", "/deductions/0/location/form_field/de")]
    [InlineData("{ de: \"Abzüge > Testseite\" }", "{ de: \"Abzüge > {be:testabzug.alter}\" }", "/deductions/0/taxme/path/de")]
    [InlineData("{ de: \"Abschnitt «Testabschnitt»\" }", "{ de: \"Abschnitt {be:testabzug.alter}\" }", "/deductions/0/taxme/detail/de")]
    [InlineData("{ de: \"Erfundene Bedingung nur Kanton.\" }", "{ de: \"Bis {be:testabzug.alter}.\" }", "/deductions/0/conditions/1/text/de")]
    [InlineData("{ de: \"Erfundener Beleg.\" }", "{ de: \"Beleg bis {be:testabzug.alter}.\" }", "/deductions/0/documents/0/text/de")]
    [InlineData("{ de: \"Erfundener Hinweis.\" }", "{ de: \"Hinweis bis {be:testabzug.alter}.\" }", "/deductions/0/messages/bitte_pruefen/de")]
    [InlineData("{ de: \"Erfundener Tipp.\" }", "{ de: \"Tipp bis {be:testabzug.alter}.\" }", "/deductions/0/tips/frueher_einzahlen/text/de")]
    [InlineData("{ de: \"Posten A\" }", "{ de: \"Posten bis {be:testabzug.alter}\" }", "/deductions/1/items/0/title/de")]
    [InlineData("{ de: \"Erfundener Posten.\" }", "{ de: \"Posten bis {be:testabzug.alter}.\" }", "/deductions/1/items/0/text/de")]
    [InlineData("{ de: \"Erfundene Einzelangabe zum Posten.\" }", "{ de: \"Einzelangabe bis {be:testabzug.alter}.\" }", "/deductions/1/items/0/details/0/text/de")]
    [InlineData("{ de: \"Erfundener Beleg zum Posten.\" }", "{ de: \"Beleg bis {be:testabzug.alter}.\" }", "/deductions/1/items/0/documents/0/text/de")]
    public void Placeholder_parameter_is_listed_for_its_jurisdiction(string find, string replace, string pointer)
    {
        fixture.Replace(Deductions, find, replace);

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, pointer, "Platzhalter «{be:testabzug.alter}»: Der Parameter fehlt beim Abzug unter jurisdictions/be/parameters.");
    }

    [Fact]
    public void Placeholder_jurisdiction_belongs_to_the_deduction()
    {
        fixture.Replace(Deductions, "{ de: \"Erfundener Posten.\" }", "{ de: \"Posten bis {ch:testabzug.max}.\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items/0/text/de", "Platzhalter «{ch:testabzug.max}»: Der Abzug gilt nicht für «ch».");
    }

    [Fact]
    public void Placeholder_jurisdiction_belongs_to_the_statement()
    {
        fixture.Replace(Deductions, "{ de: \"Erfundene Bedingung nur Kanton.\" }", "{ de: \"Nur Kanton, bis {ch:testabzug.max}.\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/text/de", "Platzhalter «{ch:testabzug.max}»: Diese Angabe gilt nur für be.");
    }

    [Theory]
    [InlineData("{be:Testabzug.max}", "Platzhalter «{be:Testabzug.max}»: «Testabzug.max» ist kein Parameterschlüssel.")]
    [InlineData("{be:testabzug}", "Platzhalter «{be:testabzug}»: «testabzug» ist kein Parameterschlüssel.")]
    [InlineData("{be: testabzug.max}", "Geschweifte Klammern stehen nur in Platzhaltern wie {be:schluessel}.")]
    [InlineData("{BE:testabzug.max}", "Geschweifte Klammern stehen nur in Platzhaltern wie {be:schluessel}.")]
    [InlineData("{testabzug.max}", "Geschweifte Klammern stehen nur in Platzhaltern wie {be:schluessel}.")]
    [InlineData("bis 1000 }", "Geschweifte Klammern stehen nur in Platzhaltern wie {be:schluessel}.")]
    public void Placeholder_has_jurisdiction_and_key(string text, string message)
    {
        fixture.Replace(Deductions, "{ de: \"Erfundener Hinweis.\" }", $"{{ de: \"Hinweis {text}.\" }}");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/messages/bitte_pruefen/de", message);
    }

    [Fact]
    public void Calculation_keys_are_snake_case()
    {
        fixture.Replace(Deductions, "summe:", "Summe:");

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/0/calculations/Summe", "Das Feld «Summe» ist hier nicht vorgesehen.");
    }

    /// <summary>Texte für den Berechnungsweg nennen Werte der Regel als <c>{name}</c>, nie Parameter (Entscheidungsprotokoll vom 2026-12-12).</summary>
    [Theory]
    [InlineData("Summe {be:testabzug.max}.", "Texte für den Berechnungsweg nennen keine Parameter, nur Werte der Regel wie {betrag}.")]
    [InlineData("Summe {Betrag}.", "Geschweifte Klammern stehen nur in Platzhaltern wie {betrag}.")]
    [InlineData("Summe {testabzug.max}.", "Geschweifte Klammern stehen nur in Platzhaltern wie {betrag}.")]
    [InlineData("Summe {betrag }.", "Geschweifte Klammern stehen nur in Platzhaltern wie {betrag}.")]
    [InlineData("Summe bis 1000 }.", "Geschweifte Klammern stehen nur in Platzhaltern wie {betrag}.")]
    public void Calculation_placeholders_name_values_of_the_rule(string text, string message)
    {
        fixture.Replace(Deductions, "summe: { de: \"Erfundene Summe {betrag}, höchstens {hoechstbetrag}.\", fr: \"Somme inventée {betrag}, au plus {hoechstbetrag}.\" }", $"summe: {{ de: \"{text}\" }}");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/calculations/summe/de", message);
    }

    [Fact]
    public void French_calculation_uses_the_same_placeholders()
    {
        fixture.Replace(Deductions, "au plus {hoechstbetrag}.", "au plus {maximum}.");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/calculations/summe/fr", "Die französische Fassung nutzt andere Platzhalter als die deutsche.");
    }

    [Fact]
    public void Value_placeholders_stand_only_in_calculations()
    {
        fixture.Replace(Deductions, "{ de: \"Erfundener Hinweis.\" }", "{ de: \"Hinweis {betrag}.\" }");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/messages/bitte_pruefen/de", "Geschweifte Klammern stehen nur in Platzhaltern wie {be:schluessel}.");
    }

    [Fact]
    public void Title_needs_german()
    {
        fixture.Replace(Deductions, "title: { de: \"Testabzug\", fr: \"Déduction test\" }", "title: { fr: \"Déduction test\" }");

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/0/title", "Das Pflichtfeld «de» fehlt.");
    }
}
