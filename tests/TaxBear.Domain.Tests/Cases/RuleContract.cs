using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Vertrag zwischen Regeln und Katalog (plan.md, Abschnitt 3, «Regeln»; Entscheidungsprotokoll vom 2026-12-11): Was eine
/// Regel liefert, muss zum Katalog des Steuerjahrs passen, damit Status, Beträge und Quellen der Auswertung stimmen.
/// </summary>
internal static class RuleContract
{
    /// <summary>
    /// Angaben der Regel gegen den Katalog: Eingabefelder gibt es im Antwortmodell, und je Steuerhoheit nutzt die Regel
    /// nur Parameter, die der Abzug dort in deductions.yaml aufführt (AK-6.2). Fehlt der Abzug im Katalog, entfällt die
    /// Prüfung der Parameter.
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

        foreach (var reference in rule.Parameters)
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

    /// <summary>Eine Auswertung gegen Katalog und Profil.</summary>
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

        var messages = catalog.Deductions.Single(deduction => deduction.Id == rule.Id).Messages?.Keys.ToHashSet(StringComparer.Ordinal) ?? [];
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

            if (line.Status == Applicability.NeedsCheck && line.OpenQuestions.Count == 0)
            {
                yield return $"{key}: «Bitte prüfen» braucht mindestens eine offene Frage (OpenQuestions).";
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
            }
        }

        foreach (var tip in evaluation.Tips)
        {
            if (!messages.Contains(tip.Message.Key))
            {
                yield return $"Tipp {tip.Scope}: Den Text «{tip.Message.Key}» gibt es beim Abzug unter messages nicht.";
            }

            if (AnswerModel.Entity(profile, tip.Scope) is null)
            {
                yield return $"Tipp {tip.Scope}: Diesen Bezug gibt es im Profil nicht.";
            }
        }
    }
}
