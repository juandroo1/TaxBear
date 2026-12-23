using System.Globalization;
using System.Text.Json;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Parameter 2027 (Task 1.11a; plan.md, Abschnitt 4b): Beträge wie in «Abzüge 2027 auf einen Blick», gegenüber 2026 genau
/// die bekannten Änderungen, und leer, was nur die Wegleitungen 2026 nennen.
/// </summary>
public sealed class Catalog2027Tests
{
    /// <summary>Parameter, deren Wert für 2027 keine Quelle nennt (Entscheidungsprotokoll vom 2026-12-23).</summary>
    private static readonly string[] WithoutSource =
    [
        "be:berufskosten.arbeitstage_vollzeit",
        "be:buchhaltung.umsatzgrenze_vereinfacht",
        "be:fahrkosten.mehraufwand_oev_stunden",
        "be:fahrkosten.unterbruch_stunden",
        "be:geschaeftsabschluss.stichtag_erster_abschluss",
        "be:uebrige_berufskosten.privatanteil_edv_prozent",
        "ch:buchhaltung.umsatzgrenze_vereinfacht",
        "ch:geschaeftsabschluss.stichtag_erster_abschluss",
        "ch:uebrige_berufskosten.privatanteil_edv_bis",
        "ch:uebrige_berufskosten.privatanteil_edv_von",
        "ch:verpflegung.preisgrenze_mahlzeit",
    ];

    /// <summary>
    /// Die Beträge aus «Abzüge 2027 auf einen Blick», Zeile für Zeile: Schlüssel, Kanton, Bund; leer, wo die Übersicht einen
    /// Strich zeigt.
    /// </summary>
    public static TheoryData<string, string, string> Overview() => new()
    {
        { "allgemeiner_abzug.betrag", "5300", "" },
        { "allgemeiner_abzug.vermoegen", "9000", "" },
        { "verheiratetenabzug.einkommen", "5300", "2800" },
        { "verheiratetenabzug.vermoegen", "18000", "" },
        { "saeule3a.max_mit_pk", "7373", "7373" },
        { "saeule3a.max_ohne_pk", "36864", "36864" },
        { "alleinstehende.betrag", "2400", "" },
        { "alleinstehende.zuschlag_kind", "1300", "" },
        { "zweiverdienerabzug.prozent", "2", "50" },
        { "zweiverdienerabzug.min", "", "8600" },
        { "zweiverdienerabzug.max", "9500", "14100" },
        { "kinderabzug.betrag", "8300", "6800" },
        { "kinderabzug.vermoegen", "18000", "" },
        { "kinderdrittbetreuung.max", "16000", "25900" },
        { "ausbildungskosten.max", "6400", "" },
        { "versicherungsabzug.verheiratet_mit_vorsorge", "4900", "3700" },
        { "versicherungsabzug.verheiratet_ohne_vorsorge", "7200", "5550" },
        { "versicherungsabzug.uebrige_mit_vorsorge", "2450", "1800" },
        { "versicherungsabzug.uebrige_ohne_vorsorge", "3600", "2700" },
        { "versicherungsabzug.zuschlag_kind", "700", "700" },
        { "versicherungsabzug.zuschlag_unterstuetzte_person", "", "700" },
        { "parteibeitraege.max", "5300", "10600" },
        { "unterstuetzungsabzug.betrag", "4800", "6800" },
        { "vergabungen.min", "100", "100" },
        { "vergabungen.max_prozent", "20", "20" },
        { "krankheitskosten.selbstbehalt_prozent", "5", "5" },
        { "fahrkosten.max", "7000", "3300" },
        { "fahrkosten.pauschale_gelbes_kontrollschild", "700", "700" },
        { "fahrkosten.km_ansatz_auto", "0.75", "0.75" },
        { "fahrkosten.km_ansatz_motorrad_weiss", "0.40", "0.40" },
        { "verpflegung.pauschale_tag", "15", "15" },
        { "verpflegung.pauschale_jahr", "3200", "3200" },
        { "verpflegung.pauschale_tag_verbilligt", "7.50", "7.50" },
        { "verpflegung.pauschale_jahr_verbilligt", "1600", "1600" },
        { "wochenaufenthalt.verpflegung_tag", "30", "30" },
        { "wochenaufenthalt.verpflegung_jahr", "6400", "6400" },
        { "wochenaufenthalt.verpflegung_tag_gekuerzt", "22.50", "22.50" },
        { "wochenaufenthalt.verpflegung_jahr_gekuerzt", "4800", "4800" },
        { "uebrige_berufskosten.pauschale_prozent", "3", "3" },
        { "uebrige_berufskosten.pauschale_min", "2000", "2000" },
        { "uebrige_berufskosten.pauschale_max", "4000", "4000" },
        { "nebenerwerb.pauschale_prozent", "20", "20" },
        { "nebenerwerb.pauschale_min", "800", "800" },
        { "nebenerwerb.pauschale_max", "2400", "2400" },
        { "weiterbildung.max", "12500", "13100" },
        { "kleine_einkommen.betrag_alleinstehend", "2200", "" },
        { "kleine_einkommen.betrag_verheiratet", "4400", "" },
        { "kleine_einkommen.grenze_alleinstehend", "16700", "" },
        { "kleine_einkommen.grenze_verheiratet", "22300", "" },
        { "kleine_einkommen.zuschlag_kind", "600", "" },
        { "kleine_einkommen.reduktion_schritt", "2000", "" },
        { "kleine_einkommen.reduktion_alleinstehend", "150", "" },
        { "kleine_einkommen.reduktion_verheiratet", "300", "" },
    };

