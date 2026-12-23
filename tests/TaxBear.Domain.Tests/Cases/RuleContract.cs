using System.Text.RegularExpressions;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Vertrag zwischen Regeln und Katalog (plan.md, Abschnitt 3, «Regeln»; Entscheidungsprotokoll vom 2026-12-11): Was eine
/// Regel liefert, muss zum Katalog des Steuerjahrs passen, damit Status, Beträge und Quellen der Auswertung stimmen.
/// </summary>
internal static partial class RuleContract
{
    /// <summary>
    /// Angaben der Regel gegen den Katalog: Eingabefelder gibt es im Antwortmodell, und je Steuerhoheit nutzt die Regel
    /// nur Parameter, die der Abzug dort in deductions.yaml aufführt (AK-6.2). Teile der Regel, die es im Steuerjahr nicht
    /// gibt (<see cref="RuleVariant"/>), zählen nicht. Fehlt der Abzug im Katalog, entfällt die Prüfung der Parameter.
    /// </summary>
    public static IEnumerable<string> CheckDeclaration(IDeductionRule rule, TaxYearParameters parameters)
    {
        foreach (var path in rule.InputFields.Where(path => AnswerModel.Find(path) is null))
        {
            yield return $"InputFields: Das Feld «{path}» gibt es im Antwortmodell nicht.";
        }

        if (parameters.Offer(rule.Id) is not { } offer)
        {
            yield break;
        }

        foreach (var reference in rule.ParametersIn(offer.Parameters))
        {
            if (!offer.Jurisdictions.TryGetValue(reference.Jurisdiction, out var offered))
            {
                yield return $"Parameters: {reference}: Den Abzug gibt es im Katalog {parameters.TaxYear} bei {reference.Jurisdiction} nicht.";
            }
            else if (!offered.Parameters.Contains(reference))
            {
                yield return $"Parameters: {reference} steht im Katalog {parameters.TaxYear} beim Abzug nicht unter {reference.Jurisdiction}.parameters (AK-6.2).";
            }
        }
    }

