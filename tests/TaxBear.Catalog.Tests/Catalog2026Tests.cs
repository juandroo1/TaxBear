using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Inhalt des Katalogs im Repository (Tasks 1.6 bis 1.8c, 7.1, 7.1c und 7.7): die Abzüge, Hinweise und Checklisten der
/// Abschnitte A bis M von abzuege.md für 2026, Werte nur aus Quellen des eigenen Steuerjahrs und in Texten für Nutzer nur
/// als Platzhalter.
/// </summary>
public sealed partial class Catalog2026Tests
{
    private static CatalogYearResult Year2026 => RepositoryCatalogTests.YearOf(2026);

    /// <summary>
    /// Abzug, Bezug und je Steuerhoheit die Steuerarten, bei automatischen Abzügen mit «automatic»; leer, wenn es den
    /// Abzug bei dieser Steuerhoheit nicht gibt (abzuege.md, Übersicht).
    /// </summary>
    public static TheoryData<string, string, string, string> EmploymentAndGeneralDeductions() => new()
    {
        { "fahrkosten", "person", "income", "income" },
        { "auswaertige-verpflegung", "person", "income", "income" },
        { "wochenaufenthalt", "person", "income", "income" },
        { "uebrige-berufskosten", "person", "income", "income" },
        { "berufskosten-nebenerwerb", "person", "income", "income" },
        { "weiterbildung", "person", "income", "income" },
        { "saeule-3a", "person", "income", "income" },
        { "saeule-3a-einkauf", "person", "income", "income" },
        { "pk-einkauf", "person", "income", "income" },
        { "ahv-nichterwerbstaetige", "person", "income", "income" },
        { "versicherungsabzug", "household", "income", "income" },
        { "krankheitskosten", "household", "income", "income" },
        { "behinderungskosten", "household", "income", "income" },
        { "vergabungen", "household", "income", "income" },
        { "parteibeitraege", "person", "income", "income" },
        { "schuldzinsen", "household", "income", "income" },
        { "allgemeiner-abzug", "household", "income automatic", "" },
        { "verheiratetenabzug", "household", "income wealth automatic", "income automatic" },
        { "zweiverdienerabzug", "household", "income automatic", "income automatic" },
        { "kleine-einkommen", "household", "income automatic", "" },
    };

    /// <summary>Wie <see cref="EmploymentAndGeneralDeductions"/>, für die Familie (abzuege.md, Abschnitte I bis K).</summary>
    public static TheoryData<string, string, string, string> FamilyDeductions() => new()
    {
        { "kinderabzug", "child", "income wealth", "income" },
        { "kinderdrittbetreuung", "child", "income", "income" },
        { "auswaertige-ausbildung", "child", "income", "" },
        { "alleinstehende", "household", "income", "" },
        { "unterhalt-ehegatte", "person", "income", "income" },
        { "kinderalimente", "child", "income", "income" },
        { "unterstuetzungsabzug", "supported_person", "income", "income" },
    };

    /// <summary>
    /// Wie <see cref="EmploymentAndGeneralDeductions"/>, mit der Art des Eintrags, für Selbständige: die Beiträge an die
    /// 2. Säule ausserhalb des Lohnausweises (abzuege.md, Abschnitt B) und Abschnitt L.
    /// </summary>
    public static TheoryData<string, string, string, string, string> SelfEmploymentEntries() => new()
    {
        { "bv-beitraege", "deduction", "person", "income", "income" },
        { "sozialversicherung-selbstaendige", "hint", "person", "income", "income" },
        { "checkliste-geschaeftsaufwand", "checklist", "person", "income", "income" },
    };

    /// <summary>
    /// Wie <see cref="SelfEmploymentEntries"/>, für die Grundstücke im Privatvermögen (abzuege.md, Abschnitt M): nur ein
    /// Hinweis ohne Berechnung (spec.md, Abschnitt 7; Entscheidungsprotokoll vom 2026-12-16, Task 7.7).
    /// </summary>
    public static TheoryData<string, string, string, string, string> RealEstateEntries() => new()
    {
        { "grundstueckskosten", "hint", "household", "income", "income" },
    };

    /// <summary>
    /// Werte, die nur die Wegleitung nennt, mit ihrer Fundstelle. Bis zur Wegleitung 2026 blieben sie leer; seit Task 7.1
    /// stammen sie aus ihr (CLAUDE.md, «Fachliche Korrektheit»; Entscheidungsprotokoll vom 2026-12-11 und vom 2026-12-21).
    /// </summary>
    public static TheoryData<string, string, string> ValuesFromThe2026Guide() => new()
    {
        { "be", "berufskosten.arbeitstage_vollzeit", "S. 179, 180 und 181" },
        { "be", "fahrkosten.mehraufwand_oev_stunden", "S. 178" },
        { "be", "fahrkosten.unterbruch_stunden", "S. 179" },
        { "be", "uebrige_berufskosten.privatanteil_edv_prozent", "S. 184" },
        { "be", "geschaeftsabschluss.stichtag_erster_abschluss", "S. 36" },
        { "ch", "geschaeftsabschluss.stichtag_erster_abschluss", "S. 36" },
        { "be", "buchhaltung.umsatzgrenze_vereinfacht", "S. 38" },
        { "ch", "buchhaltung.umsatzgrenze_vereinfacht", "S. 38" },
    };

