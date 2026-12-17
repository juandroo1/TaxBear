using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaxBear.Domain.Catalog;

// Vertrag der Katalog-API (Task 1.9; plan.md, Abschnitt 3, und Entscheidungsprotokoll vom 2026-12-11). Der Server füllt
// ihn aus den Katalogdateien, der Client liest ihn im Browser. Er bildet die Dateien ab, ohne interne Angaben (Notizen,
// Verifizierungsvermerke, Prüfsummen). Werte wie Status, Steuerarten, Einheiten oder `comparison` stehen wie in den
// Katalogdateien; Texte enthalten die Platzhalter `{be:schluessel}` bzw. `{ch:schluessel}`, die erst die Anzeige ersetzt.

/// <summary>Antwort von <c>GET /api/catalog</c>: die angebotenen Steuerjahre, aufsteigend.</summary>
/// <param name="IncludesUnverified">Der Server liefert auch Entwürfe und nicht verifizierte Angaben (Demo-Modus, Spec 002).</param>
public sealed record CatalogIndex(bool IncludesUnverified, IReadOnlyList<OfferedTaxYear> Years);

/// <summary>Ein angebotenes Steuerjahr.</summary>
/// <param name="Status"><c>published</c> oder, nur im Demo-Modus, <c>draft</c>.</param>
/// <param name="DataAsOf">
/// Stand der Daten: das jüngste Verifizierungsdatum der gelieferten Einträge (AK-1.2), als JJJJ-MM-TT; leer, wenn keiner
/// verifiziert ist.
/// </param>
public sealed record OfferedTaxYear(int TaxYear, string Status, string? DataAsOf);

/// <summary>Antwort von <c>GET /api/catalog/{jahr}</c>: der Katalog eines Steuerjahrs.</summary>
/// <param name="Jurisdictions">Steuerhoheiten mit ihren Steuerarten, z. B. <c>be</c> und <c>ch</c>.</param>
/// <param name="Parameters">Parameter je Steuerhoheit; öffentlich nur verifizierte.</param>
/// <param name="Deductions">Abzüge, Hinweise und Checklisten; öffentlich nur vollständig verifizierte (AK-6.2).</param>
/// <param name="Exits">Enden des Fragebogens, falls TaxBear nicht passt (AK-2.7).</param>
/// <param name="Sources">Die Quellen, auf die gelieferte Einträge verweisen, in der Reihenfolge des Registers.</param>
public sealed record TaxYearCatalog(
    int TaxYear,
    string Status,
    string? DataAsOf,
    bool IncludesUnverified,
    string TaxpayerKind,
    IReadOnlyDictionary<string, CatalogJurisdiction> Jurisdictions,
    IReadOnlyDictionary<string, IReadOnlyList<CatalogParameter>> Parameters,
    IReadOnlyList<CatalogDeduction> Deductions,
    IReadOnlyList<CatalogQuestionCard> Cards,
    IReadOnlyList<CatalogQuestion> Questions,
    IReadOnlyList<CatalogExit> Exits,
    IReadOnlyList<CatalogSource> Sources);

/// <summary>
/// Lesesicht auf die Antwort von <c>GET /api/catalog/{jahr}</c> ohne die Abzüge: alles, was der Fragebogen bis zur
/// Auswertung braucht. Der Client liest sie zuerst und die Abzüge erst für die Auswertung
/// (<see cref="CatalogDeductionsPart"/>); so ist der Fragebogen früher bedienbar (Entscheidungsprotokoll vom 2026-12-15,
/// Task 5.4b). Die Felder heissen wie in <see cref="TaxYearCatalog"/>.
/// </summary>
public sealed record CatalogQuestionnairePart(
    int TaxYear,
    string Status,
    string? DataAsOf,
    bool IncludesUnverified,
    string TaxpayerKind,
    IReadOnlyDictionary<string, CatalogJurisdiction> Jurisdictions,
    IReadOnlyDictionary<string, IReadOnlyList<CatalogParameter>> Parameters,
    IReadOnlyList<CatalogQuestionCard> Cards,
    IReadOnlyList<CatalogQuestion> Questions,
    IReadOnlyList<CatalogExit> Exits,
    IReadOnlyList<CatalogSource> Sources)
{
    /// <summary>Der Katalog des Steuerjahrs mit diesen Abzügen.</summary>
    public TaxYearCatalog With(IReadOnlyList<CatalogDeduction> deductions) =>
        new(TaxYear, Status, DataAsOf, IncludesUnverified, TaxpayerKind, Jurisdictions, Parameters, deductions, Cards, Questions, Exits, Sources);
}

/// <summary>Lesesicht auf die Antwort von <c>GET /api/catalog/{jahr}</c> nur mit den Abzügen (Task 5.4b).</summary>
public sealed record CatalogDeductionsPart(IReadOnlyList<CatalogDeduction> Deductions);

