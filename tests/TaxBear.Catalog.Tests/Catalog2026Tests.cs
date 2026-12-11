using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Inhalt des Katalogs im Repository (Tasks 1.6 bis 1.8): die Abzüge, Hinweise und Checklisten der Abschnitte A bis L
/// von abzuege.md für 2026, Werte nur aus Quellen des eigenen Steuerjahrs und in Texten für Nutzer nur als Platzhalter.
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
    /// Werte, die nur die Wegleitung 2025 nennt. Bis zur Wegleitung 2026 bleiben sie leer, und die Einträge, die sie
    /// nennen, fehlen in der öffentlichen App (CLAUDE.md, «Fachliche Korrektheit»; Entscheidungsprotokoll vom
    /// 2026-12-11).
    /// </summary>
    public static TheoryData<string, string> ValuesOnlyInThe2025Guide() => new()
    {
        { "be", "berufskosten.arbeitstage_vollzeit" },
        { "be", "fahrkosten.mehraufwand_oev_stunden" },
        { "be", "fahrkosten.unterbruch_stunden" },
        { "be", "uebrige_berufskosten.privatanteil_edv_prozent" },
        { "be", "geschaeftsabschluss.stichtag_erster_abschluss" },
        { "ch", "geschaeftsabschluss.stichtag_erster_abschluss" },
        { "be", "buchhaltung.umsatzgrenze_vereinfacht" },
        { "ch", "buchhaltung.umsatzgrenze_vereinfacht" },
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

    /// <summary>Der Katalog 2026 enthält nur die erwarteten Einträge, keinen vergessenen oder doppelten.</summary>
    [Fact]
    public void The_2026_catalog_contains_exactly_the_expected_deductions()
    {
        var expected = EmploymentAndGeneralDeductions().Select(row => row.Data.Item1)
            .Concat(FamilyDeductions().Select(row => row.Data.Item1))
            .Concat(SelfEmploymentEntries().Select(row => row.Data.Item1))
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
    /// Jede Angabe der Einträge für Selbständige hat für jede Steuerhoheit, für die sie gilt, eine Quelle dieser
    /// Steuerhoheit; Angaben, die sich nur auf Quellen des Kantons stützen, gelten deshalb nur für «be» (Frage 21;
    /// Entscheidungsprotokoll vom 2026-12-11). Task 1.8b dehnt die Regel auf alle Einträge aus.
    /// </summary>
    [Theory]
    [InlineData("bv-beitraege")]
    [InlineData("sozialversicherung-selbstaendige")]
    [InlineData("checkliste-geschaeftsaufwand")]
    public void Every_statement_has_a_source_for_each_of_its_jurisdictions(string id)
    {
        var register = RepositoryCatalogTests.SourcesOf(2026)
            .ToDictionary(source => source.Id, source => source.Jurisdictions, StringComparer.Ordinal);

        var gaps = StatementsWithoutSourceOfTheirJurisdiction(EntryOf(id), register).ToList();

        Assert.True(gaps.Count == 0, "Ohne Quelle der Steuerhoheit: " + string.Join("; ", gaps));
    }

    [Fact]
    public void Source_rule_finds_statements_without_a_source_of_their_jurisdiction()
    {
        var register = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["quelle-be"] = ["be"],
            ["quelle-ch"] = ["ch"],
            ["quelle-beide"] = ["be", "ch"],
        };
        SourceReference[] canton = [new("quelle-be", "1")];
        SourceReference[] both = [new("quelle-beide", "1")];
        var entry = new DeductionEntry(
            "test",
            "checklist",
            new("Titel"),
            new("Zusammenfassung"),
            "person",
            new Dictionary<string, DeductionJurisdiction>(StringComparer.Ordinal)
            {
                ["be"] = new(["income"], false, null, both),
                ["ch"] = new(["income"], false, null, both),
            },
            Location: null,
            AssessmentItem: null,
            Conditions: [new(new("nur mit Quelle des Kantons"), null, canton), new(new("nur Kanton"), ["be"], canton)],
            Documents: [new(new("beide"), null, both)],
            Items:
            [
                new("posten", new("Posten"), new("Text"), ["be"], canton,
                    Details: [new(new("vom Posten geerbt"), null, canton)],
                    Documents: [new(new("Beleg"), ["be"], [new("quelle-ch", "2")])]),
            ],
            Messages: null,
            Note: null,
            Verified: null);

        Assert.Equal(
            ["test/conditions/0 (ch)", "test/items/posten/documents/0 (be)"],
            StatementsWithoutSourceOfTheirJurisdiction(entry, register));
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
    [MemberData(nameof(ValuesOnlyInThe2025Guide))]
    public void Values_only_in_the_2025_guide_stay_empty_in_2026(string jurisdiction, string key)
    {
        var parameter = Assert.Single(Year2026.Parameters[jurisdiction].Parameters, candidate => candidate.Key == key);

        Assert.True(IsEmpty(parameter.Value), $"{jurisdiction}:{key} hat einen Wert.");
        Assert.Equal("be-wegleitung-np-2025", parameter.Source);
        Assert.Null(parameter.Verified);
    }

    /// <summary>Alle übrigen Parameter 2026 haben einen Wert; leer bleibt nur, was erst die Wegleitung 2026 nennt.</summary>
    [Fact]
    public void Only_values_from_the_2025_guide_are_empty_in_2026()
    {
        var expected = ValuesOnlyInThe2025Guide()
            .Select(row => $"{row.Data.Item1}:{row.Data.Item2}")
            .Order(StringComparer.Ordinal);

        var empty = Year2026.Parameters
            .SelectMany(pair => pair.Value.Parameters
                .Where(parameter => IsEmpty(parameter.Value))
                .Select(parameter => $"{pair.Key}:{parameter.Key}"))
            .Order(StringComparer.Ordinal);

        Assert.Equal(expected, empty);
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

    /// <summary>
    /// Bedingungen, Belege, Posten und deren Einzelangaben und Belege, denen für eine ihrer Steuerhoheiten eine Quelle
    /// dieser Steuerhoheit im Register fehlt. Ohne eigene Steuerhoheiten gilt eine Angabe für alle Steuerhoheiten des
    /// Eintrags, im Posten für die des Postens.
    /// </summary>
    private static IEnumerable<string> StatementsWithoutSourceOfTheirJurisdiction(
        DeductionEntry entry, IReadOnlyDictionary<string, IReadOnlyList<string>> register)
    {
        IReadOnlyList<string> all = [.. entry.Jurisdictions.Keys];
        IEnumerable<Claim> claims =
        [
            .. ClaimsOf("conditions", entry.Conditions, all),
            .. ClaimsOf("documents", entry.Documents, all),
            .. (entry.Items ?? []).SelectMany(item => ClaimsOf(item, all)),
        ];

        return claims.SelectMany(claim => claim.Jurisdictions
            .Where(jurisdiction => !claim.Sources.Any(reference =>
                register.TryGetValue(reference.Source, out var covered) && covered.Contains(jurisdiction)))
            .Select(jurisdiction => $"{entry.Id}/{claim.Label} ({jurisdiction})"));
    }

    private static IEnumerable<Claim> ClaimsOf(string label, IReadOnlyList<Statement>? statements, IReadOnlyList<string> inherited) =>
        (statements ?? []).Select((statement, index) =>
            new Claim($"{label}/{index}", statement.Jurisdictions ?? inherited, statement.Sources));

    private static IEnumerable<Claim> ClaimsOf(ChecklistItem item, IReadOnlyList<string> all)
    {
        var applicable = item.Jurisdictions ?? all;
        return
        [
            new Claim($"items/{item.Id}", applicable, item.Sources),
            .. ClaimsOf($"items/{item.Id}/details", item.Details, applicable),
            .. ClaimsOf($"items/{item.Id}/documents", item.Documents, applicable),
        ];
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
            .. (deduction.Conditions ?? []).Select(statement => statement.Text),
            .. (deduction.Documents ?? []).Select(statement => statement.Text),
            .. deduction.Messages?.Values ?? [],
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

    /// <summary>Eine Angabe mit den Steuerhoheiten, für die sie gilt, und ihren Quellen.</summary>
    private sealed record Claim(string Label, IReadOnlyList<string> Jurisdictions, IReadOnlyList<SourceReference> Sources);
}
