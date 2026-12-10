namespace TaxBear.Data;

/// <summary>Anonyme Tageszähler pro Steuerjahr (AK-8.3), ohne Bezug zu Personen oder Antworten.</summary>
public sealed class DailyStat
{
    public DateOnly Day { get; set; }

    public int Year { get; set; }

    public int Started { get; set; }

    public int Completed { get; set; }
}