/// <summary>Steuerhoheit eines Steuerjahrs mit ihren Steuerarten (<c>income</c>, <c>wealth</c>).</summary>
public sealed record CatalogJurisdiction(IReadOnlyList<string> TaxKinds);

/// <summary>Text für Nutzer, Deutsch zuerst, Französisch vorbereitet.</summary>
public sealed record CatalogText(string De, string? Fr = null);

/// <summary>Fundstelle in einer Quelle; <see cref="Source"/> ist die ID in <see cref="TaxYearCatalog.Sources"/>.</summary>
public sealed record CatalogSourceReference(string Source, string Locator);

/// <summary>Eine Quelle mit dem Link zur offiziellen Fassung (AK-3.2).</summary>
public sealed record CatalogSource(string Id, string Title, string Publisher, string Version, string Url);

/// <summary>Ein Parameter. <see cref="Value"/> ist eine Zahl, bei der Einheit <c>month_day</c> ein Text, oder fehlt.</summary>
/// <param name="Verified">Der Parameter ist verifiziert; öffentlich immer <c>true</c>.</param>
public sealed record CatalogParameter(
    string Key,
    string Kind,
    string Unit,
    string Scope,
    JsonElement? Value,
    string Source,
    string Locator,
    bool Verified);

/// <summary>Ein Abzug, ein Hinweis oder eine Checkliste.</summary>
/// <param name="Messages">Texte für «Bitte prüfen», nach Schlüssel.</param>
/// <param name="Calculations">Texte für den Berechnungsweg, nach Schlüssel, mit Platzhaltern <c>{name}</c> für die Werte der Regel.</param>
/// <param name="Tips">Tipps fürs nächste Jahr mit Quellen, nach Schlüssel (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).</param>
/// <param name="Verified">Der Eintrag und alle seine Parameter sind verifiziert (AK-6.2); öffentlich immer <c>true</c>.</param>
/// <param name="DifferenceReasons">
/// Gründe für den Vermerk «Kanton und Bund unterschiedlich» (AK-3.3): <c>jurisdictions</c>, <c>tax_kinds</c>,
/// <c>parameter_values</c>, <c>statements</c>. Leer heisst: kein Vermerk.
/// </param>
public sealed record CatalogDeduction(
    string Id,
    string Type,
    CatalogText Title,
    CatalogText Summary,
    string Scope,
    IReadOnlyDictionary<string, CatalogDeductionJurisdiction> Jurisdictions,
    CatalogLocation? Location,
    CatalogTaxme? Taxme,
    CatalogAssessmentItem? AssessmentItem,
    IReadOnlyList<CatalogStatement>? Conditions,
    IReadOnlyList<CatalogStatement>? Documents,
    IReadOnlyList<CatalogChecklistItem>? Items,
    IReadOnlyDictionary<string, CatalogText>? Messages,
    IReadOnlyDictionary<string, CatalogText>? Calculations,
    IReadOnlyDictionary<string, CatalogTip>? Tips,
    bool Verified,
    IReadOnlyList<string> DifferenceReasons);

/// <summary>Tipp fürs nächste Jahr; er gilt für alle Steuerhoheiten des Abzugs.</summary>
public sealed record CatalogTip(CatalogText Text, IReadOnlyList<CatalogSourceReference> Sources);

/// <summary>Angaben eines Abzugs je Steuerhoheit; <see cref="Parameters"/> nennt die Schlüssel dieser Steuerhoheit.</summary>
public sealed record CatalogDeductionJurisdiction(
    IReadOnlyList<string> TaxKinds,
    bool Automatic,
    IReadOnlyList<string>? Parameters,
    IReadOnlyList<CatalogSourceReference> Sources);

/// <summary>
/// Ort in der Steuererklärung nach der Wegleitung des Jahres <see cref="GuideYear"/>. Liegt es vor dem Steuerjahr, zeigt
/// die App «gemäss Wegleitung &lt;Jahr&gt;» (AK-3.2).
/// </summary>
public sealed record CatalogLocation(CatalogText? Section, CatalogText? FormField, int GuideYear, string Source, string Locator);

/// <summary>
/// Ort in TaxMe-Online nach TaxMe-Online des Jahres <see cref="TaxmeYear"/>: Pfad im Menü und auf Wunsch Abschnitt oder
/// Feld auf der Seite. Liegt das Jahr vor dem Steuerjahr, zeigt die App «gemäss TaxMe-Online &lt;Jahr&gt;» (AK-3.2).
/// </summary>
public sealed record CatalogTaxme(CatalogText Path, CatalogText? Detail, int TaxmeYear, string Source, string Locator);

/// <summary>Ziffer der Veranlagungsverfügung.</summary>
public sealed record CatalogAssessmentItem(string Value, string Source, string Locator);

