using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Wertet jede Regel an jedem Fallbeispiel aus und vergleicht mit den erwarteten Zeilen (plan.md, Abschnitt 4,
/// «Fallbeispiele»; Entscheidungsprotokoll vom 2026-12-11). Erwartungen zu Regeln, die es noch nicht gibt, bleiben
/// unberührt.
/// </summary>
internal static class CaseRunner
{
    public static IReadOnlyList<string> Run(CaseSet set, IReadOnlyList<IDeductionRule> rules, TaxYearCatalog catalog)
    {
        var parameters = TaxYearParameters.From(catalog);
        var failures = new List<string>();
        foreach (var rule in rules)
        {
            failures.AddRange(RuleContract.CheckDeclaration(rule, parameters).Select(message => $"{rule.Id}: {message}"));
        }

        foreach (var file in set.Cases)
        {
            foreach (var rule in rules)
            {
                var evaluation = rule.Evaluate(file.Profile, parameters);
                failures.AddRange(RuleContract.Check(rule, evaluation, file.Profile, parameters, catalog).Select(message => $"{file.Name}, {rule.Id}: {message}"));
                failures.AddRange(Compare(file, rule.Id, evaluation).Select(message => $"{file.Name}, {rule.Id}: {message}"));
            }
        }

        return failures;
    }

    private static IEnumerable<string> Compare(CaseFile file, string ruleId, RuleEvaluation evaluation)
    {
        if (!file.Expected.TryGetValue(ruleId, out var expected))
        {
            foreach (var line in evaluation.Lines.Where(line => LineText.Applies(line.Status)))
            {
                yield return $"{LineKey.Of(line)}: Das Fallbeispiel führt die Regel nicht auf, sie liefert aber {LineText.Describe(line)}; erwartet not_applicable oder not_offered.";
            }

            yield break;
        }

        var actual = evaluation.Lines.DistinctBy(LineKey.Of).ToDictionary(LineKey.Of);
        foreach (var line in expected.Lines)
        {
            if (!actual.TryGetValue(line.Key, out var result))
            {
                if (LineText.Applies(line.Status) || line.Limit is not null || line.Deductible is not null)
                {
                    yield return $"{line.Key}: erwartet {line}, die Regel liefert keine Zeile.";
                }
            }
            else if (result.Status != line.Status || result.Limit != line.Limit || result.Deductible != line.Deductible)
            {
                yield return $"{line.Key}: erwartet {line}, die Regel liefert {LineText.Describe(result)}.";
            }
        }

        var listed = expected.Lines.Select(line => line.Key).ToHashSet();
        foreach (var line in evaluation.Lines.Where(line => !listed.Contains(LineKey.Of(line)) && LineText.Applies(line.Status)))
        {
            yield return $"{LineKey.Of(line)}: Das Fallbeispiel nennt diese Zeile nicht, die Regel liefert aber {LineText.Describe(line)}; erwartet not_applicable oder not_offered.";
        }
    }
}
