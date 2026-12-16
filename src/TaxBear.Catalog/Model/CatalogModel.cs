using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaxBear.Catalog.Model;

// Abbild der Schemas in catalog/schemas. Gelesen wird erst, wenn die Datei dem Schema entspricht; der JSON-Kontext lehnt
// Felder ab, die hier fehlen, damit Schema und Modell nicht auseinanderlaufen.

/// <summary>Text für Nutzer, Deutsch zuerst, Französisch vorbereitet.</summary>
public sealed record LocalizedText(string De, string? Fr = null);

/// <summary>Fundstelle in einer Quelle aus dem Register des Steuerjahrs.</summary>
public sealed record SourceReference(string Source, string Locator);

/// <summary>Verifizierungsvermerk; setzt nur Sandro (CLAUDE.md, «Fachliche Korrektheit»).</summary>
public sealed record Verification(string By, string At, string Fingerprint);

/// <summary><c>catalog.yaml</c>.</summary>
public sealed record CatalogDocument(
    int TaxYear,
    string Status,
    string? PublishedOn,
    string TaxpayerKind,
    IReadOnlyDictionary<string, JurisdictionDefinition> Jurisdictions);

/// <summary>Steuerhoheit eines Steuerjahrs mit ihren Steuerarten (Einkommen, Vermögen).</summary>
public sealed record JurisdictionDefinition(IReadOnlyList<string> TaxKinds);

/// <summary><c>sources.yaml</c>, das Quellenregister.</summary>
public sealed record SourceRegisterDocument(int TaxYear, IReadOnlyList<SourceEntry> Sources);

/// <summary>Eine Quelle im Register.</summary>
public sealed record SourceEntry(
    string Id,
    string Title,
    string Publisher,
    IReadOnlyList<string> Jurisdictions,
    string Kind,
    string Version,
    string Url,
    string Retrieved,
    string MediaType,
    long Size,
    string Sha256,
    string ArchiveFile,
    string? ArchiveUrl,
    string? ArchiveNote,
    IReadOnlyList<string> Topics,
    string? Note);

/// <summary><c>parameters.&lt;steuerhoheit&gt;.yaml</c>.</summary>
public sealed record ParametersDocument(IReadOnlyList<ParameterEntry> Parameters);

/// <summary>Ein Parameter. <see cref="Value"/> ist eine Zahl, bei der Einheit <c>month_day</c> ein Text, oder leer.</summary>
public sealed record ParameterEntry(
    string Key,
    string Kind,
    string Unit,
    string Scope,
    JsonElement? Value,
    string Source,
    string Locator,
    string? Note,
    Verification? Verified);

/// <summary><c>deductions.yaml</c>.</summary>
public sealed record DeductionsDocument(IReadOnlyList<DeductionEntry> Deductions);

/// <summary>Ein Abzug, ein Hinweis oder eine Checkliste.</summary>
public sealed record DeductionEntry(
    string Id,
    string Type,
    LocalizedText Title,
    LocalizedText Summary,
    string Scope,
    IReadOnlyDictionary<string, DeductionJurisdiction> Jurisdictions,
    DeductionLocation? Location,
    DeductionTaxme? Taxme,
    AssessmentItem? AssessmentItem,
    IReadOnlyList<Statement>? Conditions,
    IReadOnlyList<Statement>? Documents,
    IReadOnlyList<ChecklistItem>? Items,
    IReadOnlyDictionary<string, LocalizedText>? Messages,
    IReadOnlyDictionary<string, LocalizedText>? Calculations,
    IReadOnlyDictionary<string, DeductionTip>? Tips,
    string? Note,
    Verification? Verified);

/// <summary>Tipp fürs nächste Jahr mit Quellen; die Regeln nennen ihn mit seinem Schlüssel (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).</summary>
public sealed record DeductionTip(LocalizedText Text, IReadOnlyList<SourceReference> Sources);

/// <summary>Angaben eines Abzugs je Steuerhoheit.</summary>
public sealed record DeductionJurisdiction(
    IReadOnlyList<string> TaxKinds,
    bool Automatic,
    IReadOnlyList<string>? Parameters,
    IReadOnlyList<SourceReference> Sources);

/// <summary>Ort in der Steuererklärung nach der Wegleitung des Jahres <see cref="GuideYear"/> (AK-3.2).</summary>
public sealed record DeductionLocation(
    LocalizedText? Section,
    LocalizedText? FormField,
    int GuideYear,
    string Source,
    string Locator);

/// <summary>
/// Ort in TaxMe-Online nach der Ausgabe für das Steuerjahr <see cref="TaxmeYear"/>: Pfad im Menü und auf Wunsch Abschnitt
/// oder Feld auf der Seite (AK-3.2; Entscheidungsprotokoll vom 2026-12-16, Task 7.6).
/// </summary>
public sealed record DeductionTaxme(
    LocalizedText Path,
    LocalizedText? Detail,
    int TaxmeYear,
    string Source,
    string Locator);

/// <summary>Ziffer der Veranlagungsverfügung.</summary>
public sealed record AssessmentItem(string Value, string Source, string Locator);

