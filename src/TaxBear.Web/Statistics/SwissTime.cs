namespace TaxBear.Web.Statistics;

/// <summary>
/// Kalendertag in Schweizer Zeit für die Nutzungszahlen (Entscheidungsprotokoll vom 2026-12-15, Task 5.3). Die Regeln der
/// Zeitzone kommen aus den Zeitzonen-Daten des Systems; im Image liefert sie das Paket tzdata des Basis-Images, und der
/// CI-Schritt «Statistik per CLI» zeigt, ob sie da sind.
/// </summary>
internal static class SwissTime
{
    public const string ZoneId = "Europe/Zurich";

    private static readonly Lazy<TimeZoneInfo> Zone = new(() => TimeZoneInfo.FindSystemTimeZoneById(ZoneId));

    /// <summary>Der Kalendertag in der Schweiz zum Zeitpunkt der Uhr.</summary>
    public static DateOnly Today(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone.Value).DateTime);
    }
}
