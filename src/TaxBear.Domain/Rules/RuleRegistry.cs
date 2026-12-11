namespace TaxBear.Domain.Rules;

/// <summary>Alle Regeln. Die ersten folgen mit Task 2.3; die Fallbeispiele prüfen jede Regel, die hier steht.</summary>
public static class RuleRegistry
{
    public static IReadOnlyList<IDeductionRule> All { get; } = [];
}
