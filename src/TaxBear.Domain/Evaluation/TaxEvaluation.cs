using TaxBear.Domain.Catalog;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Evaluation;

/// <summary>Gruppen der Auswertung in der Reihenfolge von spec.md, AK-3.1.</summary>
public enum ResultGroup
{
    /// <summary>«Wahrscheinlich möglich».</summary>
    Likely,

    /// <summary>«Bitte prüfen».</summary>
    NeedsCheck,

    /// <summary>«Erhältst du automatisch».</summary>
    Automatic,

    /// <summary>«Tipp fürs nächste Jahr».</summary>
    NextYear,
}

/// <summary>
/// Die Auswertung eines Steuerjahrs (spec.md, AK-3.1 bis AK-3.5; Entscheidungsprotokoll vom 2026-12-14, Task 4.1): die
/// Gruppen mit ihren Karten und die Tipps fürs nächste Jahr. Gruppen ohne Karte fehlen. <see cref="HasOpenQuestions"/>:
/// Die Auswertung kommt vor dem Ende des Fragebogens, mit offenen Fragen als «weiss nicht» (Spec 002, AK-4.4).
/// </summary>
public sealed record TaxEvaluation(int TaxYear, IReadOnlyList<CardGroup> Groups, IReadOnlyList<TipCard> Tips, bool HasOpenQuestions = false)
{
    /// <summary>Mindestens eine Karte oder ein Tipp.</summary>
    public bool HasResults => Groups.Count > 0 || Tips.Count > 0;
}

/// <summary>Eine Gruppe mit ihren Karten in der Reihenfolge von deductions.yaml.</summary>
public sealed record CardGroup(ResultGroup Group, IReadOnlyList<DeductionCard> Cards);

/// <summary>
/// Ergebniskarte eines Abzugs, eines Hinweises oder einer Checkliste.
/// </summary>
/// <param name="ShowsDifference">Vermerk «Kanton und Bund unterschiedlich» (AK-3.3; Entscheidungsprotokoll vom 2026-12-11).</param>
/// <param name="OnlyJurisdiction">Die einzige Steuerhoheit, bei der es den Abzug gibt, falls der Katalog mehrere kennt.</param>
/// <param name="Items">Posten einer Checkliste; leer, wenn alle betroffenen Personen nur einen Hinweis bekommen.</param>
public sealed record DeductionCard(
    CatalogDeduction Deduction,
    ResultGroup Group,
    bool ShowsDifference,
    JurisdictionId? OnlyJurisdiction,
    ResolvedText Title,
    ResolvedText Summary,
    IReadOnlyList<ScopeBlock> Scopes,
    IReadOnlyList<StatementView> Conditions,
    IReadOnlyList<StatementView> Documents,
    LocationView? Location,
    TaxmeView? Taxme,
    CatalogAssessmentItem? AssessmentItem,
    IReadOnlyList<ChecklistItemView> Items,
    IReadOnlyList<SourceView> Sources)
{
    public string Id => Deduction.Id;

    /// <summary>Der Eintrag und alle seine Parameter sind verifiziert; sonst nur im Demo-Modus sichtbar, mit «Nicht geprüft».</summary>
    public bool IsVerified => Deduction.Verified;
}

/// <summary>Zeilen eines Bezugs: je Steuerart eine Reihe, dazu Texte für «Bitte prüfen» und offene Antworten.</summary>
public sealed record ScopeBlock(Scope Scope, IReadOnlyList<TaxKindRow> Rows, IReadOnlyList<MessageView> Messages, IReadOnlyList<OpenAnswerView> OpenAnswers)
{
    /// <summary>Eingetragener Betrag, mit dem der Abzug keinen abziehbaren Betrag zeigt (Task 6.4d).</summary>
    public PendingView? Pending { get; init; }
}

/// <summary>
/// Eingetragene Beträge ohne sichtbare Wirkung und die Antworten, die für die Berechnung fehlen, mit Frage und Karte. Ohne
/// fehlende Antwort rechnet TaxBear in diesem Fall nicht mit dem Betrag.
/// </summary>
public sealed record PendingView(IReadOnlyList<decimal> Amounts, IReadOnlyList<OpenAnswerView> Missing);

/// <summary>Spalten einer Steuerart, je Steuerhoheit eine oder eine gemeinsame für Kanton und Bund.</summary>
public sealed record TaxKindRow(TaxKind TaxKind, IReadOnlyList<ResultCell> Cells);

