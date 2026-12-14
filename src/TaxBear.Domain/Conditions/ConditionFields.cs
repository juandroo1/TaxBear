using TaxBear.Domain.Catalog;

namespace TaxBear.Domain.Conditions;

/// <summary>Die Felder, die eine Bedingung aus dem Katalog liest.</summary>
public static class ConditionFields
{
    /// <summary>
    /// Alle Felder und Listen, die die Bedingung nennt, in der Reihenfolge ihres Vorkommens und ohne Wiederholung; berechnete
    /// Felder wie <c>child.age</c> stehen hier selbst, nicht die Felder, aus denen sie entstehen.
    /// </summary>
    public static IReadOnlyList<string> Of(CatalogCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var fields = new List<string>();
        Collect(condition, fields);
        return [.. fields.Distinct(StringComparer.Ordinal)];
    }

    private static void Collect(CatalogCondition condition, List<string> fields)
    {
        switch (condition)
        {
            case { EqualsTo: { } equals }:
                fields.Add(equals.Field);
                break;
            case { In: { } values }:
                fields.Add(values.Field);
                break;
            case { GreaterThan: { } comparison }:
                fields.Add(comparison.Field);
                break;
            case { LessThan: { } comparison }:
                fields.Add(comparison.Field);
                break;
            case { Exists: { } exists }:
                fields.Add(exists.Field);
                break;
            case { Any: { } any }:
                fields.Add(any.List);
                Collect(any.Where, fields);
                break;
            case { Count: { } count }:
                fields.Add(count.List);
                if (count.Where is { } where)
                {
                    Collect(where, fields);
                }

                break;
        }

        foreach (var inner in condition.And ?? condition.Or ?? (condition.Not is { } not ? [not] : []))
        {
            Collect(inner, fields);
        }
    }
}
