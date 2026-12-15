using System.Globalization;

using Microsoft.EntityFrameworkCore;

using TaxBear.Data;
using TaxBear.Web.Database;
using TaxBear.Web.Statistics;

namespace TaxBear.Web.Cli;

/// <summary>
/// CLI-Befehl <c>stats list</c> (Task 5.3, AK-8.3; Entscheidungsprotokoll vom 2026-12-15): Der Betreiber liest die anonymen
/// Nutzungszahlen im Container aus; einen Admin-Bereich gibt es nicht. Exitcodes wie bei <c>feedback</c>: 0 in Ordnung,
/// 1 Fehler mit der Datenbank, 2 falscher Aufruf. Die CLI migriert nicht; das macht <c>web</c> beim Start.
/// </summary>
internal static class StatsCommand
{
    public const string Name = "stats";

    /// <summary>So viele Tage zeigt <c>stats list</c> ohne <c>--all</c>, heute eingeschlossen.</summary>
    public const int RecentDays = 30;

    public const string MissingTableMessage =
        "Die Tabelle daily_stats fehlt: Die Datenbank ist noch nicht eingerichtet. Starte zuerst web (docker compose up -d).";

    private const string Usage =
        """
        Aufruf:
          stats list [--all]

        list  zeigt die Nutzungszahlen der letzten 30 Tage in Schweizer Zeit, den ältesten Tag zuerst; mit --all alle Tage
        """;

    /// <summary>Für <c>Program</c>: die Verbindung wie bei <c>web</c>, die Uhr des Systems.</summary>
    public static async Task<int> RunAsync(string[] args, TextWriter output) =>
        Parse(args, output) is { } all
            ? await CliDatabase.RunAsync(output, db => ExecuteAsync(all, output, db, TimeProvider.System, CancellationToken.None))
            : 2;

    /// <summary>Führt den Befehl mit der angegebenen Datenbank und Uhr aus; für Tests.</summary>
    public static async Task<int> RunAsync(string[] args, TextWriter output, TaxBearDbContext db, TimeProvider clock, CancellationToken cancellationToken) =>
        Parse(args, output) is { } all ? await ExecuteAsync(all, output, db, clock, cancellationToken) : 2;

    /// <summary>Mit <c>--all</c> <c>true</c>, ohne <c>false</c>; bei einem falschen Aufruf die Hilfe und <c>null</c>.</summary>
    private static bool? Parse(string[] args, TextWriter output)
    {
        switch (args)
        {
            case ["list"]:
                return false;
            case ["list", "--all"]:
                return true;
            default:
                output.WriteLine(Usage);
                return null;
        }
    }

    private static async Task<int> ExecuteAsync(bool all, TextWriter output, TaxBearDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var from = SwissTime.Today(clock).AddDays(1 - RecentDays);
        List<DailyStat> days;
        try
        {
            days = await db.DailyStats
                .AsNoTracking()
                .Where(stat => all || stat.Day >= from)
                .OrderBy(stat => stat.Day)
                .ToListAsync(cancellationToken);
        }
        catch (Exception exception) when (DatabaseErrors.Find(exception) is { } database)
        {
            output.WriteLine(CliDatabase.Describe(database, MissingTableMessage));
            return 1;
        }

        if (days.Count == 0)
        {
            output.WriteLine(all ? "Keine Nutzungszahlen." : $"Keine Nutzungszahlen in den letzten {RecentDays} Tagen.");
            return 0;
        }

        output.WriteLine(all ? "Nutzungszahlen aller Tage (Schweizer Zeit)" : $"Nutzungszahlen der letzten {RecentDays} Tage (Schweizer Zeit)");
        output.WriteLine();
        output.WriteLine(Row("Tag", "gestartet", "abgeschlossen"));
        foreach (var day in days)
        {
            output.WriteLine(Row(day.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Number(day.Started), Number(day.Completed)));
        }

        output.WriteLine(Row("Total", Number(days.Sum(day => (long)day.Started)), Number(days.Sum(day => (long)day.Completed))));
        return 0;
    }

    /// <summary>Eine Zeile der Tabelle: der Tag links, die Zahlen rechtsbündig unter ihren Titeln.</summary>
    private static string Row(string label, string started, string completed) => $"{label,-10}  {started,9}  {completed,13}";

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
}
