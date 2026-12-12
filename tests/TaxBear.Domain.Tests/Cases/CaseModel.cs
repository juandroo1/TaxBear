using System.Globalization;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Ein Fallbeispiel aus <c>tests/cases/&lt;jahr&gt;</c> (plan.md, Abschnitt 4, «Fallbeispiele»): Profil und erwartete Zeilen
/// je Regel, mit Begründung und Quellen. Die erwarteten Werte kommen aus den Quellen; Sandro leitet sie her oder prüft und
/// bestätigt sie, wo Claude sie hergeleitet hat (Entscheidungsprotokoll vom 2026-12-12).
/// </summary>
internal sealed record CaseFile(string Name, int TaxYear, string Title, TaxpayerProfile Profile, IReadOnlyDictionary<string, ExpectedRule> Expected);

/// <summary>Erwartung zu einer Regel; fehlende Zeilen ergeben «nicht anwendbar» oder «gibt es nicht».</summary>
internal sealed record ExpectedRule(string Reason, IReadOnlyList<CaseSource> Sources, IReadOnlyList<ExpectedLine> Lines);

/// <summary>Quelle aus dem Register des Steuerjahrs mit Fundstelle.</summary>
internal sealed record CaseSource(string Source, string Locator);

/// <summary>Eine erwartete Zeile; ohne Betrag heisst: Die Regel liefert dort keinen.</summary>
internal sealed record ExpectedLine(JurisdictionId Jurisdiction, TaxKind TaxKind, Scope Scope, Applicability Status, decimal? Limit, decimal? Deductible)
{
    public LineKey Key => new(Jurisdiction, TaxKind, Scope);

    public override string ToString() => LineText.Describe(Status, Limit, Deductible);
}

/// <summary>Steuerhoheit, Steuerart und Bezug: Je Schlüssel liefert eine Regel höchstens eine Zeile.</summary>
internal readonly record struct LineKey(JurisdictionId Jurisdiction, TaxKind TaxKind, Scope Scope)
{
    public static LineKey Of(ResultLine line) => new(line.Jurisdiction, line.TaxKind, line.Scope);

    public override string ToString() => $"{Jurisdiction} {TaxKinds.Names.NameOf(TaxKind)} {Scope}";
}

/// <summary>Alle Fallbeispiele eines Steuerjahrs, die Liste der Regeln ohne volle Abdeckung und die Fehler beim Laden.</summary>
internal sealed record CaseSet(int TaxYear, IReadOnlyList<CaseFile> Cases, IReadOnlyList<string> Pending, IReadOnlyList<string> Issues);

/// <summary>Zeilen und Auswertungen als Text, für Meldungen und Vergleiche.</summary>
internal static class LineText
{
    public static bool Applies(Applicability status) => status is not (Applicability.NotApplicable or Applicability.NotOffered);

    public static string Describe(Applicability status, decimal? limit, decimal? deductible) =>
        Applicabilities.Names.NameOf(status)
        + (limit is { } max ? string.Create(CultureInfo.InvariantCulture, $", Höchstbetrag {max}") : string.Empty)
        + (deductible is { } amount ? string.Create(CultureInfo.InvariantCulture, $", abziehbar {amount}") : string.Empty);

    public static string Describe(ResultLine line) => Describe(line.Status, line.Limit, line.Deductible);

    /// <summary>Alle Angaben einer Auswertung in fester Form; gleiche Auswertungen ergeben denselben Text.</summary>
    public static string Describe(RuleEvaluation evaluation)
    {
        var lines = evaluation.Lines.Select(line => string.Create(
            CultureInfo.InvariantCulture,
            $"{LineKey.Of(line)}: {Describe(line)}; Berechnung {Calculation(line.Calculation)}; offen [{string.Join(", ", line.OpenQuestions.Select(message => message.Key))}]; weiss nicht [{string.Join(", ", line.OpenAnswers.Select(answer => $"{answer.Field} {answer.Scope}"))}]; Parameter [{string.Join(", ", line.UsedParameters)}]"));
        var tips = evaluation.Tips.Select(tip => $"Tipp {tip.Scope}: {tip.Message.Key}");
        return $"{evaluation.RuleId} {{ {string.Join(" | ", lines.Concat(tips))} }}";
    }

    private static string Calculation(Calculation? calculation) =>
        calculation is null
            ? "-"
            : string.Create(CultureInfo.InvariantCulture, $"{calculation.TextKey}({string.Join(", ", calculation.Values.Select(value => $"{value.Name}={value.Value}{(value.Unit is { } unit ? " " + Units.Names.NameOf(unit) : string.Empty)}"))})");
}