    [Theory]
    [MemberData(nameof(EmploymentAndGeneralDeductions))]
    public void Employment_and_general_deductions_are_in_the_catalog(string id, string scope, string canton, string federal)
    {
        AssertEntry(id, "deduction", scope, canton, federal);
    }

    [Theory]
    [MemberData(nameof(FamilyDeductions))]
    public void Family_deductions_are_in_the_catalog(string id, string scope, string canton, string federal)
    {
        AssertEntry(id, "deduction", scope, canton, federal);
    }

    [Theory]
    [MemberData(nameof(SelfEmploymentEntries))]
    public void Self_employment_entries_are_in_the_catalog(string id, string type, string scope, string canton, string federal)
    {
        AssertEntry(id, type, scope, canton, federal);
    }

    [Theory]
    [MemberData(nameof(RealEstateEntries))]
    public void Real_estate_entries_are_in_the_catalog(string id, string type, string scope, string canton, string federal)
    {
        AssertEntry(id, type, scope, canton, federal);
    }

    /// <summary>
    /// Der Hinweis zu den Grundstücken nennt keine Werte, keine Belege und keine Ziffer der Veranlagungsverfügung; seine
    /// Angaben gelten für Kanton und Bund, den Ort nennt er nach der Wegleitung 2026 (abzuege.md, Abschnitt M;
    /// Entscheidungsprotokoll vom 2026-12-16, Task 7.7, und vom 2026-12-21, Task 7.1).
    /// </summary>
    [Fact]
    public void The_real_estate_hint_has_no_values_documents_or_assessment_item()
    {
        var hint = EntryOf("grundstueckskosten");

        Assert.All(hint.Jurisdictions.Values, jurisdiction => Assert.Empty(jurisdiction.Parameters ?? []));
        Assert.Null(hint.AssessmentItem);
        Assert.Empty(hint.Documents ?? []);
        Assert.Equal(4, (hint.Conditions ?? []).Count);
        Assert.All(hint.Conditions ?? [], condition => Assert.Equal((null, null), (condition.Jurisdictions, condition.Comparison)));
        Assert.NotNull(hint.Location);
        Assert.Equal((2026, "be-wegleitung-np-2026"), (hint.Location.GuideYear, hint.Location.Source));
        Assert.Equal("Formular 7, Ziffer 7.2", hint.Location.FormField?.De);
    }

    /// <summary>
    /// AK-3.2 mit der Wegleitung 2026 (Task 7.1): Alle Einträge ausser den zwei automatischen Abzügen nur des Kantons
    /// nennen den Ort nach der Wegleitung 2026, ohne Vermerk «gemäss Wegleitung 2025». Das gilt nun auch für den Einkauf in
    /// die Säule 3a, den die Wegleitung 2025 nicht kannte (Frage 4). Das Register 2026 hat keine Wegleitung eines früheren
    /// Jahres mehr; das Register 2027 übernimmt die Wegleitung 2026 für den Ort, solange die Wegleitung 2027 fehlt.
    /// </summary>
    [Fact]
    public void Locations_follow_the_guide_2026()
    {
        var deductions = Year2026.Deductions?.Deductions ?? [];

        Assert.Equal(
            ["allgemeiner-abzug", "kleine-einkommen"],
            deductions.Where(deduction => deduction.Location is null).Select(deduction => deduction.Id).Order(StringComparer.Ordinal));
        Assert.All(
            deductions.Select(deduction => deduction.Location).OfType<DeductionLocation>(),
            location => Assert.Equal((2026, "be-wegleitung-np-2026"), (location.GuideYear, location.Source)));

        var buyIn = EntryOf("saeule-3a-einkauf").Location!;
        Assert.Equal(
            "Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > Nachträglicher Einkauf in die Säule 3a (gebundene Vorsorge)",
            buyIn.Section?.De);
        Assert.Equal("Formular 1, Ziffer 1.1 (Beiträge an die Säule 3a / Nachträglicher Einkauf in die Säule 3a)", buyIn.FormField?.De);
        Assert.Equal("S. 192", buyIn.Locator);
        Assert.Equal(buyIn.FormField?.De, EntryOf("saeule-3a").Location?.FormField?.De);
        Assert.Null(EntryOf("saeule-3a-einkauf").Messages?.GetValueOrDefault("hinweis_ort_offen"));

        var sources = RepositoryCatalogTests.SourcesOf(2026);
        Assert.DoesNotContain(sources, source => source.Kind == "wegleitung" && GuideYear(source.Id) < 2026);
        var guide = Assert.Single(sources, source => source.Id == "be-wegleitung-np-2026");
        Assert.Contains(RepositoryCatalogTests.SourcesOf(2027), copy => copy.Id == guide.Id && copy.Sha256 == guide.Sha256);
    }

