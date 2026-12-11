using System.Text.Json;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog;

/// <summary>Gründe für den Vermerk «Kanton und Bund unterschiedlich» (AK-3.3).</summary>
[Flags]
public enum DifferenceReasons
{
    None = 0,

    /// <summary>Der Eintrag gilt nicht für alle Steuerhoheiten des Katalogs.</summary>
    Jurisdictions = 1,

    /// <summary>Die Steuerarten der Steuerhoheiten des Eintrags unterscheiden sich.</summary>
    TaxKinds = 2,

    /// <summary>Ein Parameter, den der Eintrag bei mehreren Steuerhoheiten nennt, hat dort verschiedene Werte.</summary>
    ParameterValues = 4,

    /// <summary>Eine Angabe ist als Unterschied gekennzeichnet (<see cref="StatementComparison.Difference"/>).</summary>
    Statements = 8,
}

/// <summary>
/// Vermerk «Kanton und Bund unterschiedlich» (AK-3.3). Er wird aus Steuerhoheiten, Steuerarten, Werten und Angaben
/// berechnet, nicht eingetragen; einseitige und gleichwertige Angaben lösen ihn nicht aus (Entscheidungsprotokoll vom
/// 2026-12-11, Task 1.8c).
/// </summary>
public static class DifferenceNote
{
    /// <summary>Zeigt die App beim Eintrag den Vermerk?</summary>
    public static bool Applies(CatalogYearResult year, DeductionEntry deduction) => Reasons(year, deduction) != DifferenceReasons.None;

    /// <summary>Alle Gründe für den Vermerk; <see cref="DifferenceReasons.None"/>, wenn die App ihn nicht zeigt.</summary>
    public static DifferenceReasons Reasons(CatalogYearResult year, DeductionEntry deduction)
    {
        ArgumentNullException.ThrowIfNull(year);
        ArgumentNullException.ThrowIfNull(deduction);

        var reasons = DifferenceReasons.None;
        if (year.Catalog is { } catalog && !catalog.Jurisdictions.Keys.All(deduction.Jurisdictions.ContainsKey))
        {
            reasons |= DifferenceReasons.Jurisdictions;
        }

        var taxKinds = deduction.Jurisdictions.Values.Select(part => part.TaxKinds.ToHashSet(StringComparer.Ordinal)).ToList();
        if (taxKinds.Exists(kinds => !kinds.SetEquals(taxKinds[0])))
        {
            reasons |= DifferenceReasons.TaxKinds;
        }

        if (HasDifferentParameterValues(year, deduction))
        {
            reasons |= DifferenceReasons.ParameterValues;
        }

        if (Comparisons(deduction).Contains(StatementComparison.Difference, StringComparer.Ordinal))
        {
            reasons |= DifferenceReasons.Statements;
        }

        return reasons;
    }

    /// <summary>
    /// Haben zwei Werte denselben Wert? <c>null</c>, wenn einer leer ist: Leere Werte zählen nicht. Zahlen vergleicht
    /// <see cref="JsonElement.DeepEquals"/> nach ihrem Wert, unabhängig von der Schreibweise, z. B. <c>0.70</c> und <c>0.7</c>.
    /// </summary>
    internal static bool? SameValue(JsonElement? left, JsonElement? right)
    {
        if (left is not { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } first
            || right is not { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } second)
        {
            return null;
        }

        return JsonElement.DeepEquals(first, second);
    }

    private static bool HasDifferentParameterValues(CatalogYearResult year, DeductionEntry deduction)
    {
        var values = new Dictionary<string, List<JsonElement?>>(StringComparer.Ordinal);
        foreach (var (jurisdiction, part) in deduction.Jurisdictions)
        {
            if (!year.Parameters.TryGetValue(jurisdiction, out var document))
            {
                continue;
            }

            foreach (var key in part.Parameters ?? [])
            {
                if (document.Parameters.FirstOrDefault(parameter => parameter.Key == key) is { } entry)
                {
                    if (!values.TryGetValue(key, out var list))
                    {
                        values[key] = list = [];
                    }

                    list.Add(entry.Value);
                }
            }
        }

        return values.Values.Any(list => list.Exists(left => list.Exists(right => SameValue(left, right) == false)));
    }

    /// <summary>Die Kennzeichnung aller Angaben des Eintrags: Bedingungen, Belege, Posten, Einzelangaben und Belege der Posten.</summary>
    private static IEnumerable<string> Comparisons(DeductionEntry deduction)
    {
        IEnumerable<string?> comparisons =
        [
            .. (deduction.Conditions ?? []).Select(statement => statement.Comparison),
            .. (deduction.Documents ?? []).Select(statement => statement.Comparison),
            .. (deduction.Items ?? []).SelectMany(item => (IEnumerable<string?>)
            [
                item.Comparison,
                .. (item.Details ?? []).Select(statement => statement.Comparison),
                .. (item.Documents ?? []).Select(statement => statement.Comparison),
            ]),
        ];

        return comparisons.OfType<string>();
    }
}
