namespace TaxBear.Domain.Parameters;

/// <summary>
/// Einheit eines Parameters (<c>unit</c> in parameters.&lt;steuerhoheit&gt;.yaml) oder eines Feldes mit Zahlen im
/// Antwortmodell. Eine Bedingung vergleicht ein Feld nur mit einem Parameter derselben Einheit.
/// </summary>
public enum Unit
{
    Chf,
    ChfPerKm,
    ChfPerDay,
    ChfPerWeek,
    Percent,
    Years,
    Count,
    Hours,
    Days,
    MinutesPerDay,
    Decibel,

    /// <summary>Sehschärfe als Visus-Wert, z. B. 0.3 (KS 11a, Ziffer 4.1).</summary>
    Visus,

    /// <summary>Winkel in Grad, z. B. beim Gesichtsfeld (KS 11a, Ziffer 4.1).</summary>
    Degree,
    Level,
    CalendarYear,
    MonthDay,
}

/// <summary>Namen der Einheiten im Katalog.</summary>
public static class Units
{
    public static NameTable<Unit> Names { get; } = new(
        (Unit.Chf, "CHF"),
        (Unit.ChfPerKm, "CHF_per_km"),
        (Unit.ChfPerDay, "CHF_per_day"),
        (Unit.ChfPerWeek, "CHF_per_week"),
        (Unit.Percent, "percent"),
        (Unit.Years, "years"),
        (Unit.Count, "count"),
        (Unit.Hours, "hours"),
        (Unit.Days, "days"),
        (Unit.MinutesPerDay, "minutes_per_day"),
        (Unit.Decibel, "decibel"),
        (Unit.Visus, "visus"),
        (Unit.Degree, "degree"),
        (Unit.Level, "level"),
        (Unit.CalendarYear, "calendar_year"),
        (Unit.MonthDay, "month_day"));
}