    /// <summary>
    /// Spenden (Task 7.1): Der Kanton lässt auch Spenden an die Landeskirchen, die Kirchgemeinden und die anerkannten
    /// jüdischen Gemeinden zu (StG Art. 38a Abs. 1 Bst. a mit Art. 83 Abs. 1 Bst. d), der Bund nur an die Kirchgemeinden
    /// (DBG Art. 33a mit Art. 56 Bst. c). Die zwei Angaben sind als Unterschied gekennzeichnet.
    /// </summary>
    [Fact]
    public void Donations_to_churches_differ_between_canton_and_federal()
    {
        var statements = (EntryOf("vergabungen").Conditions ?? [])
            .Where(statement => statement.Text.De.StartsWith("Ebenso abziehbar sind freiwillige Leistungen an ", StringComparison.Ordinal))
            .ToList();
        SourceReference[] canton = [new("be-stg", "Art. 38a Abs. 1 Bst. a und Art. 83 Abs. 1 Bst. d"), new("be-wegleitung-np-2026", "S. 199")];
        SourceReference[] federal = [new("ch-dbg", "Art. 33a und Art. 56 Bst. c")];

        Assert.Equal(2, statements.Count);
        Assert.Equal(["be"], statements[0].Jurisdictions ?? []);
        Assert.Equal(StatementComparison.Difference, statements[0].Comparison);
        Assert.Equal(canton, statements[0].Sources);
        Assert.Contains("Landeskirchen", statements[0].Text.De, StringComparison.Ordinal);
        Assert.Equal(["ch"], statements[1].Jurisdictions ?? []);
        Assert.Equal(StatementComparison.Difference, statements[1].Comparison);
        Assert.Equal(federal, statements[1].Sources);
        Assert.Equal("Ebenso abziehbar sind freiwillige Leistungen an die Kirchgemeinden.", statements[1].Text.De);
    }

    /// <summary>
    /// Berufskosten Nebenerwerb (Task 7.1): Grundlage der Pauschale ist beim Kanton das gesamte Einkommen aus dem
    /// Nebenerwerb, angegeben als Nettolohn (Wegleitung 2026, S. 28 und 187), beim Bund das Nettoeinkommen nach Abzug der
    /// Sozialversicherungsbeiträge. Die zwei Angaben stehen gleichwertig nebeneinander.
    /// </summary>
    [Fact]
    public void Secondary_income_basis_is_stated_for_canton_and_federal()
    {
        var conditions = EntryOf("berufskosten-nebenerwerb").Conditions ?? [];
        var index = conditions.ToList().FindIndex(statement => statement.Jurisdictions is ["be"]);

        Assert.True(index >= 0, "Die Angabe des Kantons fehlt.");
        var canton = conditions[index];
        var federal = conditions[index + 1];
        Assert.Equal("Massgebend ist das gesamte Einkommen aus dem Nebenerwerb; du gibst es als Nettolohn an.", canton.Text.De);
        Assert.Equal(StatementComparison.Equivalent, canton.Comparison);
        Assert.Equal([new SourceReference("be-wegleitung-np-2026", "S. 28 und 187")], canton.Sources);
        Assert.Equal(["ch"], federal.Jurisdictions ?? []);
        Assert.Equal(StatementComparison.Equivalent, federal.Comparison);
    }

    /// <summary>
    /// Ort in TaxMe-Online (Task 7.6 und 7.6b): Alle Einträge ausser den drei ohne eigene Stelle in TaxMe-Online nennen ihn
    /// gemäss TaxMe-Online 2026, belegt mit Bildschirmfotos der Demoversion 2026; sie ersetzt die Demoversion 2025
    /// (Entscheidungsprotokoll vom 2026-12-16). Die Texte nennen kein Jahr, weil TaxMe-Online Felder wie «Bezahlte
    /// Kinderdrittbetreuungskosten 2026» mit dem Steuerjahr beschriftet.
    /// </summary>
    [Fact]
    public void Taxme_locations_come_from_the_demo_of_taxme_online_2026()
    {
        var deductions = Year2026.Deductions?.Deductions ?? [];

        Assert.Equal(
            ["allgemeiner-abzug", "kleine-einkommen", "saeule-3a-einkauf"],
            deductions.Where(deduction => deduction.Taxme is null).Select(deduction => deduction.Id).Order(StringComparer.Ordinal));
        Assert.All(
            deductions.Select(deduction => deduction.Taxme).OfType<DeductionTaxme>(),
            taxme =>
            {
                Assert.Equal((2026, "be-taxme-online-2026"), (taxme.TaxmeYear, taxme.Source));
                Assert.DoesNotMatch(FourDigitYear(), taxme.Path.De + " " + taxme.Detail?.De);
            });

        var meals = EntryOf("auswaertige-verpflegung").Taxme!;
        Assert.Equal("Berufskosten > Auswärtige Verpflegung", meals.Path.De);
        Assert.Equal("Abschnitte «Auswärtige Verpflegung (Normalfall)» und «Auswärtige Verpflegung (Verbilligung)»", meals.Detail?.De);
        Assert.Equal("Seite «Auswärtige Verpflegung»", meals.Locator);

        var sources = RepositoryCatalogTests.SourcesOf(2026);
        var source = Assert.Single(sources, source => source.Id == "be-taxme-online-2026");
        Assert.Equal(("anwendung", "application/zip", "be-taxme-online-2026.zip"), (source.Kind, source.MediaType, source.ArchiveFile));
        Assert.DoesNotContain(sources, source => source.Id == "be-taxme-online-2025");

        // Dieselbe Quelle steht im Register 2027, damit Task 1.11 die Orte übernehmen kann, solange TaxMe-Online 2027 fehlt.
        Assert.Contains(RepositoryCatalogTests.SourcesOf(2027), copy => copy.Id == source.Id && copy.Sha256 == source.Sha256);
    }