    [Theory]
    [MemberData(nameof(Overview))]
    public void Values_match_the_overview_of_2027(string key, string canton, string federal)
    {
        AssertValue("be", canton);
        AssertValue("ch", federal);

        void AssertValue(string jurisdiction, string expected)
        {
            var parameter = Parameters(2027).GetValueOrDefault($"{jurisdiction}:{key}");
            if (expected.Length == 0)
            {
                Assert.Null(parameter);
                return;
            }

            Assert.NotNull(parameter);
            Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), parameter.Value!.Value.GetDecimal());
        }
    }

    /// <summary>Gegenüber 2026 ändern genau diese Werte; alle anderen gemeinsamen Schlüssel mit Wert sind gleich.</summary>
    [Fact]
    public void Exactly_the_known_values_change_from_2026()
    {
        var previous = Parameters(2026);
        var changes = Parameters(2027)
            .Where(pair => !IsEmpty(pair.Value.Value) && previous.TryGetValue(pair.Key, out var before) && Text(before) != Text(pair.Value))
            .Select(pair => $"{pair.Key} {Text(previous[pair.Key])} -> {Text(pair.Value)}")
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "be:kleine_einkommen.betrag_alleinstehend 1100 -> 2200",
                "be:kleine_einkommen.betrag_verheiratet 2200 -> 4400",
                "be:saeule3a.max_mit_pk 7258 -> 7373",
                "be:saeule3a.max_ohne_pk 36288 -> 36864",
                "ch:behinderung.gehoerlos_db 70 -> 71",
                "ch:behinderung.pauschale_he_mittel 5000 -> 6000",
                "ch:behinderung.pauschale_he_schwer 7500 -> 9500",
                "ch:kinderdrittbetreuung.max 25800 -> 25900",
                "ch:saeule3a.max_mit_pk 7258 -> 7373",
                "ch:saeule3a.max_ohne_pk 36288 -> 36864",
                "ch:weiterbildung.max 13000 -> 13100",
            ],
            changes);
    }

    /// <summary>Neue und weggefallene Schlüssel: der Abzug vom Vermögen beim Kanton und beim Bund KS 11a statt KS 11.</summary>
    [Fact]
    public void Exactly_the_known_parameters_are_added_or_dropped()
    {
        var previous = Parameters(2026);
        var current = Parameters(2027);

        Assert.Equal(
            [
                "be:allgemeiner_abzug.vermoegen 9000 CHF",
                "ch:behinderung.gesichtsfeld_grad 10 degree",
                "ch:behinderung.pauschale_dolmetscher 2500 CHF",
                "ch:behinderung.pauschale_transport 2500 CHF",
                "ch:behinderung.visus_unter 0.3 visus",
                "ch:krankheitskosten.pauschale_ernaehrung 1500 CHF",
            ],
            current.Where(pair => !previous.ContainsKey(pair.Key))
                .Select(pair => $"{pair.Key} {Text(pair.Value)} {pair.Value.Unit}")
                .Order(StringComparer.Ordinal));
        Assert.Equal(
            [
                "ch:behinderung.blind_sehrest_prozent",
                "ch:behinderung.heim_lebenshaltung_beide_ehegatten",
                "ch:behinderung.heim_lebenshaltung_eine_person",
                "ch:behinderung.pauschale_blind",
                "ch:behinderung.pauschale_dialyse",
                "ch:behinderung.pauschale_gehoerlos",
                "ch:behinderung.sehrest_prozent",
                "ch:krankheitskosten.pauschale_diaet",
            ],
            previous.Keys.Where(key => !current.ContainsKey(key)).Order(StringComparer.Ordinal));
    }

    /// <summary>Art, Einheit und Bezug bleiben gleich, damit dieselben Regeln beide Jahre lesen (AK-6.3).</summary>
    [Fact]
    public void Shared_parameters_keep_kind_unit_and_scope()
    {
        var previous = Parameters(2026);
        var differences = Parameters(2027)
            .Where(pair => previous.TryGetValue(pair.Key, out var before)
                && (before.Kind, before.Unit, before.Scope) != (pair.Value.Kind, pair.Value.Unit, pair.Value.Scope))
            .Select(pair => pair.Key);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Leer sind genau die Werte ohne Quelle für 2027. Nur sie nennen eine Wegleitung 2026, als Fundstelle von 2026
    /// (Entscheidungsprotokoll vom 2026-12-23).
    /// </summary>
    [Fact]
    public void Exactly_the_values_without_a_2027_source_are_empty()
    {
        var parameters = Parameters(2027);

        Assert.Equal(WithoutSource, parameters.Where(pair => IsEmpty(pair.Value.Value)).Select(pair => pair.Key).Order(StringComparer.Ordinal));
        Assert.Equal(
            WithoutSource,
            parameters
                .Where(pair => pair.Value.Source is "be-wegleitung-np-2026" or "ch-wegleitung-2a-2026")
                .Select(pair => pair.Key)
                .Order(StringComparer.Ordinal));
    }

    /// <summary>Beim Bund gilt für die Gesundheit KS 11a; die TaxInfo-Seiten dazu gelten 2027 nur für den Kanton.</summary>
    [Fact]
    public void Federal_health_values_come_from_circular_11a()
    {
        var sources = Parameters(2027)
            .Where(pair => pair.Key.StartsWith("ch:behinderung.", StringComparison.Ordinal) || pair.Key == "ch:krankheitskosten.pauschale_ernaehrung")
            .Select(pair => pair.Value.Source)
            .Distinct();

        Assert.Equal(["ch-ks-11a"], sources);
    }

    private static Dictionary<string, ParameterEntry> Parameters(int year) =>
        RepositoryCatalogTests.YearOf(year).Parameters
            .SelectMany(pair => pair.Value.Parameters.Select(parameter => (Key: $"{pair.Key}:{parameter.Key}", Parameter: parameter)))
            .ToDictionary(item => item.Key, item => item.Parameter, StringComparer.Ordinal);

    private static bool IsEmpty(JsonElement? value) => value is null || value.Value.ValueKind == JsonValueKind.Null;

    /// <summary>Der Wert als Text; Zahlen ohne Nullen am Ende, damit <c>0.40</c> und <c>0.4</c> gleich sind.</summary>
    private static string Text(ParameterEntry parameter) => parameter.Value switch
    {
        { ValueKind: JsonValueKind.Number } number => number.GetDecimal().ToString("0.####", CultureInfo.InvariantCulture),
        { ValueKind: JsonValueKind.String } text => text.GetString()!,
        _ => string.Empty,
    };
}
