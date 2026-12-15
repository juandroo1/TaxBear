namespace TaxBear.Data;

/// <summary>
/// Anonyme Tageszähler (AK-8.3), ohne Bezug zu Personen oder Antworten und ohne Steuerjahr, damit keine Nachricht die
/// Wahl des Steuerjahrs verrät (Entscheidungsprotokoll vom 2026-12-15, Task 5.3).
/// </summary>
public sealed class DailyStat
{
    /// <summary>Kalendertag in Schweizer Zeit, an dem die Nachrichten eingingen.</summary>
    public DateOnly Day { get; set; }

    public int Started { get; set; }

    public int Completed { get; set; }
}