    /// <summary>Der Katalog 2026 enthält nur die erwarteten Einträge, keinen vergessenen oder doppelten.</summary>
    [Fact]
    public void The_2026_catalog_contains_exactly_the_expected_deductions()
    {
        var expected = EmploymentAndGeneralDeductions().Select(row => row.Data.Item1)
            .Concat(FamilyDeductions().Select(row => row.Data.Item1))
            .Concat(SelfEmploymentEntries().Select(row => row.Data.Item1))
            .Concat(RealEstateEntries().Select(row => row.Data.Item1))
            .Order(StringComparer.Ordinal);

        Assert.NotNull(Year2026.Deductions);
        Assert.Equal(expected, Year2026.Deductions.Deductions.Select(deduction => deduction.Id).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Die Checkliste nennt die Posten von abzuege.md, Abschnitt L, in derselben Reihenfolge, ohne eigenen Posten für den
    /// Arbeitsraum (Frage 20), und hat Hinweise für Personengesellschaften und für die Land- und Forstwirtschaft.
    /// </summary>
    [Fact]
    public void The_business_expense_checklist_has_the_items_of_section_L_in_order()
    {
        var checklist = EntryOf("checkliste-geschaeftsaufwand");
        string[] items =
        [
            "ga-material", "ga-personal", "ga-inhaber", "ga-raum", "ga-unterhalt-leasing", "ga-fahrzeug",
            "ga-versicherungen", "ga-energie", "ga-verwaltung", "ga-werbung", "ga-sonstiges", "ga-zinsen",
            "ga-abschreibungen", "ga-rueckstellungen", "ga-wertberichtigungen", "ga-ausserordentlich", "ga-verluste",
            "ga-weiterbildung", "ga-privatanteile", "ga-nicht-abziehbar",
        ];
        string[] messages = ["hinweis_land_forstwirtschaft", "hinweis_personengesellschaft"];

        Assert.Equal(items, (checklist.Items ?? []).Select(item => item.Id));
        Assert.Equal(messages, (checklist.Messages?.Keys ?? []).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Die Einträge für Selbständige nennen nur diese Werte: den Arbeitgeberanteil ohne Personal, bei der Checkliste die
    /// Werte der Grundsätze und der Verluste. Sätze und Ansätze zeigt TaxBear nicht, sondern verweist auf die Quelle
    /// (Frage 22).
    /// </summary>
    [Theory]
    [InlineData("bv-beitraege", "be", "bv_selbstaendige.arbeitgeberanteil_ohne_personal")]
    [InlineData("bv-beitraege", "ch", "bv_selbstaendige.arbeitgeberanteil_ohne_personal")]
    [InlineData("sozialversicherung-selbstaendige", "be", "")]
    [InlineData("sozialversicherung-selbstaendige", "ch", "")]
    [InlineData("checkliste-geschaeftsaufwand", "be", "aufbewahrung.jahre buchhaltung.umsatzgrenze_vereinfacht geschaeftsabschluss.stichtag_erster_abschluss verlustvortrag.jahre")]
    [InlineData("checkliste-geschaeftsaufwand", "ch", "aufbewahrung.jahre buchhaltung.umsatzgrenze_vereinfacht geschaeftsabschluss.stichtag_erster_abschluss verlustvortrag.jahre")]
    public void Self_employment_entries_use_exactly_these_parameters(string id, string jurisdiction, string keys)
    {
        var parameters = EntryOf(id).Jurisdictions[jurisdiction].Parameters ?? [];

        Assert.Equal(keys, string.Join(' ', parameters.Order(StringComparer.Ordinal)));
    }

    /// <summary>
    /// Auf den Platzhalter einer Altersgrenze folgt ein Punkt («das {…}. Altersjahr») oder «Jahre», damit der Text den
    /// Wortlaut der Quelle übernimmt (Entscheidungsprotokoll vom 2026-12-11).
    /// </summary>
    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Age_limits_are_followed_by_an_ordinal_point_or_years(int year)
    {
        var result = RepositoryCatalogTests.YearOf(year);
        var ageLimits = result.Parameters
            .SelectMany(pair => pair.Value.Parameters
                .Where(parameter => parameter.Kind == "age_limit")
                .Select(parameter => $"{pair.Key}:{parameter.Key}"))
            .ToHashSet(StringComparer.Ordinal);

        var offending = (result.Deductions?.Deductions ?? [])
            .SelectMany(deduction => TextsOf(deduction)
                .SelectMany(text => AgeLimitsWithoutOrdinal(text, ageLimits))
                .Select(placeholder => $"{deduction.Id}: «{placeholder}»"))
            .ToList();

        Assert.True(offending.Count == 0, "Altersgrenze ohne Punkt oder «Jahre»: " + string.Join("; ", offending));
    }

    [Theory]
    [InlineData("du hast das {be:test.alter}. Lebensjahr vollendet", "")]
    [InlineData("eine Altersgrenze von {be:test.alter} Jahren", "")]
    [InlineData("noch nicht {ch:test.alter} Jahre alt", "")]
    [InlineData("du bist mindestens {be:test.alter} alt", "{be:test.alter}")]
    [InlineData("bis {ch:test.alter}", "{ch:test.alter}")]
    [InlineData("höchstens {be:test.betrag} im Jahr", "")]
    public void Age_limit_rule_finds_placeholders_without_ordinal(string text, string expected)
    {
        var ageLimits = new HashSet<string>(["be:test.alter", "ch:test.alter"], StringComparer.Ordinal);

        Assert.Equal(expected, string.Join(' ', AgeLimitsWithoutOrdinal(text, ageLimits)));
    }

    [Theory]
    [MemberData(nameof(ValuesFromThe2026Guide))]
    public void Values_only_in_the_guide_come_from_the_2026_guide(string jurisdiction, string key, string locator)
    {
        var parameter = Assert.Single(Year2026.Parameters[jurisdiction].Parameters, candidate => candidate.Key == key);

        Assert.False(IsEmpty(parameter.Value), $"{jurisdiction}:{key} hat keinen Wert.");
        Assert.Equal(("be-wegleitung-np-2026", locator), (parameter.Source, parameter.Locator));
        Assert.Null(parameter.Verified);
    }

    /// <summary>Seit der Wegleitung 2026 haben alle Parameter 2026 einen Wert (Task 7.1).</summary>
    [Fact]
    public void Every_2026_parameter_has_a_value()
    {
        var empty = Year2026.Parameters
            .SelectMany(pair => pair.Value.Parameters
                .Where(parameter => IsEmpty(parameter.Value))
                .Select(parameter => $"{pair.Key}:{parameter.Key}"))
            .ToList();

        Assert.True(empty.Count == 0, "Parameter ohne Wert: " + string.Join(", ", empty));
    }

    /// <summary>Werte des Vorjahrs sind nie Platzhalter (CLAUDE.md, «Fachliche Korrektheit»).</summary>
    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Values_never_come_from_the_guide_of_an_earlier_year(int year)
    {
        var earlierGuides = RepositoryCatalogTests.SourcesOf(year)
            .Where(source => source.Kind == "wegleitung" && GuideYear(source.Id) < year)
            .Select(source => source.Id)
            .ToHashSet(StringComparer.Ordinal);

        var offending = RepositoryCatalogTests.YearOf(year).Parameters
            .SelectMany(pair => pair.Value.Parameters.Select(parameter => (Jurisdiction: pair.Key, Parameter: parameter)))
            .Where(item => !IsEmpty(item.Parameter.Value) && earlierGuides.Contains(item.Parameter.Source))
            .Select(item => $"{item.Jurisdiction}:{item.Parameter.Key} ({item.Parameter.Source})")
            .ToList();

        Assert.True(offending.Count == 0, "Werte aus der Wegleitung eines früheren Jahres: " + string.Join(", ", offending));
    }

    /// <summary>
    /// Beträge, Prozentsätze und Fristen stehen in Texten für Nutzer nur als Platzhalter, damit jeder Wert aus einem
    /// Parameter mit Quelle kommt (Entscheidungsprotokoll vom 2026-12-11).
    /// </summary>
    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Deduction_texts_state_values_only_through_placeholders(int year)
    {
        var deductions = RepositoryCatalogTests.YearOf(year).Deductions?.Deductions ?? [];

        var literals = deductions
            .SelectMany(deduction => TextsOf(deduction).Select(text => (deduction.Id, Text: text)))
            .SelectMany(item => LiteralValue().Matches(item.Text).Select(match => $"{item.Id}: «{match.Value}»"))
            .ToList();

        Assert.True(literals.Count == 0, "Werte im Text statt als Platzhalter: " + string.Join("; ", literals));
    }

    [Theory]
    [InlineData("höchstens CHF 7000 im Jahr")]
    [InlineData("bis 3 % des Nettolohns")]
    [InlineData("mehr als 1 Stunde pro Tag")]
    [InlineData("mindestens 60 Minuten pro Tag")]
    [InlineData("die letzten 10 Jahre vor dem Einkauf")]
    [InlineData("ab 41 dB")]
    [InlineData("das 20. Lebensjahr vollendet")]
    [InlineData("vor Vollendung des 14. Altersjahres")]
    [InlineData("bis zum 18. Geburtstag")]
    [InlineData("höchstens 210 Tagespauschalen")]
    [InlineData("Fr. 7.50 im Tag")]
    public void Literal_values_are_recognized(string text)
    {
        Assert.Matches(LiteralValue(), text);
    }

    [Theory]
    [InlineData("Formular 6, Ziffer 6.1")]
    [InlineData("Beiträge an die 2. Säule oder die Säule 3a")]
    [InlineData("das Kreisschreiben Nr. 11 der ESTV")]
    [InlineData("höchstens {be:fahrkosten.max} im Jahr")]
    [InlineData("bis zum {be:kinder.volljaehrigkeit_alter}. Geburtstag")]
    [InlineData("am Ende des Steuerjahres")]
    public void References_and_placeholders_are_not_literal_values(string text)
    {
        Assert.DoesNotMatch(LiteralValue(), text);
    }

    /// <summary>
    /// AK-3.3: Den Vermerk «Kanton und Bund unterschiedlich» zeigt die App bei diesen Einträgen aus diesen Gründen, bei den
    /// übrigen nicht (abzuege.md, je Abzug «Unterschiede Kanton und Bund»; Entscheidungsprotokoll vom 2026-12-11, Task 1.8c).
    /// Einseitige und gleichwertige Angaben lösen ihn nicht aus.
    /// </summary>
    public static TheoryData<string, DifferenceReasons> DifferenceNotes() => new()
    {
        { "fahrkosten", DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "auswaertige-verpflegung", DifferenceReasons.None },
        { "wochenaufenthalt", DifferenceReasons.ParameterValues },
        { "uebrige-berufskosten", DifferenceReasons.Statements },
        { "berufskosten-nebenerwerb", DifferenceReasons.None },
        { "weiterbildung", DifferenceReasons.ParameterValues },
        { "saeule-3a", DifferenceReasons.None },
        { "saeule-3a-einkauf", DifferenceReasons.None },
        { "pk-einkauf", DifferenceReasons.None },
        { "ahv-nichterwerbstaetige", DifferenceReasons.None },
        { "versicherungsabzug", DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "krankheitskosten", DifferenceReasons.Statements },
        { "behinderungskosten", DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "vergabungen", DifferenceReasons.Statements },
        { "parteibeitraege", DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "schuldzinsen", DifferenceReasons.None },
        { "allgemeiner-abzug", DifferenceReasons.Jurisdictions },
        { "verheiratetenabzug", DifferenceReasons.TaxKinds | DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "zweiverdienerabzug", DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "kleine-einkommen", DifferenceReasons.Jurisdictions },
        { "kinderabzug", DifferenceReasons.TaxKinds | DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "kinderdrittbetreuung", DifferenceReasons.ParameterValues },
        { "auswaertige-ausbildung", DifferenceReasons.Jurisdictions },
        { "alleinstehende", DifferenceReasons.Jurisdictions },
        { "unterhalt-ehegatte", DifferenceReasons.None },
        { "kinderalimente", DifferenceReasons.Statements },
        { "unterstuetzungsabzug", DifferenceReasons.ParameterValues | DifferenceReasons.Statements },
        { "bv-beitraege", DifferenceReasons.None },
        { "sozialversicherung-selbstaendige", DifferenceReasons.None },
        { "checkliste-geschaeftsaufwand", DifferenceReasons.Statements },
        { "grundstueckskosten", DifferenceReasons.None },
    };

    [Theory]
    [MemberData(nameof(DifferenceNotes))]
    public void Difference_note_shows_only_documented_differences(string id, DifferenceReasons reasons)
    {
        var deduction = EntryOf(id);

        Assert.Equal(reasons, DifferenceNote.Reasons(Year2026, deduction));
        Assert.Equal(reasons != DifferenceReasons.None, DifferenceNote.Applies(Year2026, deduction));
    }

    /// <summary>Jeder Eintrag des Katalogs 2026 steht in <see cref="DifferenceNotes"/>, mit oder ohne Vermerk.</summary>
    [Fact]
    public void Difference_notes_cover_every_entry()
    {
        Assert.NotNull(Year2026.Deductions);
        Assert.Equal(
            Year2026.Deductions.Deductions.Select(deduction => deduction.Id).Order(StringComparer.Ordinal),
            DifferenceNotes().Select(row => row.Data.Item1).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Abzug für Verheiratete: Massgebend sind die Verhältnisse am Ende der Steuerperiode, beim Kanton für die Sozialabzüge
    /// (StG Art. 67 Abs. 3), beim Bund (DBG Art. 35 Abs. 2); die Angabe gilt deshalb für beide (Task 1.8c).
    /// </summary>
    [Fact]
    public void Year_end_rule_of_the_married_couple_deduction_applies_to_both()
    {
        var condition = Assert.Single(
            EntryOf("verheiratetenabzug").Conditions ?? [],
            statement => statement.Text.De == "Massgebend sind die Verhältnisse am Ende des Steuerjahres.");
        SourceReference[] sources = [new("be-stg", "Art. 67 Abs. 3"), new("ch-dbg", "Art. 35 Abs. 2")];

        Assert.Null(condition.Jurisdictions);
        Assert.Null(condition.Comparison);
        Assert.Equal(sources, condition.Sources);
    }

    /// <summary>
    /// Kinderabzug: Leibliche, adoptierte und Stiefkinder nennt nur das KS 30 (Ziffer 10.1). Die Angabe ist einseitig und
    /// stützt sich nur auf diese Quelle des Bundes (Task 1.8c).
    /// </summary>
    [Fact]
    public void Stepchild_rule_of_the_child_deduction_cites_only_the_federal_circular()
    {
        var condition = Assert.Single(
            EntryOf("kinderabzug").Conditions ?? [],
            statement => statement.Text.De.StartsWith("Den Kinderabzug gibt es für leibliche und adoptierte Kinder", StringComparison.Ordinal));
        SourceReference[] sources = [new("ch-ks-30", "Ziffer 10.1")];

        Assert.Equal(["ch"], condition.Jurisdictions ?? []);
        Assert.Equal(StatementComparison.OneSided, condition.Comparison);
        Assert.Equal(sources, condition.Sources);
    }

    /// <summary>
    /// Aussagen, die die Prüfung vom 2026-12-22 präzisiert hat (Task 7.1c): Eintrag, Posten der Checkliste oder leer,
    /// Teil des Textes, Steuerhoheiten, Vermerk und die Fundstelle, die die Präzisierung belegt.
    /// </summary>
    public static TheoryData<string, string, string, string, string?, string, string> PreciseStatements() => new()
    {
        { "saeule-3a", "", "stellst du den Antrag schriftlich bis am {be:quellensteuer.antrag_frist} des Folgejahres", "be", StatementComparison.Equivalent, "be-stg", "Art. 114b Abs. 1 und 3" },
        { "saeule-3a", "", "stellst du den Antrag schriftlich bis am {ch:quellensteuer.antrag_frist} des Folgejahres", "ch", StatementComparison.Equivalent, "ch-dbg", "Art. 89a Abs. 1 und 3" },
        { "krankheitskosten", "", "ein anerkannter Naturheilpraktiker verordnet hat", "ch", StatementComparison.Difference, "ch-ks-11", "Ziffern 3.2.4 und 3.2.5" },
        { "behinderungskosten", "", "gelten die Pauschalen nur für minderjährige Kinder", "be", StatementComparison.Difference, "be-taxinfo-behinderungsbedingte-kosten", "Ziffer 2.2" },
        { "behinderungskosten", "", "nach dem Kreisschreiben Nr. 11 der ESTV für minderjährige Kinder und für Kinder in beruflicher Ausbildung", "ch", StatementComparison.Difference, "ch-ks-11", "Ziffer 5.2.1" },
        { "checkliste-geschaeftsaufwand", "ga-personal", "zählen für Verpflegung und Unterkunft deine Selbstkosten", "", null, "ch-mb-n1-2007", "Ziffer 6" },
        { "checkliste-geschaeftsaufwand", "ga-fahrzeug", "Ohne Privatanteil geht es nur, wenn du nachweist", "be", StatementComparison.OneSided, "be-taxinfo-geschaeftsfahrzeug", "Ziffern 4.2 und 4.3" },
        { "checkliste-geschaeftsaufwand", "ga-rueckstellungen", "sprichst du die Rücklage vorher mit der Steuerverwaltung ab, und die Massnahmen müssen bereits eingeleitet sein", "be", StatementComparison.Difference, "be-abv", "Art. 20 und 21" },
    };

    [Theory]
    [MemberData(nameof(PreciseStatements))]
    public void Statements_name_the_limits_of_their_sources(
        string id, string item, string text, string jurisdictions, string? comparison, string source, string locator)
    {
        var entry = EntryOf(id);
        var statements = item.Length == 0
            ? entry.Conditions
            : Assert.Single(entry.Items ?? [], candidate => candidate.Id == item).Details;

        var statement = Assert.Single(statements ?? [], candidate => candidate.Text.De.Contains(text, StringComparison.Ordinal));

        Assert.Equal(jurisdictions, string.Join(' ', statement.Jurisdictions ?? []));
        Assert.Equal(comparison, statement.Comparison);
        Assert.Contains(new SourceReference(source, locator), statement.Sources);
    }

    /// <summary>
    /// Texte der Auswertung, die sagen, wo ein Betrag nicht für die Person allein gilt oder warum TaxBear nicht rechnet, und
    /// die Frage nach den Ausbildungskosten ohne Verpflegung als Beispiel (Task 6.4d).
    /// </summary>
    [Fact]
    public void Texts_of_the_usability_findings_say_what_applies()
    {
        var question = Assert.Single(Year2026.Questions!.Questions, candidate => candidate.Id == "ausbildungskosten");

        Assert.Equal(
            "Jeder Elternteil kann die Hälfte der Kosten abziehen, beide zusammen höchstens {hoechstbetrag} für dieses Kind. Eine andere Aufteilung müsst ihr nachweisen.",
            EntryOf("kinderdrittbetreuung").Calculations!["aufteilung"].De);
        Assert.Contains("Bruttolohn nach Abzug der Beiträge an AHV, IV, EO und ALV", EntryOf("saeule-3a").Messages!["hinweis_lohn_ohne_pensionskasse"].De, StringComparison.Ordinal);
        Assert.DoesNotContain("erpflegung", question.Text.De, StringComparison.Ordinal);
        Assert.Contains("Für Kindergarten- und jüngere Schulkinder zählen Schulweg und auswärtiges Essen grundsätzlich nicht.", question.Help!.De, StringComparison.Ordinal);
        Assert.Contains("Kita und Tagesschule gehören zur Kinderbetreuung", question.Help.De, StringComparison.Ordinal);
    }

    /// <summary>
    /// Die Frist für den Antrag auf nachträgliche ordentliche Veranlagung steht im Gesetz, beim Kanton und beim Bund am
    /// gleichen Tag; so zeigt die App die beiden Angaben der Säule 3a als eine (Task 7.1c).
    /// </summary>
    [Fact]
    public void Deadline_for_withholding_tax_payers_comes_from_the_tax_acts()
    {
        var canton = Assert.Single(Year2026.Parameters["be"].Parameters, candidate => candidate.Key == "quellensteuer.antrag_frist");
        var federal = Assert.Single(Year2026.Parameters["ch"].Parameters, candidate => candidate.Key == "quellensteuer.antrag_frist");
        var texts = (EntryOf("saeule-3a").Conditions ?? [])
            .Select(statement => statement.Text.De)
            .Where(text => text.Contains("quellensteuer.antrag_frist", StringComparison.Ordinal))
            .Select(text => text.Replace("{ch:", "{be:", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(("be-stg", "Art. 114b Abs. 3"), (canton.Source, canton.Locator));
        Assert.Equal(("ch-dbg", "Art. 89a Abs. 3"), (federal.Source, federal.Locator));
        Assert.Equal("--03-31", canton.Value?.GetString());
        Assert.Equal("--03-31", federal.Value?.GetString());
        Assert.Equal(2, texts.Count);
        Assert.Single(texts.Distinct(StringComparer.Ordinal));
    }

    private static void AssertEntry(string id, string type, string scope, string canton, string federal)
    {
        var deduction = EntryOf(id);

        Assert.Equal((type, scope), (deduction.Type, deduction.Scope));
        Assert.Equal(canton, Describe(deduction, "be"));
        Assert.Equal(federal, Describe(deduction, "ch"));
    }

    private static DeductionEntry EntryOf(string id)
    {
        Assert.NotNull(Year2026.Deductions);
        return Assert.Single(Year2026.Deductions.Deductions, candidate => candidate.Id == id);
    }

    /// <summary>Platzhalter einer Altersgrenze, auf die weder ein Punkt noch «Jahre» folgt.</summary>
    private static IEnumerable<string> AgeLimitsWithoutOrdinal(string text, IReadOnlySet<string> ageLimits) =>
        Placeholder().Matches(text)
            .Where(match => ageLimits.Contains($"{match.Groups["jurisdiction"].Value}:{match.Groups["key"].Value}"))
            .Where(match => !OrdinalOrYears().IsMatch(text[(match.Index + match.Length)..]))
            .Select(match => match.Value);

    private static string Describe(DeductionEntry deduction, string jurisdiction)
    {
        if (!deduction.Jurisdictions.TryGetValue(jurisdiction, out var entry))
        {
            return string.Empty;
        }

        var parts = entry.TaxKinds.ToList();
        if (entry.Automatic)
        {
            parts.Add("automatic");
        }

        return string.Join(' ', parts);
    }

    private static bool IsEmpty(JsonElement? value) => value is null || value.Value.ValueKind == JsonValueKind.Null;

    /// <summary>Jahr am Ende der ID einer Wegleitung, z. B. <c>be-wegleitung-np-2025</c>; ohne Jahr nie früher.</summary>
    private static int GuideYear(string id)
    {
        var match = TrailingYear().Match(id);
        return match.Success ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture) : int.MaxValue;
    }

    /// <summary>Alle Texte für Nutzer eines Eintrags, deutsch und französisch.</summary>
    private static IEnumerable<string> TextsOf(DeductionEntry deduction)
    {
        IEnumerable<LocalizedText?> texts =
        [
            deduction.Title,
            deduction.Summary,
            deduction.Location?.Section,
            deduction.Location?.FormField,
            deduction.Taxme?.Path,
            deduction.Taxme?.Detail,
            .. (deduction.Conditions ?? []).Select(statement => statement.Text),
            .. (deduction.Documents ?? []).Select(statement => statement.Text),
            .. deduction.Messages?.Values ?? [],
            .. deduction.Calculations?.Values ?? [],
            .. (deduction.Items ?? []).SelectMany(ItemTexts),
        ];

        return texts.OfType<LocalizedText>().SelectMany(text => new[] { text.De, text.Fr }).OfType<string>();
    }

    private static IEnumerable<LocalizedText> ItemTexts(ChecklistItem item) =>
    [
        item.Title,
        item.Text,
        .. (item.Details ?? []).Select(statement => statement.Text),
        .. (item.Documents ?? []).Select(statement => statement.Text),
    ];

    /// <summary>
    /// Betrag, Prozentsatz, Frist oder Alter als Zahl, z. B. «CHF 7000», «3 %», «1 Stunde», «20. Lebensjahr» oder
    /// «18. Geburtstag».
    /// </summary>
    [GeneratedRegex(@"(?:CHF|Fr\.)\s*\d|\d[\d'’]*(?:[.,]\d+)?\.?\s*(?:%|Prozent|Franken|Rappen|Jahren?|Monaten?|Wochen?|Tag(?:e|en)?|Tagespauschalen?|Stunden?|Minuten?|dB|km|Lebensjahr(?:es)?|Altersjahr(?:es)?|Geburtstag(?:s|es)?)(?![\p{L}\p{N}])")]
    private static partial Regex LiteralValue();

    /// <summary>Platzhalter wie im Lader (CatalogYearValidator): <c>{be:schluessel}</c> oder <c>{ch:schluessel}</c>.</summary>
    [GeneratedRegex(@"\{(?<jurisdiction>[a-z]{2}):(?<key>[^{}\s]+)\}")]
    private static partial Regex Placeholder();

    /// <summary>Was auf den Platzhalter einer Altersgrenze folgen darf: ein Punkt oder «Jahre», «Jahren».</summary>
    [GeneratedRegex(@"^(?:\.|\s+Jahren?(?![\p{L}\p{N}]))")]
    private static partial Regex OrdinalOrYears();

    [GeneratedRegex(@"-(?<year>\d{4})$")]
    private static partial Regex TrailingYear();

    [GeneratedRegex(@"(?<!\d)\d{4}(?!\d)")]
    private static partial Regex FourDigitYear();
}
