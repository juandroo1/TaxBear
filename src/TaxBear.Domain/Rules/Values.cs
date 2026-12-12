using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules;

/// <summary>Kurzformen für die Werte eines Berechnungswegs (<see cref="Calculation"/>).</summary>
internal static class Values
{
    public static CalculationValue Chf(string name, decimal value) => new(name, value, Unit.Chf);

    public static CalculationValue Of(string name, decimal value, Unit unit) => new(name, value, unit);

    /// <summary>Eine reine Zahl ohne Einheit, z. B. eine Distanz, die der Text in km nennt.</summary>
    public static CalculationValue Number(string name, decimal value) => new(name, value, null);

    /// <summary>Der Berechnungsweg, wenn alle Werte bestimmt sind, sonst <c>null</c>.</summary>
    public static Calculation? Calculation(string textKey, params CalculationValue?[] values) =>
        values.All(value => value is not null) ? new Calculation(textKey, [.. values.OfType<CalculationValue>()]) : null;

    public static CalculationValue? Chf(string name, decimal? value) => value is { } amount ? Chf(name, amount) : null;

    public static CalculationValue? Of(string name, decimal? value, Unit unit) => value is { } number ? Of(name, number, unit) : null;
}
