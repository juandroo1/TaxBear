using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Eine Regel je Abzug, rein funktional (plan.md, Abschnitt 3, «Regeln»). Beträge, Sätze und Grenzen kommen nur aus
/// <see cref="TaxYearParameters"/>, ob es den Abzug bei einer Steuerhoheit gibt, aus <see cref="TaxYearParameters.Offer"/>.
/// Fehlt der Abzug im Katalog des Steuerjahrs, liefert die Regel keine Zeilen (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
public interface IDeductionRule
{
    /// <summary>ID des Abzugs in deductions.yaml, z. B. <c>fahrkosten</c>.</summary>
    string Id { get; }

    /// <summary>
    /// Pfade aller Felder, die die Regel liest, z. B. <c>child.birth_year</c>. Ein Test prüft, dass die Regel keine anderen
    /// liest; Listen zählen mit, wenn die Regel ihre Einträge zählt oder durchgeht.
    /// </summary>
    IReadOnlyCollection<string> InputFields { get; }

    /// <summary>Alle Parameter, die die Regel nutzen kann; je Steuerhoheit nur solche, die der Abzug dort im Katalog aufführt.</summary>
    IReadOnlyCollection<ParameterRef> Parameters { get; }

    /// <summary>
    /// Teile der Regel, die es nur in einem Teil der Steuerjahre gibt. <see cref="InputFields"/> und <see cref="Parameters"/>
    /// nennen alle; was im Steuerjahr gilt, sagt <see cref="RuleVariants"/>.
    /// </summary>
    IReadOnlyCollection<RuleVariant> Variants => [];

    RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters);
}

/// <summary>Ergebnis einer Regel: je Steuerhoheit, Steuerart und Bezug eine Zeile, dazu Tipps fürs nächste Jahr.</summary>
public sealed record RuleEvaluation(string RuleId, IReadOnlyList<ResultLine> Lines, IReadOnlyList<Tip> Tips);

/// <summary>Eine Zeile der Auswertung (spec.md, AK-3.1 bis AK-3.3).</summary>
/// <param name="Limit">Höchstbetrag oder Pauschale in CHF, falls bestimmbar.</param>
/// <param name="Deductible">Abziehbarer Betrag in CHF, falls die Eingaben reichen.</param>
/// <param name="Calculation">Berechnungsweg, falls die Regel rechnet.</param>
/// <param name="OpenQuestions">Schlüssel der Texte für «Bitte prüfen» (<c>messages</c> in deductions.yaml).</param>
/// <param name="OpenAnswers">
/// Antworten «weiss nicht», von denen eine Bedingung der Zeile abhängt; nur bei «Bitte prüfen» (Entscheidungsprotokoll vom
/// 2026-12-12, Task 2.3).
/// </param>
/// <param name="UsedParameters">Genutzte Parameter, für die Quellenangaben.</param>
public sealed record ResultLine(
    JurisdictionId Jurisdiction,
    TaxKind TaxKind,
    Scope Scope,
    Applicability Status,
    decimal? Limit,
    decimal? Deductible,
    Calculation? Calculation,
    IReadOnlyList<MessageRef> OpenQuestions,
    IReadOnlyList<OpenAnswer> OpenAnswers,
    IReadOnlyList<ParameterRef> UsedParameters)
{
    /// <summary>Texte aus <c>messages</c>, die die Zeile erklären; sie ändern den Status nicht (Task 6.4d).</summary>
    public IReadOnlyList<MessageRef> Notes { get; init; } = [];

    /// <summary>Eingetragener Betrag, mit dem die Zeile keinen abziehbaren Betrag zeigt (Task 6.4d).</summary>
    public PendingAmount? Pending { get; init; }
}

/// <summary>Status einer Zeile; die Gruppen der Auswertung nach spec.md, AK-3.1.</summary>
public enum Applicability
{
    /// <summary>«Wahrscheinlich möglich»: Die Bedingungen sind nach den Antworten erfüllt.</summary>
    Likely,

    /// <summary>«Bitte prüfen»: Bedingungen teilweise erfüllt oder unklar; mit offener Frage.</summary>
    NeedsCheck,

    /// <summary>«Erhältst du automatisch»: Die Steuerverwaltung gewährt den Abzug laut Quelle selbst.</summary>
    Automatic,

    /// <summary>Die Bedingungen sind nach den Antworten nicht erfüllt.</summary>
    NotApplicable,

    /// <summary>Den Abzug gibt es bei dieser Steuerhoheit nicht («nur Kanton» bzw. «nur Bund»).</summary>
    NotOffered,
}

/// <summary>Namen der Status in den Fallbeispielen.</summary>
public static class Applicabilities
{
    public static NameTable<Applicability> Names { get; } = new(
        (Applicability.Likely, "likely"),
        (Applicability.NeedsCheck, "needs_check"),
        (Applicability.Automatic, "automatic"),
        (Applicability.NotApplicable, "not_applicable"),
        (Applicability.NotOffered, "not_offered"));
}

/// <summary>
/// Berechnungsweg: Schlüssel eines Textes unter <c>calculations</c> beim Abzug in deductions.yaml und die Werte für seine
/// Platzhalter <c>{name}</c> (Entscheidungsprotokoll vom 2026-12-12, Task 2.3). Ohne Beträge erklärt der Text die
/// Berechnungsweise (AK-2.3).
/// </summary>
public sealed record Calculation(string TextKey, IReadOnlyList<CalculationValue> Values);

/// <summary>Wert für den Platzhalter <c>{Name}</c>; ohne Einheit eine reine Zahl, z. B. eine Distanz in km.</summary>
public sealed record CalculationValue(string Name, decimal Value, Unit? Unit);

/// <summary>Antwort «weiss nicht» in einem Feld des Antwortmodells (z. B. <c>person.employer_pass</c>) beim Bezug <see cref="Scope"/>.</summary>
public sealed record OpenAnswer(string Field, Scope Scope);

/// <summary>Schlüssel eines Textes beim Abzug in deductions.yaml (<c>messages</c>, bei einem <see cref="Tip"/> <c>tips</c>).</summary>
public sealed record MessageRef(string Key);

/// <summary>
/// «Tipp fürs nächste Jahr» (spec.md, AK-3.1, Gruppe 4), unabhängig vom Status der Zeilen. Der Schlüssel nennt den Tipp
/// beim Abzug unter <c>tips</c>, mit Text und Quellen (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
/// </summary>
public sealed record Tip(MessageRef Message, Scope Scope);
