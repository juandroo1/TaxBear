using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Abdeckung (Entscheidungsprotokoll vom 2026-12-11): Jede Regel braucht je Steuerhoheit, bei der es ihren Abzug gibt,
/// ein Fallbeispiel, in dem er dort erfüllt ist (likely oder automatic), und eines, in dem er dort nicht erfüllt ist
/// (keine Zeile likely, automatic oder needs_check). Gezählt werden nur Fälle, die die Regel aufführen. Regeln, deren
/// Fälle noch fehlen, stehen in <see cref="CaseLoader.PendingFile"/>.
/// </summary>
internal static class Coverage
{
    public static IReadOnlyList<string> Check(CaseSet set, IReadOnlyList<IDeductionRule> rules, TaxYearParameters parameters)
    {
        var failures = new List<string>();
        var registered = rules.Select(rule => rule.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in set.Pending.Where(id => !registered.Contains(id)))
        {
            failures.Add($"{CaseLoader.PendingFile}: «{id}» ist keine registrierte Regel (RuleRegistry).");
        }

        foreach (var rule in rules)
        {
            var missing = Missing(rule.Id, set, parameters).ToList();
            var pending = set.Pending.Contains(rule.Id, StringComparer.Ordinal);
            if (missing.Count > 0 && !pending)
            {
                failures.Add($"{rule.Id}: Es fehlen Fallbeispiele {set.TaxYear}: {string.Join(", ", missing)}. Ergänze sie oder setze die Regel auf {CaseLoader.PendingFile}.");
            }
            else if (missing.Count == 0 && pending)
            {
                failures.Add($"{rule.Id}: Die Regel ist {set.TaxYear} abgedeckt; streiche sie in {CaseLoader.PendingFile}.");
            }
        }

        return failures;
    }

    private static IEnumerable<string> Missing(string ruleId, CaseSet set, TaxYearParameters parameters)
    {
        if (parameters.Offer(ruleId) is not { } offer)
        {
            yield break;
        }

        var listing = set.Cases.Where(file => file.Expected.ContainsKey(ruleId)).Select(file => file.Expected[ruleId].Lines).ToList();
        foreach (var jurisdiction in parameters.Jurisdictions.Where(offer.IsOffered))
        {
            if (!listing.Any(lines => lines.Any(line => line.Jurisdiction == jurisdiction && line.Status is Applicability.Likely or Applicability.Automatic)))
            {
                yield return $"{jurisdiction} erfüllt";
            }

            if (!listing.Any(lines => !lines.Any(line => line.Jurisdiction == jurisdiction && line.Status is Applicability.Likely or Applicability.Automatic or Applicability.NeedsCheck)))
            {
                yield return $"{jurisdiction} nicht erfüllt";
            }
        }
    }
}
