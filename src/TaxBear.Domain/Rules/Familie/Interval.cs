namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Ein Betrag, den TaxBear nur eingrenzen kann, z. B. weil ein abziehbarer Betrag fehlt und nur sein Höchstbetrag bekannt
/// ist (Entscheidungsprotokoll vom 2026-12-12, Task 2.5): von <see cref="Low"/> bis <see cref="High"/>; <c>null</c> heisst
/// nach unten bzw. nach oben unbegrenzt.
/// </summary>
internal readonly record struct Interval(decimal? Low, decimal? High)
{
    public static Interval Zero { get; } = Exactly(0);

    /// <summary>Von 0 bis unbegrenzt, z. B. ein Lohn ohne Angabe.</summary>
    public static Interval NonNegative { get; } = new(0, null);

    /// <summary>Ganz offen, z. B. ein Einkommen aus selbständiger Erwerbstätigkeit ohne Angabe, das auch ein Verlust sein kann.</summary>
    public static Interval Unbounded { get; } = new(null, null);

    /// <summary>Der Betrag, wenn er bestimmt ist, sonst <c>null</c>.</summary>
    public decimal? Value => Low is { } low && High is { } high && low == high ? low : null;

    public static Interval Exactly(decimal value) => new(value, value);

    /// <summary>Von 0 bis <paramref name="high"/>; ohne Wert nach oben offen.</summary>
    public static Interval UpTo(decimal? high) => new(0, high);

    public Interval Plus(Interval other) => new(Low + other.Low, High + other.High);

    public Interval Minus(Interval other) => new(Low - other.High, High - other.Low);

    /// <summary>Mit einem Faktor von 0 oder mehr multipliziert.</summary>
    public Interval Times(decimal factor) => new(Low * factor, High * factor);

    /// <summary>Das Kleinere zweier eingegrenzter Beträge.</summary>
    public static Interval Min(Interval left, Interval right) => new(
        left.Low is { } a && right.Low is { } b ? Math.Min(a, b) : null,
        left.High is { } c ? (right.High is { } d ? Math.Min(c, d) : c) : right.High);

    /// <summary>
    /// Wendet eine monoton steigende Funktion an. <paramref name="atHighEnd"/> ist ihr Wert für unbegrenzt grosse Beträge,
    /// z. B. ein Höchstbetrag; für unbegrenzt kleine bleibt die Grenze offen.
    /// </summary>
    public Interval Map(Func<decimal, decimal> monotone, decimal? atHighEnd) => new(
        Low is { } low ? monotone(low) : null,
        High is { } high ? monotone(high) : atHighEnd);
}