    /// <summary>
    /// Eine Auswertung gegen Katalog und Profil. Dazu gehören die Eigenschaften aus Task 2.11 (Entscheidungsprotokoll vom
    /// 2026-12-13): Kein abziehbarer Betrag übersteigt seinen Höchstbetrag, und keine Zeile ist ohne Quelle, weder beim
    /// Abzug noch bei den Parametern, die sie nutzt.
    /// </summary>
    public static IEnumerable<string> Check(IDeductionRule rule, RuleEvaluation evaluation, TaxpayerProfile profile, TaxYearParameters parameters, TaxYearCatalog catalog)
    {
        if (evaluation.RuleId != rule.Id)
        {
            yield return $"Die Auswertung nennt die Regel «{evaluation.RuleId}» statt «{rule.Id}».";
        }

        if (parameters.Offer(rule.Id) is not { } offer)
        {
            if (evaluation.Lines.Count > 0 || evaluation.Tips.Count > 0)
            {
                yield return $"Den Abzug gibt es im Katalog {parameters.TaxYear} nicht; die Regel darf weder Zeilen noch Tipps liefern.";
            }

            yield break;
        }

        var deduction = catalog.Deductions.Single(deduction => deduction.Id == rule.Id);
        var messages = deduction.Messages?.Keys.ToHashSet(StringComparer.Ordinal) ?? [];
        var keys = new HashSet<LineKey>();
        foreach (var line in evaluation.Lines)
        {
            var key = LineKey.Of(line);
            var jurisdiction = line.Jurisdiction;
            if (!keys.Add(key))
            {
                yield return $"{key}: Die Zeile kommt mehrfach vor.";
            }

            if (!parameters.Jurisdictions.Contains(jurisdiction))
            {
                yield return $"{key}: Die Steuerhoheit {jurisdiction} gibt es im Katalog {parameters.TaxYear} nicht.";
            }
            else if (!parameters.TaxKindsOf(jurisdiction).Contains(line.TaxKind))
            {
                yield return $"{key}: Diese Steuerart gibt es bei {jurisdiction} nicht.";
            }

            if (line.Status == Applicability.NotOffered)
            {
                if (offer.IsOffered(jurisdiction))
                {
                    yield return $"{key}: «gibt es nicht», obwohl der Abzug bei {jurisdiction} in deductions.yaml steht.";
                }
            }
            else if (!offer.IsOffered(jurisdiction, line.TaxKind))
            {
                yield return $"{key}: Den Abzug gibt es nach deductions.yaml bei {jurisdiction} für diese Steuerart nicht; die Regel liefert {LineText.Describe(line)}.";
            }

            if (line.Status == Applicability.Automatic && !(offer.Jurisdictions.TryGetValue(jurisdiction, out var offered) && offered.Automatic))
            {
                yield return $"{key}: «automatisch» nur, wenn deductions.yaml den Abzug bei {jurisdiction} mit automatic: true führt.";
            }

            if (AnswerModel.Entity(profile, line.Scope) is null)
            {
                yield return $"{key}: Den Bezug {line.Scope} gibt es im Profil nicht.";
            }

            if (line.Limit < 0 || line.Deductible < 0)
            {
                yield return $"{key}: Beträge sind nicht negativ; die Regel liefert {LineText.Describe(line)}.";
            }

            if (line.Limit is { } limit && line.Deductible is { } deductible && deductible > limit)
            {
                yield return $"{key}: Der abziehbare Betrag übersteigt den Höchstbetrag; die Regel liefert {LineText.Describe(line)}.";
            }

            if (line.Status != Applicability.NotOffered
                && deduction.Jurisdictions.TryGetValue(jurisdiction.Value, out var entry)
                && !HasSources(entry.Sources, catalog))
            {
                yield return $"{key}: Der Abzug nennt bei {jurisdiction} keine Quelle aus dem Register.";
            }

            if (line.Status == Applicability.NeedsCheck && line.OpenQuestions.Count == 0 && line.OpenAnswers.Count == 0)
            {
                yield return $"{key}: «Bitte prüfen» braucht eine offene Frage (OpenQuestions) oder eine Antwort «weiss nicht» (OpenAnswers).";
            }

            if (line.Status != Applicability.NeedsCheck && line.OpenAnswers.Count > 0)
            {
                yield return $"{key}: Antworten «weiss nicht» (OpenAnswers) gibt es nur bei «Bitte prüfen».";
            }

            foreach (var problem in line.OpenAnswers.SelectMany(answer => CheckOpenAnswer(rule, answer, profile, parameters.TaxYear)))
            {
                yield return $"{key}: {problem}";
            }

            foreach (var problem in CheckCalculation(line.Calculation, deduction.Calculations))
            {
                yield return $"{key}: {problem}";
            }

            foreach (var message in line.OpenQuestions.Where(message => !messages.Contains(message.Key)))
            {
                yield return $"{key}: Den Text «{message.Key}» gibt es beim Abzug unter messages nicht.";
            }

            foreach (var used in line.UsedParameters)
            {
                if (!rule.Parameters.Contains(used))
                {
                    yield return $"{key}: {used} fehlt in Parameters der Regel.";
                }

                if (used.Jurisdiction != jurisdiction)
                {
                    yield return $"{key}: {used} gehört zu einer anderen Steuerhoheit.";
                }

                if (!HasSource(used, catalog))
                {
                    yield return $"{key}: {used} hat im Katalog keine Quelle aus dem Register mit Fundstelle.";
                }
            }
        }

        // Tipps stehen beim Abzug unter tips, mit Text und Quellen (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
        foreach (var tip in evaluation.Tips)
        {
            if (deduction.Tips?.ContainsKey(tip.Message.Key) != true)
            {
                yield return $"Tipp {tip.Scope}: Den Tipp «{tip.Message.Key}» gibt es beim Abzug unter tips nicht.";
            }

            if (evaluation.Tips.Count(other => other == tip) > 1)
            {
                yield return $"Tipp {tip.Scope}: «{tip.Message.Key}» kommt mehrfach vor.";
            }

            if (AnswerModel.Entity(profile, tip.Scope) is null)
            {
                yield return $"Tipp {tip.Scope}: Diesen Bezug gibt es im Profil nicht.";
            }
        }
    }

