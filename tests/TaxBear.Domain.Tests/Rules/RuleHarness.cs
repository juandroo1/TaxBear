using System.Globalization;
using System.Text.Json;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Rules;

/// <summary>
/// Prüfstand für eine Regel: der Katalog 2026 im Repo, aber mit erfundenen Werten für alle Parameter, die die Regel liest.
/// So prüfen die Tests den Rechenweg der Regel und ihre Texte im Katalog (Schlüssel und Platzhalter), ohne Werte des
/// Steuerrechts zu wiederholen; die Fallbeispiele prüfen die echten Werte. Jede Auswertung muss den Regelvertrag einhalten
/// und darf nur Felder lesen, die die Regel als Eingaben nennt.
/// </summary>
internal sealed class RuleHarness
{
    public const int Year = 2026;

    private readonly TaxYearCatalog catalog;

    public RuleHarness(string ruleId, IReadOnlyDictionary<string, decimal?>? changes = null, Func<CatalogDeduction, CatalogDeduction?>? deduction = null, int year = Year)
    {
        Rule = RuleRegistry.All.Single(rule => rule.Id == ruleId);
        var values = new Dictionary<string, decimal?>(Invented, StringComparer.Ordinal);
        foreach (var (key, value) in changes ?? new Dictionary<string, decimal?>())
        {
            Assert.True(values.ContainsKey(key), $"{key} hat keinen erfundenen Wert.");
            values[key] = value;
        }

        var missing = Rule.Parameters.Select(reference => reference.ToString()).Where(key => !values.ContainsKey(key)).ToList();
        Assert.True(missing.Count == 0, $"Ohne erfundenen Wert: {string.Join(", ", missing)}");

        var repository = RepositoryCases.Export(year);
        catalog = repository with
        {
            Parameters = repository.Parameters.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<CatalogParameter>)[.. pair.Value.Select(parameter =>
                    values.TryGetValue($"{pair.Key}:{parameter.Key}", out var value) ? parameter with { Value = Json(value) } : parameter)]),
            Deductions = deduction is null
                ? repository.Deductions
                : [.. repository.Deductions.Select(entry => entry.Id == ruleId ? deduction(entry) : entry).OfType<CatalogDeduction>()],
        };
        Parameters = TaxYearParameters.From(catalog);

        // Ein geänderter Abzug kann Steuerhoheiten weglassen, deren Parameter die Regel nennt; geprüft wird der Katalog im Repo.
        if (deduction is null)
        {
            Assert.Empty(RuleContract.CheckDeclaration(Rule, Parameters));
        }
    }

    /// <summary>Erfundene Werte für die Parameter der Regeln; sie haben nichts mit den Werten des Steuerrechts zu tun.</summary>
    public static IReadOnlyDictionary<string, decimal?> Invented { get; } = new Dictionary<string, decimal?>(StringComparer.Ordinal)
    {
        ["be:fahrkosten.max"] = 5000,
        ["ch:fahrkosten.max"] = 2000,
        ["be:fahrkosten.pauschale_gelbes_kontrollschild"] = 500,
        ["ch:fahrkosten.pauschale_gelbes_kontrollschild"] = 400,
        ["be:fahrkosten.km_ansatz_motorrad_weiss"] = 0.3m,
        ["ch:fahrkosten.km_ansatz_motorrad_weiss"] = 0.2m,
        ["be:fahrkosten.km_ansatz_auto"] = 0.5m,
        ["ch:fahrkosten.km_ansatz_auto"] = 0.6m,
        ["be:fahrkosten.mehraufwand_oev_stunden"] = 1,
        ["be:verpflegung.pauschale_tag"] = 10,
        ["ch:verpflegung.pauschale_tag"] = 12,
        ["be:verpflegung.pauschale_jahr"] = 2000,
        ["ch:verpflegung.pauschale_jahr"] = 2200,
        ["be:verpflegung.pauschale_tag_verbilligt"] = 5,
        ["ch:verpflegung.pauschale_tag_verbilligt"] = 6,
        ["be:verpflegung.pauschale_jahr_verbilligt"] = 1000,
        ["ch:verpflegung.pauschale_jahr_verbilligt"] = 1100,
        ["ch:verpflegung.preisgrenze_mahlzeit"] = 8,
        ["be:wochenaufenthalt.verpflegung_tag"] = 20,
        ["ch:wochenaufenthalt.verpflegung_tag"] = 25,
        ["be:wochenaufenthalt.verpflegung_jahr"] = 4000,
        ["ch:wochenaufenthalt.verpflegung_jahr"] = 4500,
        ["be:wochenaufenthalt.verpflegung_tag_gekuerzt"] = 15,
        ["ch:wochenaufenthalt.verpflegung_tag_gekuerzt"] = 18,
        ["be:wochenaufenthalt.verpflegung_jahr_gekuerzt"] = 3000,
        ["ch:wochenaufenthalt.verpflegung_jahr_gekuerzt"] = 3400,
        ["be:uebrige_berufskosten.pauschale_prozent"] = 2,
        ["ch:uebrige_berufskosten.pauschale_prozent"] = 4,
        ["be:uebrige_berufskosten.pauschale_min"] = 1000,
        ["ch:uebrige_berufskosten.pauschale_min"] = 1500,
        ["be:uebrige_berufskosten.pauschale_max"] = 3000,
        ["ch:uebrige_berufskosten.pauschale_max"] = 3500,
        ["be:nebenerwerb.pauschale_prozent"] = 10,
        ["ch:nebenerwerb.pauschale_prozent"] = 15,
        ["be:nebenerwerb.pauschale_min"] = 500,
        ["ch:nebenerwerb.pauschale_min"] = 600,
        ["be:nebenerwerb.pauschale_max"] = 2000,
        ["ch:nebenerwerb.pauschale_max"] = 2100,
        ["be:weiterbildung.max"] = 10000,
        ["ch:weiterbildung.max"] = 11000,
        ["be:weiterbildung.mindestalter"] = 22,
        ["ch:weiterbildung.mindestalter"] = 22,
        ["be:saeule3a.max_mit_pk"] = 5000,
        ["ch:saeule3a.max_mit_pk"] = 5500,
        ["be:saeule3a.max_ohne_pk"] = 25000,
        ["ch:saeule3a.max_ohne_pk"] = 26000,
        ["be:saeule3a.prozent_ohne_pk"] = 10,
        ["ch:saeule3a.prozent_ohne_pk"] = 15,
        ["be:saeule3a.jahre_nach_referenzalter"] = 3,
        ["ch:saeule3a.jahre_nach_referenzalter"] = 4,
        ["be:saeule3a_einkauf.erstes_luecken_jahr"] = 2024,
        ["ch:saeule3a_einkauf.erstes_luecken_jahr"] = 2025,
        ["be:verheiratetenabzug.einkommen"] = 3000,
        ["be:verheiratetenabzug.vermoegen"] = 20000,
        ["ch:verheiratetenabzug.einkommen"] = 2000,
        ["be:zweiverdienerabzug.prozent"] = 5,
        ["be:zweiverdienerabzug.max"] = 6000,
        ["ch:zweiverdienerabzug.prozent"] = 40,
        ["ch:zweiverdienerabzug.min"] = 5000,
        ["ch:zweiverdienerabzug.max"] = 12000,
        ["be:kinderabzug.betrag"] = 7000,
        ["ch:kinderabzug.betrag"] = 6000,
        ["be:kinderabzug.vermoegen"] = 15000,
        ["be:kinderabzug.volljaehrig_einkommen_grenze"] = 20000,
        ["ch:kinderabzug.volljaehrig_einkommen_grenze"] = 21000,
        ["be:kinderabzug.volljaehrig_vermoegen_grenze"] = 40000,
        ["ch:kinderabzug.volljaehrig_vermoegen_grenze"] = 45000,
        ["be:kinder.volljaehrigkeit_alter"] = 20,
        ["ch:kinder.volljaehrigkeit_alter"] = 20,
        ["be:kinderabzug.richtalter_erstausbildung"] = 26,
        ["be:alleinstehende.betrag"] = 2000,
        ["be:alleinstehende.zuschlag_kind"] = 1000,
        ["be:kinderdrittbetreuung.max"] = 10000,
        ["ch:kinderdrittbetreuung.max"] = 20000,
        ["be:kinderdrittbetreuung.alter_unter"] = 12,
        ["ch:kinderdrittbetreuung.alter_unter"] = 12,
        ["be:kinderdrittbetreuung.nanny_anteil"] = 40,
        ["ch:kinderdrittbetreuung.nanny_anteil"] = 60,
        ["be:kinderdrittbetreuung.ferien_anteil_prozent"] = 40,
        ["ch:kinderdrittbetreuung.ferien_anteil_prozent"] = 30,
        ["be:kinderdrittbetreuung.ferien_max_woche"] = 200,
        ["ch:kinderdrittbetreuung.ferien_max_woche"] = 150,
        ["be:kinderdrittbetreuung.ferien_max_tag"] = 40,
        ["ch:kinderdrittbetreuung.ferien_max_tag"] = 30,
        ["be:ausbildungskosten.max"] = 5000,
        ["be:ausbildungskosten.keine_verpflegung_bis_lebensjahr"] = 13,
        ["be:ausbildungskosten.betreuung_vor_alter"] = 5,
        ["be:versicherungsabzug.verheiratet_mit_vorsorge"] = 4000,
        ["ch:versicherungsabzug.verheiratet_mit_vorsorge"] = 3000,
        ["be:versicherungsabzug.verheiratet_ohne_vorsorge"] = 6000,
        ["ch:versicherungsabzug.verheiratet_ohne_vorsorge"] = 4500,
        ["be:versicherungsabzug.uebrige_mit_vorsorge"] = 2000,
        ["ch:versicherungsabzug.uebrige_mit_vorsorge"] = 1500,
        ["be:versicherungsabzug.uebrige_ohne_vorsorge"] = 3000,
        ["ch:versicherungsabzug.uebrige_ohne_vorsorge"] = 2250,
        ["be:versicherungsabzug.zuschlag_kind"] = 500,
        ["ch:versicherungsabzug.zuschlag_kind"] = 600,
        ["ch:versicherungsabzug.zuschlag_unterstuetzte_person"] = 400,
        ["be:krankheitskosten.selbstbehalt_prozent"] = 4,
        ["ch:krankheitskosten.selbstbehalt_prozent"] = 6,
        ["be:krankheitskosten.pauschale_zoeliakie"] = 2000,
        ["ch:krankheitskosten.pauschale_diaet"] = 1800,
        ["ch:krankheitskosten.pauschale_ernaehrung"] = 900,
        ["be:behinderung.pflegeminuten_tag"] = 50,
        ["ch:behinderung.pflegeminuten_tag"] = 50,
        ["be:behinderung.pflegestufe_ohne_behinderung_bis"] = 2,
        ["ch:behinderung.pflegestufe_ohne_behinderung_bis"] = 2,
        ["be:behinderung.hoerverlust_db"] = 40,
        ["ch:behinderung.hoerverlust_db"] = 40,
        ["be:behinderung.sehrest_prozent"] = 10,
        ["ch:behinderung.sehrest_prozent"] = 10,
        ["be:behinderung.heim_lebenshaltung_eine_person"] = 15000,
        ["ch:behinderung.heim_lebenshaltung_eine_person"] = 16000,
        ["be:behinderung.heim_lebenshaltung_beide_ehegatten"] = 25000,
        ["ch:behinderung.heim_lebenshaltung_beide_ehegatten"] = 26000,
        ["be:behinderung.pauschale_he_leicht"] = 2000,
        ["ch:behinderung.pauschale_he_leicht"] = 2100,
        ["be:behinderung.pauschale_he_mittel"] = 4000,
        ["ch:behinderung.pauschale_he_mittel"] = 4200,
        ["be:behinderung.pauschale_he_schwer"] = 6000,
        ["ch:behinderung.pauschale_he_schwer"] = 6300,
        ["be:behinderung.pauschale_dialyse"] = 3000,
        ["ch:behinderung.pauschale_dialyse"] = 3100,
        ["be:behinderung.pauschale_gehoerlos"] = 1000,
        ["ch:behinderung.pauschale_gehoerlos"] = 1100,
        ["be:behinderung.gehoerlos_db"] = 60,
        ["ch:behinderung.gehoerlos_db"] = 60,
        ["be:behinderung.pauschale_blind"] = 1500,
        ["ch:behinderung.pauschale_blind"] = 1600,
        ["be:behinderung.blind_sehrest_prozent"] = 3,
        ["ch:behinderung.blind_sehrest_prozent"] = 3,
        ["ch:behinderung.visus_unter"] = 0.4m,
        ["ch:behinderung.gesichtsfeld_grad"] = 15,
        ["ch:behinderung.pauschale_dolmetscher"] = 1200,
        ["ch:behinderung.pauschale_transport"] = 1300,
        ["be:allgemeiner_abzug.betrag"] = 4000,
        ["be:allgemeiner_abzug.vermoegen"] = 8000,
        ["be:vergabungen.min"] = 200,
        ["ch:vergabungen.min"] = 300,
        ["be:vergabungen.max_prozent"] = 10,
        ["ch:vergabungen.max_prozent"] = 15,
        ["be:parteibeitraege.max"] = 3000,
        ["ch:parteibeitraege.max"] = 5000,
        ["be:schuldzinsen.zuschlag"] = 40000,
        ["ch:schuldzinsen.zuschlag"] = 30000,
        ["be:kleine_einkommen.betrag_alleinstehend"] = 1000,
        ["be:kleine_einkommen.betrag_verheiratet"] = 2000,
        ["be:kleine_einkommen.zuschlag_kind"] = 500,
        ["be:kleine_einkommen.grenze_alleinstehend"] = 15000,
        ["be:kleine_einkommen.grenze_verheiratet"] = 20000,
        ["be:kleine_einkommen.vermoegen_prozent"] = 10,
        ["be:kleine_einkommen.reduktion_schritt"] = 1000,
        ["be:kleine_einkommen.reduktion_alleinstehend"] = 100,
        ["be:kleine_einkommen.reduktion_verheiratet"] = 200,
        ["be:unterstuetzungsabzug.betrag"] = 4000,
        ["ch:unterstuetzungsabzug.betrag"] = 6000,
        ["be:unterstuetzung.einkommen_grenze_alleinstehend"] = 18000,
        ["ch:unterstuetzung.einkommen_grenze_alleinstehend"] = 19000,
        ["be:unterstuetzung.einkommen_grenze_verheiratet"] = 26000,
        ["ch:unterstuetzung.einkommen_grenze_verheiratet"] = 27000,
        ["be:unterstuetzung.einkommen_zuschlag_kind"] = 1500,
        ["ch:unterstuetzung.einkommen_zuschlag_kind"] = 1600,
        ["be:unterstuetzung.vermoegen_grenze"] = 40000,
        ["ch:unterstuetzung.vermoegen_grenze"] = 45000,
    };

    public IDeductionRule Rule { get; }

    public TaxYearParameters Parameters { get; }

    /// <summary>Ein Haushalt mit einer Person.</summary>
    public static TaxpayerProfile Single(PersonAnswers person) => new() { Persons = [person] };

    /// <summary>Ein Ehepaar.</summary>
    public static TaxpayerProfile Couple(PersonAnswers first, PersonAnswers second) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Married),
        Persons = [first, second],
    };

    /// <summary>Wertet aus und prüft dabei den Regelvertrag und die Eingaben der Regel.</summary>
    public RuleEvaluation Evaluate(TaxpayerProfile profile)
    {
        var evaluation = Rule.Evaluate(profile, Parameters);
        Assert.Empty(RuleContract.Check(Rule, evaluation, profile, Parameters, catalog));
        Assert.Empty(InputFieldCheck.Check(Rule, [("profil", profile)], Parameters));
        return evaluation;
    }

    /// <summary>Die Tipps der Regel, z. B. «person:1 einzahlen», durch Kommas getrennt; ohne Tipps leer.</summary>
    public string Tips(TaxpayerProfile profile) => string.Join(", ", Evaluate(profile).Tips.Select(tip => $"{tip.Scope} {tip.Message.Key}"));

    public string Tips(PersonAnswers person) => Tips(Single(person));

    public ResultLine Line(TaxpayerProfile profile, JurisdictionId jurisdiction, int person = 1) =>
        Assert.Single(Evaluate(profile).Lines, line => line.Jurisdiction == jurisdiction && line.Scope == Scope.Person(person));

    public ResultLine Line(PersonAnswers person, JurisdictionId jurisdiction) => Line(Single(person), jurisdiction);

    /// <summary>Die Zeile mit Steuerhoheit, Bezug und Steuerart, z. B. für Regeln je Haushalt oder je Kind.</summary>
    public ResultLine Line(TaxpayerProfile profile, JurisdictionId jurisdiction, Scope scope, TaxKind taxKind = TaxKind.Income) =>
        Assert.Single(Evaluate(profile).Lines, line => line.Jurisdiction == jurisdiction && line.Scope == scope && line.TaxKind == taxKind);

    /// <summary>
    /// Kurzform aller Zeilen, z. B. «be income household automatic 3000/3000 | ch income household automatic 2000/2000».
    /// </summary>
    public string All(TaxpayerProfile profile) => string.Join(
        " | ",
        Evaluate(profile).Lines.Select(line => $"{line.Jurisdiction} {TaxKinds.Names.NameOf(line.TaxKind)} {line.Scope} {Describe(line)}"));

    /// <summary>Kurzform von Kanton und Bund für eine Person, z. B. «be likely 5000/1500 | ch likely 2000/1500».</summary>
    public string Both(PersonAnswers person) => Both(Single(person));

    public string Both(TaxpayerProfile profile, int person = 1) =>
        $"be {Describe(Line(profile, JurisdictionId.Be, person))} | ch {Describe(Line(profile, JurisdictionId.Ch, person))}";

    /// <summary>
    /// Kurzform einer Zeile: Status, Höchstbetrag/abziehbarer Betrag, offene Antworten in eckigen und Texte für «Bitte prüfen»
    /// in geschweiften Klammern.
    /// </summary>
    public static string Describe(ResultLine line)
    {
        var text = Applicabilities.Names.NameOf(line.Status);
        if (line.Status is Applicability.NotApplicable or Applicability.NotOffered)
        {
            return text;
        }

        text += $" {Amount(line.Limit)}/{Amount(line.Deductible)}";
        if (line.OpenAnswers.Count > 0)
        {
            text += $" [{string.Join(", ", line.OpenAnswers.Select(answer => answer.Field))}]";
        }

        if (line.OpenQuestions.Count > 0)
        {
            text += $" {{{string.Join(", ", line.OpenQuestions.Select(question => question.Key))}}}";
        }

        return text;
    }

    /// <summary>Kurzform eines Berechnungswegs, z. B. «oev: kosten=1500 hoechstbetrag=5000», oder «-».</summary>
    public static string Calculation(ResultLine line) => line.Calculation is { } calculation
        ? $"{calculation.TextKey}: {string.Join(" ", calculation.Values.Select(value => $"{value.Name}={Amount(value.Value)}"))}"
        : "-";

    private static string Amount(decimal? value) => value?.ToString("0.####", CultureInfo.InvariantCulture) ?? "-";

    private static JsonElement? Json(decimal? value)
    {
        if (value is not { } number)
        {
            return null;
        }

        using var document = JsonDocument.Parse(number.ToString(CultureInfo.InvariantCulture));
        return document.RootElement.Clone();
    }
}
