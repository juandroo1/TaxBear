using System.Globalization;

namespace TaxBear.Domain.Answers;

/// <summary>
/// Grenzen einer Zahl im Antwortmodell: Minimum, Maximum und ob nur ganze Zahlen erlaubt sind (Entscheidungsprotokoll vom
/// 2026-12-12). Es sind keine Werte aus dem Steuerrecht, nur Bereiche wie Monate, Prozent oder nicht negative Beträge.
/// Ganze Zahlen liegen immer im Bereich von <see cref="int"/>.
/// </summary>
public readonly record struct NumberLimits(decimal? Minimum = null, decimal? Maximum = null, bool Integer = false)
{
    /// <summary>Beträge und Grössen, die nicht negativ sein können.</summary>
    public static NumberLimits NonNegative => new(Minimum: 0);

    /// <summary>Ganze Zahl ab 0, z. B. Tage oder Minuten, mit Maximum, falls es eines gibt.</summary>
    public static NumberLimits NonNegativeInteger(decimal? maximum = null) => new(0, maximum, Integer: true);

    /// <summary>Liegt der Wert in den Grenzen?</summary>
    public bool Contains(decimal value) =>
        (Minimum is not { } minimum || value >= minimum)
        && (Maximum is not { } maximum || value <= maximum)
        && (!Integer || (decimal.IsInteger(value) && value >= int.MinValue && value <= int.MaxValue));

    /// <summary>Die Grenzen in Worten, z. B. «von 1 bis 12» oder «ab 0»; leer ohne Minimum und Maximum.</summary>
    public string Range => (Minimum, Maximum) switch
    {
        ({ } minimum, { } maximum) => $"von {Format(minimum)} bis {Format(maximum)}",
        ({ } minimum, null) => $"ab {Format(minimum)}",
        (null, { } maximum) => $"bis {Format(maximum)}",
        _ => string.Empty,
    };

    /// <summary>
    /// Was ein Feld dieser Art mit diesen Grenzen erwartet, z. B. «ein Jahr als ganze Zahl ab 1900», «eine ganze Zahl von 1
    /// bis 12» oder «einen Betrag ab 0».
    /// </summary>
    public string Describe(FieldKind kind)
    {
        var noun = kind switch
        {
            FieldKind.Year => "ein Jahr als ganze Zahl",
            FieldKind.Amount => "einen Betrag",
            _ when Integer => "eine ganze Zahl",
            _ => "eine Zahl",
        };

        return Range.Length == 0 ? noun : $"{noun} {Range}";
    }

    /// <summary>Zahl in fester Schreibweise mit Punkt, unabhängig von der Kultur.</summary>
    public static string Format(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
