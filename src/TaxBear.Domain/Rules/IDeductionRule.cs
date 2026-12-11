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

    RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters);
}

/// <summary>Ergebnis einer Regel: je Steuerhoheit, Steuerart und Bezug eine Zeile, dazu Tipps fürs nächste Jahr.</summary>
public sealed record RuleEvaluation(string RuleId, IReadOnlyList<ResultLine> Lines, IReadOnlyList<Tip> Tips);

/// <summary>Eine Zeile der Auswertung (spec.md, AK-3.1 bis AK-3.3).</summary>
/// <param name="Limit">Höchstbetrag oder Pauschale in CHF, falls bestimmbar.</param>
/// <param name="Deductible">Abziehbarer Betrag in CHF, falls die Eingaben reichen.</param>
/// <param name="Calculation">Berechnungsweg, falls die Regel rechnet.</param>
/// <param name="OpenQuestions">Schlüssel der Texte für «Bitte prüfen» (<c>messages</c> in deductions.yaml).</param>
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
    IReadOnlyList<ParameterRef> UsedParameters);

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

/// <summary>Berechnungsweg als Textschlüssel und Werte. Wo die Texte im Katalog stehen, legt die erste Regel fest, die rechnet.</summary>
public sealed record Calculation(string TextKey, IReadOnlyList<CalculationValue> Values);

/// <summary>Ein benannter Wert im Berechnungsweg, in CHF oder in der Einheit des Parameters.</summary>
public sealed record CalculationValue(string Name, decimal Value);

/// <summary>Schlüssel eines Textes beim Abzug in deductions.yaml (<c>messages</c>).</summary>
public sealed record MessageRef(string Key);

/// <summary>«Tipp fürs nächste Jahr» (spec.md, AK-3.1, Gruppe 4), unabhängig vom Status der Zeilen.</summary>
public sealed record Tip(MessageRef Message, Scope Scope);
