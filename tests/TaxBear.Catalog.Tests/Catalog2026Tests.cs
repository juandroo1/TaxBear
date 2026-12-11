using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Inhalt des Katalogs im Repository (Task 1.6): die Abzüge der Abschnitte A bis H von abzuege.md für 2026, Werte nur
/// aus Quellen des eigenen Steuerjahrs und in Texten für Nutzer nur als Platzhalter.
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

    [Theory]
    [MemberData(nameof(EmploymentAndGeneralDeductions))]
    public void Employment_and_general_deductions_are_in_the_catalog(string id, string scope, string canton, string federal)
    {
        Assert.NotNull(Year2026.Deductions);
        var deduction = Assert.Single(Year2026.Deductions.Deductions, candidate => candidate.Id == id);

        Assert.Equal(("deduction", scope), (deduction.Type, deduction.Scope));
        Assert.Equal(canton, Describe(deduction, "be"));
        Assert.Equal(federal, Describe(deduction, "ch"));
    }

    /// <summary>
    /// Diese Werte nennt nur die Wegleitung 2025. Bis zur Wegleitung 2026 bleiben sie leer, und der Abzug fehlt in der
    /// öffentlichen App (CLAUDE.md, «Fachliche Korrektheit»; Entscheidungsprotokoll vom 2026-12-11).
    /// </summary>
    [Theory]
    [InlineData("berufskosten.arbeitstage_vollzeit")]
    [InlineData("fahrkosten.mehraufwand_oev_stunden")]
    [InlineData("fahrkosten.unterbruch_stunden")]
    [InlineData("uebrige_berufskosten.privatanteil_edv_prozent")]
    public void Values_only_in_the_2025_guide_stay_empty_in_2026(string key)
    {
        var parameter = Assert.Single(Year2026.Parameters["be"].Parameters, candidate => candidate.Key == key);

        Assert.True(IsEmpty(parameter.Value), $"{key} hat einen Wert.");
        Assert.Equal("be-wegleitung-np-2025", parameter.Source);
        Assert.Null(parameter.Verified);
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
    public void References_and_placeholders_are_not_literal_values(string text)
    {
        Assert.DoesNotMatch(LiteralValue(), text);
    }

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
        [item.Title, item.Text, .. (item.Documents ?? []).Select(statement => statement.Text)];

    /// <summary>Betrag, Prozentsatz oder Frist als Zahl, z. B. «CHF 7000», «3 %», «1 Stunde» oder «20. Lebensjahr».</summary>
    [GeneratedRegex(@"(?:CHF|Fr\.)\s*\d|\d[\d'’]*(?:[.,]\d+)?\.?\s*(?:%|Prozent|Franken|Rappen|Jahren?|Monaten?|Wochen?|Tag(?:e|en)?|Stunden?|Minuten?|dB|km|Lebensjahr|Altersjahr)(?![\p{L}\p{N}])")]
    private static partial Regex LiteralValue();

    [GeneratedRegex(@"-(?<year>\d{4})$")]
    private static partial Regex TrailingYear();
}