/// <summary>
/// Bedingung, Beleg oder Einzelangabe. Ohne <see cref="Jurisdictions"/> gilt sie für alle Steuerhoheiten des Abzugs bzw.
/// Postens; sonst sagt <see cref="Comparison"/>, warum nicht (<c>difference</c>, <c>one_sided</c>, <c>equivalent</c>).
/// </summary>
public sealed record CatalogStatement(
    CatalogText Text,
    IReadOnlyList<string>? Jurisdictions,
    string? Comparison,
    IReadOnlyList<CatalogSourceReference> Sources);

/// <summary>Posten einer Checkliste mit Einzelangaben und Belegen; <see cref="Comparison"/> wie bei <see cref="CatalogStatement"/>.</summary>
public sealed record CatalogChecklistItem(
    string Id,
    CatalogText Title,
    CatalogText Text,
    IReadOnlyList<string>? Jurisdictions,
    string? Comparison,
    IReadOnlyList<CatalogSourceReference> Sources,
    IReadOnlyList<CatalogStatement>? Details,
    IReadOnlyList<CatalogStatement>? Documents);

/// <summary>
/// Fragekarte, gruppiert Fragen. Mit <see cref="Topics"/> ist sie eine Themenwahl (Task 3.2): Der Text steht über den
/// Kästchen für die Themen, also die Ja/Nein-Fragen der Karte, deren Anzeige von keiner Frage derselben Karte abhängt.
/// </summary>
public sealed record CatalogQuestionCard(string Id, CatalogText Title, CatalogText? Topics = null);

/// <summary>Eine Frage mit Zielfeld im Antwortmodell.</summary>
public sealed record CatalogQuestion(
    string Id,
    string Card,
    string Type,
    CatalogText Text,
    CatalogText? Help,
    string Target,
    string? Repeat,
    IReadOnlyList<CatalogQuestionOption>? Options,
    CatalogInputBounds? Input,
    bool? AllowUnknown,
    CatalogCondition? ShowIf);

/// <summary>Antwortmöglichkeit einer Auswahl.</summary>
public sealed record CatalogQuestionOption(string Value, CatalogText Text);

/// <summary>
/// Ende des Fragebogens, falls TaxBear nicht passt (AK-2.7): Nach der Karte <see cref="Card"/> prüft der Fragebogen die
/// Bedingung; ist sie erfüllt, zeigt er den Text mit dem Link auf die Quelle und endet.
/// </summary>
public sealed record CatalogExit(string Id, string Card, CatalogCondition Condition, CatalogText Text, CatalogSourceReference Source);

/// <summary>Grenzen für Eingaben (Plausibilität, keine Werte aus dem Steuerrecht).</summary>
public sealed record CatalogInputBounds(decimal? Min, decimal? Max);

/// <summary>Bedingung mit genau einem Operator.</summary>
public sealed record CatalogCondition(
    [property: JsonPropertyName("equals")] CatalogFieldValueCondition? EqualsTo,
    CatalogFieldValuesCondition? In,
    CatalogComparisonCondition? GreaterThan,
    CatalogComparisonCondition? LessThan,
    CatalogFieldCondition? Exists,
    CatalogListCondition? Any,
    CatalogCountCondition? Count,
    IReadOnlyList<CatalogCondition>? And,
    IReadOnlyList<CatalogCondition>? Or,
    CatalogCondition? Not);

/// <summary>Feld gleich Text oder Ja/Nein.</summary>
public sealed record CatalogFieldValueCondition(string Field, JsonElement Value);

/// <summary>Feld ist einer der Werte.</summary>
public sealed record CatalogFieldValuesCondition(string Field, IReadOnlyList<string> Values);

/// <summary>Zahlenvergleich mit einem Parameter (<c>be:schluessel</c>).</summary>
public sealed record CatalogComparisonCondition(string Field, string Param);

/// <summary>Feld ist beantwortet.</summary>
public sealed record CatalogFieldCondition(string Field);

/// <summary>Mindestens ein Element der Liste erfüllt die Bedingung.</summary>
public sealed record CatalogListCondition(string List, CatalogCondition Where);

/// <summary>Mindestens <see cref="AtLeast"/> Elemente der Liste erfüllen die Bedingung; Zahl oder Parameterreferenz.</summary>
public sealed record CatalogCountCondition(string List, CatalogCondition? Where, JsonElement AtLeast);

/// <summary>
/// JSON der Katalog-API ohne Reflection, damit Trimming im Client nichts bricht. Leere Felder fallen weg; Schlüssel von
/// Wörterbüchern (Steuerhoheiten, Textschlüssel) bleiben, wie sie im Katalog stehen.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(CatalogIndex))]
[JsonSerializable(typeof(TaxYearCatalog))]
[JsonSerializable(typeof(CatalogQuestionnairePart))]
[JsonSerializable(typeof(CatalogDeductionsPart))]
public sealed partial class CatalogContractJsonContext : JsonSerializerContext;
