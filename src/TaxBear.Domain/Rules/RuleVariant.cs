using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Teil einer Regel, den es nur in Steuerjahren gibt, in denen der Abzug im Katalog den Parameter <paramref name="Marker"/>
/// nennt, z. B. die Pauschale eines neuen Kreisschreibens (Entscheidungsprotokoll vom 2026-12-23, Task 2.12). Die Regel
/// richtet sich so nach dem Katalog und nie nach einer Jahreszahl.
/// </summary>
/// <param name="Marker">Parameter, an dem die Regel den Teil erkennt.</param>
/// <param name="InputFields">Eingabefelder, die nur dieser Teil liest; sie stehen auch in <see cref="IDeductionRule.InputFields"/>.</param>
/// <param name="Parameters">Parameter, die nur dieser Teil nutzt; sie stehen auch in <see cref="IDeductionRule.Parameters"/>.</param>
public sealed record RuleVariant(ParameterRef Marker, IReadOnlyCollection<string> InputFields, IReadOnlyCollection<ParameterRef> Parameters);

/// <summary>Eingabefelder und Parameter einer Regel in einem Steuerjahr, nach den Parametern des Abzugs im Katalog.</summary>
public static class RuleVariants
{
    /// <summary>Die Eingabefelder ohne jene, die nur Teile lesen, die es im Steuerjahr nicht gibt.</summary>
    public static IReadOnlyCollection<string> InputFieldsIn(this IDeductionRule rule, IReadOnlyCollection<ParameterRef> offered)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return Select(rule, rule.InputFields, variant => variant.InputFields, offered);
    }

    /// <summary>Die Parameter ohne jene, die nur Teile nutzen, die es im Steuerjahr nicht gibt.</summary>
    public static IReadOnlyCollection<ParameterRef> ParametersIn(this IDeductionRule rule, IReadOnlyCollection<ParameterRef> offered)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return Select(rule, rule.Parameters, variant => variant.Parameters, offered);
    }

    private static IReadOnlyCollection<T> Select<T>(IDeductionRule rule, IReadOnlyCollection<T> all, Func<RuleVariant, IReadOnlyCollection<T>> part, IReadOnlyCollection<ParameterRef> offered)
    {
        var active = rule.Variants.Where(variant => offered.Contains(variant.Marker)).SelectMany(part).ToHashSet();
        var inactive = rule.Variants.SelectMany(part).Where(item => !active.Contains(item)).ToHashSet();
        return inactive.Count == 0 ? all : [.. all.Where(item => !inactive.Contains(item))];
    }
}