/// <summary>Spalte einer Reihe für eine oder mehrere Steuerhoheiten mit gleichem Inhalt.</summary>
public sealed record ResultCell(
    IReadOnlyList<JurisdictionId> Jurisdictions,
    Applicability Status,
    decimal? Limit,
    decimal? Deductible,
    ResolvedText? Calculation)
{
    /// <summary>Den Höchstbetrag zeigt die Karte nur, wenn er vom abziehbaren Betrag abweicht oder dieser fehlt.</summary>
    public bool ShowsLimit => Limit is { } limit && Deductible != limit;
}

/// <summary>Text für «Bitte prüfen»; <see cref="Jurisdictions"/> nennt die Steuerhoheiten, wenn er nicht alle betrifft.</summary>
public sealed record MessageView(string Key, IReadOnlyList<JurisdictionId> Jurisdictions, ResolvedText Text);

/// <summary>
/// Antwort «weiss nicht» mit der Frage und der Karte, auf der sie steht, falls der Fragebogen sie zeigt.
/// <see cref="Unanswered"/>: Die Frage ist offen, und die Auswertung hat «weiss nicht» ergänzt (Spec 002, AK-4.4).
/// </summary>
public sealed record OpenAnswerView(OpenAnswer Answer, VisibleCard? Card, FlowQuestion? Question, bool Unanswered = false);

/// <summary>Wie die Karte vermerkt, dass eine Angabe nicht für alle Steuerhoheiten gilt.</summary>
public enum StatementNote
{
    /// <summary>Gilt für alle Steuerhoheiten des Abzugs bzw. Postens.</summary>
    None,

    /// <summary>Die Quellen regeln den Punkt verschieden: «Nur Kanton:» bzw. «Nur Bund:».</summary>
    Only,

    /// <summary>Nur Quellen einer Seite nennen den Punkt: «Steht nur in Quellen des Kantons.» bzw. «… des Bundes.».</summary>
    OneSided,

    /// <summary>Gleichwertige Angaben, die verschieden lauten: «Kanton:» bzw. «Bund:».</summary>
    Jurisdiction,
}

/// <summary>Bedingung, Beleg oder Einzelangabe zur Anzeige.</summary>
public sealed record StatementView(ResolvedText Text, StatementNote Note, IReadOnlyList<JurisdictionId> Jurisdictions);

/// <summary>Ort in der Steuererklärung; <see cref="GuideYear"/> vor dem Steuerjahr heisst «gemäss Wegleitung &lt;Jahr&gt;».</summary>
public sealed record LocationView(ResolvedText? Section, ResolvedText? FormField, int GuideYear, bool FromEarlierGuide);

/// <summary>
/// Ort in TaxMe-Online; <see cref="TaxmeYear"/> vor dem Steuerjahr heisst «gemäss TaxMe-Online &lt;Jahr&gt;» (AK-3.2;
/// Entscheidungsprotokoll vom 2026-12-16, Task 7.6).
/// </summary>
public sealed record TaxmeView(ResolvedText Path, ResolvedText? Detail, int TaxmeYear, bool FromEarlierTaxme);

/// <summary>Posten einer Checkliste mit Einzelangaben und Belegen.</summary>
public sealed record ChecklistItemView(
    string Id,
    ResolvedText Title,
    ResolvedText Text,
    StatementNote Note,
    IReadOnlyList<JurisdictionId> Jurisdictions,
    IReadOnlyList<StatementView> Details,
    IReadOnlyList<StatementView> Documents);

/// <summary>Eine Quelle der Karte mit ihren Fundstellen in der Reihenfolge, in der die Karte sie nennt.</summary>
public sealed record SourceView(CatalogSource Source, IReadOnlyList<string> Locators);

/// <summary>
/// Tipps eines Abzugs fürs nächste Jahr (AK-3.1, Gruppe 4) mit den Quellen ihrer Texte (Entscheidungsprotokoll vom
/// 2026-12-14, Task 4.1b).
/// </summary>
public sealed record TipCard(CatalogDeduction Deduction, ResolvedText Title, IReadOnlyList<TipView> Tips, IReadOnlyList<SourceView> Sources)
{
    /// <summary>
    /// Der Eintrag und alle seine Parameter sind verifiziert; sonst nur im Demo-Modus sichtbar, mit «Nicht geprüft» (Spec 002,
    /// AK-1.2).
    /// </summary>
    public bool IsVerified => Deduction.Verified;
}

/// <summary>Ein Tipp mit seinem Bezug.</summary>
public sealed record TipView(Scope Scope, ResolvedText Text);
