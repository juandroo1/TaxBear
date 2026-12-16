using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Abdeckung (Entscheidungsprotokoll vom 2026-12-11): Jede Regel braucht je Steuerhoheit, bei der es ihren Abzug gibt,
/// ein Fallbeispiel, in dem er dort erfüllt ist (likely oder automatic), und eines, in dem er dort nicht erfüllt ist
/// (keine Zeile likely, automatic oder needs_check). Gezählt werden nur Fälle, die die Regel aufführen. Regeln, deren
/// Fälle noch fehlen, stehen in <see cref="CaseLoader.PendingFile"/>. Seiten, die eine Regel nach den Quellen nie erreicht,
/// stehen in <see cref="CaseLoader.ExceptionsFile"/> (Entscheidungsprotokoll vom 2026-12-13, Task 2.7).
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

        foreach (var id in set.Exceptions.Select(exception => exception.Rule).Distinct(StringComparer.Ordinal).Where(id => !registered.Contains(id)))
        {
            failures.Add($"{CaseLoader.ExceptionsFile}: «{id}» ist keine registrierte Regel (RuleRegistry).");
        }

        foreach (var rule in rules)
        {
            var gaps = Missing(rule.Id, set, parameters).ToList();
            var exceptions = set.Exceptions.Where(exception => exception.Rule == rule.Id).ToList();
            foreach (var exception in exceptions.Where(exception => !gaps.Contains((exception.Jurisdiction, exception.Side))))
            {
                failures.Add($"{CaseLoader.ExceptionsFile}: Die Ausnahme «{exception.Key}» trifft {set.TaxYear} nicht zu: Ein Fall deckt die Seite ab, oder den Abzug gibt es dort nicht. Streiche sie.");
            }

            var missing = gaps
                .Where(gap => !exceptions.Any(exception => (exception.Jurisdiction, exception.Side) == gap))
                .Select(gap => $"{gap.Jurisdiction} {CoverageSides.Describe(gap.Side)}")
                .ToList();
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

    /// <summary>
    /// Jeder Tipp im Katalog des Steuerjahrs kommt in mindestens einem Fallbeispiel vor (Entscheidungsprotokoll vom
    /// 2026-12-14, Task 4.1b). Ausgenommen sind die Tipps einer Regel, die noch in <see cref="CaseLoader.PendingFile"/>
    /// steht (Entscheidungsprotokoll vom 2026-12-16, Task 7.3).
    /// </summary>
    public static IReadOnlyList<string> CheckTips(CaseSet set, TaxYearCatalog catalog) =>
    [
        .. catalog.Deductions
            .Where(deduction => !set.Pending.Contains(deduction.Id, StringComparer.Ordinal))
            .SelectMany(deduction => (deduction.Tips?.Keys ?? []).Select(key => (Deduction: deduction.Id, Key: key)))
            .Where(tip => !set.Cases.Any(file => file.Expected.TryGetValue(tip.Deduction, out var rule) && rule.Tips.Any(expected => expected.Key == tip.Key)))
            .Select(tip => $"{tip.Deduction}: Kein Fallbeispiel {set.TaxYear} erwartet den Tipp «{tip.Key}».")
    ];

    private static IEnumerable<(JurisdictionId Jurisdiction, CoverageSide Side)> Missing(string ruleId, CaseSet set, TaxYearParameters parameters)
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
                yield return (jurisdiction, CoverageSide.Fulfilled);
            }

            if (!listing.Any(lines => !lines.Any(line => line.Jurisdiction == jurisdiction && line.Status is Applicability.Likely or Applicability.Automatic or Applicability.NeedsCheck)))
            {
                yield return (jurisdiction, CoverageSide.NotFulfilled);
            }
        }
    }
}