/// <summary>
/// Bedingung oder Beleg mit Quellen; ohne <see cref="Jurisdictions"/> gilt er für alle Steuerhoheiten des Abzugs.
/// <see cref="Comparison"/> steht genau dann, wenn die Angabe nur für einen Teil davon gilt (<see cref="StatementComparison"/>).
/// </summary>
public sealed record Statement(
    LocalizedText Text,
    IReadOnlyList<string>? Jurisdictions,
    string? Comparison,
    IReadOnlyList<SourceReference> Sources);

/// <summary>
/// Warum eine Angabe nur für einen Teil der Steuerhoheiten ihres Abzugs bzw. Postens gilt (Entscheidungsprotokoll vom
/// 2026-12-11, Task 1.8c).
/// </summary>
public static class StatementComparison
{
    /// <summary>Die Quellen regeln den Punkt bei Kanton und Bund verschieden, oder es gibt ihn nur bei einer Steuerhoheit.</summary>
    public const string Difference = "difference";

    /// <summary>Nur Quellen einer Seite nennen den Punkt; die Seite ergibt sich aus dem Präfix der Quellen-ID.</summary>
    public const string OneSided = "one_sided";

    /// <summary>Den Punkt gibt es bei beiden; die Angabe steht je Steuerhoheit mit eigenen Quellen oder Parametern.</summary>
    public const string Equivalent = "equivalent";
}

/// <summary>
/// Posten einer Checkliste. <see cref="Details"/> sind Einzelangaben mit eigenen Quellen, auf Wunsch nur für einzelne
/// Steuerhoheiten des Postens (Entscheidungsprotokoll vom 2026-12-11). <see cref="Comparison"/> wie bei <see cref="Statement"/>.
/// </summary>
public sealed record ChecklistItem(
    string Id,
    LocalizedText Title,
    LocalizedText Text,
    IReadOnlyList<string>? Jurisdictions,
    string? Comparison,
    IReadOnlyList<SourceReference> Sources,
    IReadOnlyList<Statement>? Details,
    IReadOnlyList<Statement>? Documents);

/// <summary><c>questions.yaml</c>; <see cref="Exits"/> ist optional.</summary>
public sealed record QuestionsDocument(IReadOnlyList<QuestionCard> Cards, IReadOnlyList<QuestionEntry> Questions, IReadOnlyList<ExitEntry>? Exits);

/// <summary>Fragekarte, gruppiert Fragen; <see cref="Topics"/> ist der Text der Themenwahl, falls die Karte eine ist.</summary>
public sealed record QuestionCard(string Id, LocalizedText Title, LocalizedText? Topics);

/// <summary>Eine Frage mit Zielfeld im Antwortmodell.</summary>
public sealed record QuestionEntry(
    string Id,
    string Card,
    string Type,
    LocalizedText Text,
    LocalizedText? Help,
    string Target,
    string? Repeat,
    IReadOnlyList<QuestionOption>? Options,
    InputBounds? Input,
    bool? AllowUnknown,
    Condition? ShowIf);

/// <summary>Antwortmöglichkeit einer Auswahl.</summary>
public sealed record QuestionOption(string Value, LocalizedText Text);

/// <summary>Ende des Fragebogens, falls TaxBear nicht passt (AK-2.7), geprüft nach der Karte <see cref="Card"/>.</summary>
public sealed record ExitEntry(string Id, string Card, Condition Condition, LocalizedText Text, SourceReference Source);

/// <summary>Grenzen für Eingaben (Plausibilität, keine Werte aus dem Steuerrecht).</summary>
public sealed record InputBounds(decimal? Min, decimal? Max);

/// <summary>Bedingung mit genau einem Operator.</summary>
public sealed record Condition(
    [property: JsonPropertyName("equals")] FieldValueCondition? EqualsTo,
    FieldValuesCondition? In,
    ComparisonCondition? GreaterThan,
    ComparisonCondition? LessThan,
    FieldCondition? Exists,
    ListCondition? Any,
    CountCondition? Count,
    IReadOnlyList<Condition>? And,
    IReadOnlyList<Condition>? Or,
    Condition? Not);

/// <summary>Feld gleich Text oder Ja/Nein.</summary>
public sealed record FieldValueCondition(string Field, JsonElement Value);

/// <summary>Feld ist einer der Werte.</summary>
public sealed record FieldValuesCondition(string Field, IReadOnlyList<string> Values);

/// <summary>Zahlenvergleich mit einem Parameter (<c>be:schluessel</c>).</summary>
public sealed record ComparisonCondition(string Field, string Param);

/// <summary>Feld ist beantwortet.</summary>
public sealed record FieldCondition(string Field);

/// <summary>Mindestens ein Element der Liste erfüllt die Bedingung.</summary>
public sealed record ListCondition(string List, Condition Where);

/// <summary>Mindestens <see cref="AtLeast"/> Elemente der Liste erfüllen die Bedingung; Zahl oder Parameterreferenz.</summary>
public sealed record CountCondition(string List, Condition? Where, JsonElement AtLeast);

/// <summary>Liest die Katalogdateien ohne Reflection.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(CatalogDocument))]
[JsonSerializable(typeof(SourceRegisterDocument))]
[JsonSerializable(typeof(ParametersDocument))]
[JsonSerializable(typeof(DeductionsDocument))]
[JsonSerializable(typeof(QuestionsDocument))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;