    /// <summary>
    /// Eine Antwort «weiss nicht» nennt ein gefragtes Feld, das die Regel liest, beim passenden Bezug, und im Profil steht
    /// dort wirklich «weiss nicht» (Entscheidungsprotokoll vom 2026-12-12, Task 2.3).
    /// </summary>
    private static IEnumerable<string> CheckOpenAnswer(IDeductionRule rule, OpenAnswer answer, TaxpayerProfile profile, int taxYear)
    {
        var label = $"«weiss nicht» bei {answer.Field} {answer.Scope}";
        if (!rule.InputFields.Contains(answer.Field))
        {
            yield return $"{label}: Das Feld fehlt in InputFields der Regel.";
        }

        if (AnswerModel.Find(answer.Field) is not { } field)
        {
            yield return $"{label}: Das Feld gibt es im Antwortmodell nicht.";
        }
        else if (field.IsDerived)
        {
            yield return $"{label}: Das Feld ist berechnet; zu nennen ist das Feld, nach dem gefragt wird.";
        }
        else if (field.Owner != answer.Scope.Kind)
        {
            yield return $"{label}: Das Feld gehört nicht zu diesem Bezug.";
        }
        else if (AnswerModel.Entity(profile, answer.Scope) is not { } entity)
        {
            yield return $"{label}: Den Bezug gibt es im Profil nicht.";
        }
        else if (field.Read(entity, taxYear).State != AnswerState.Unknown)
        {
            yield return $"{label}: Im Profil steht dort nicht «weiss nicht».";
        }
    }

    /// <summary>
    /// Der Berechnungsweg nennt einen Text unter <c>calculations</c> des Abzugs, und dessen Platzhalter sind genau die
    /// Namen der Werte, in jeder Sprache.
    /// </summary>
    private static IEnumerable<string> CheckCalculation(Calculation? calculation, IReadOnlyDictionary<string, CatalogText>? texts)
    {
        if (calculation is null)
        {
            yield break;
        }

        var label = $"Berechnungsweg «{calculation.TextKey}»";
        if (texts?.GetValueOrDefault(calculation.TextKey) is not { } text)
        {
            yield return $"{label}: Den Text gibt es beim Abzug unter calculations nicht.";
            yield break;
        }

        var names = calculation.Values.Select(value => value.Name).ToList();
        if (names.Distinct(StringComparer.Ordinal).Count() != names.Count)
        {
            yield return $"{label}: Ein Wert kommt mehrfach vor.";
        }

        foreach (var (language, wording) in new[] { ("de", text.De), ("fr", text.Fr) })
        {
            if (wording is null)
            {
                continue;
            }

            var placeholders = ValuePlaceholder().Matches(wording).Select(match => match.Groups["name"].Value).ToHashSet(StringComparer.Ordinal);
            if (!placeholders.SetEquals(names))
            {
                yield return $"{label}: Die Platzhalter ({language}) [{string.Join(", ", placeholders.Order(StringComparer.Ordinal))}] passen nicht zu den Werten [{string.Join(", ", names.Order(StringComparer.Ordinal))}].";
            }
        }

        foreach (var value in calculation.Values.Where(value => value.Value < 0))
        {
            yield return $"{label}: Der Wert {value.Name} ist negativ.";
        }
    }

    /// <summary>Mindestens eine Fundstelle, und jede nennt eine Quelle aus dem Register des Katalogs.</summary>
    public static bool HasSources(IReadOnlyList<CatalogSourceReference> references, TaxYearCatalog catalog) =>
        references.Count > 0
        && references.All(reference => !string.IsNullOrWhiteSpace(reference.Locator) && IsRegistered(reference.Source, catalog));

    /// <summary>Der Parameter steht im Katalog, mit einer Quelle aus dem Register und einer Fundstelle.</summary>
    public static bool HasSource(ParameterRef reference, TaxYearCatalog catalog) =>
        catalog.Parameters.TryGetValue(reference.Jurisdiction.Value, out var parameters)
        && parameters.FirstOrDefault(parameter => parameter.Key == reference.Key) is { } parameter
        && !string.IsNullOrWhiteSpace(parameter.Locator)
        && IsRegistered(parameter.Source, catalog);

    private static bool IsRegistered(string source, TaxYearCatalog catalog) => catalog.Sources.Any(entry => entry.Id == source);

    [GeneratedRegex("\\{(?<name>[a-z0-9]+(_[a-z0-9]+)*)\\}")]
    private static partial Regex ValuePlaceholder();
}
