using Microsoft.EntityFrameworkCore;

using TaxBear.Data;
using TaxBear.Web.Cli;

namespace TaxBear.Web.Tests;

/// <summary>
/// CLI <c>stats list</c> (Task 5.3, AK-8.3; Entscheidungsprotokoll vom 2026-12-15), je Test mit einer eigenen Datenbank im
/// Test-Container. Die Uhr steht auf 23:30 UTC: In der Schweiz ist dann schon der nächste Tag.
/// </summary>
public sealed class StatsCommandTests(PostgresServer postgres)
{
    /// <summary>2027-01-20 23:30 UTC ist in der Schweiz der 21. Januar; die letzten 30 Tage beginnen am 23. Dezember.</summary>
    private static readonly SettableTimeProvider Clock = new(new DateTimeOffset(2027, 1, 20, 23, 30, 0, TimeSpan.Zero));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_shows_the_last_30_days_in_switzerland_oldest_first_with_a_total()
    {
        await using var db = await DatabaseAsync();
        await AddSamplesAsync(db);

        var (code, output) = await RunAsync(db, "list");

        Assert.Equal(0, code);
        Assert.Equal(
            """
            Nutzungszahlen der letzten 30 Tage (Schweizer Zeit)

            Tag         gestartet  abgeschlossen
            2026-12-23          3              2
            2027-01-20         12              9
            2027-01-21          1              0
            Total              16             11

            """,
            output);
    }

    [Fact]
    public async Task List_all_shows_every_day()
    {
        await using var db = await DatabaseAsync();
        await AddSamplesAsync(db);

        var (code, output) = await RunAsync(db, "list", "--all");

        Assert.Equal(0, code);
        Assert.Equal(
            """
            Nutzungszahlen aller Tage (Schweizer Zeit)

            Tag         gestartet  abgeschlossen
            2026-12-22          5              4
            2026-12-23          3              2
            2027-01-20         12              9
            2027-01-21          1              0
            Total              21             15

            """,
            output);
    }

    /// <summary>Ohne Zahlen in den letzten 30 Tagen, auch wenn es ältere gibt; ohne Zahlen überhaupt.</summary>
    [Theory]
    [InlineData(true, new[] { "list" }, "Keine Nutzungszahlen in den letzten 30 Tagen.")]
    [InlineData(false, new[] { "list", "--all" }, "Keine Nutzungszahlen.")]
    public async Task List_says_when_there_are_no_numbers(bool olderDay, string[] args, string expected)
    {
        await using var db = await DatabaseAsync();
        if (olderDay)
        {
            db.DailyStats.Add(new DailyStat { Day = new DateOnly(2026, 12, 22), Started = 5, Completed = 4 });
            await db.SaveChangesAsync(Cancellation);
        }

        var (code, output) = await RunAsync(db, args);

        Assert.Equal(0, code);
        Assert.Equal(expected + "\n", output);
    }

    public static TheoryData<string[]> WrongCalls => new()
    {
        Array.Empty<string>(),
        new[] { "List" },
        new[] { "list", "--alle" },
        new[] { "list", "--all", "x" },
        new[] { "show" },
        new[] { "done", "0194b8c2-5a1e-7d3f-9c4b-2e8f6a1d3c5b" },
    };

    [Theory]
    [MemberData(nameof(WrongCalls))]
    public async Task Wrong_calls_show_the_usage(string[] args)
    {
        await using var db = Unused();

        var (code, output) = await RunAsync(db, args);

        Assert.Equal(2, code);
        Assert.StartsWith("Aufruf:\n  stats list [--all]\n", output, StringComparison.Ordinal);
    }

    /// <summary>Die CLI migriert nicht; fehlt die Tabelle, sagt sie, was zu tun ist.</summary>
    [Theory]
    [InlineData("list")]
    [InlineData("list", "--all")]
    public async Task Missing_table_gets_a_clear_message(params string[] args)
    {
        await using var db = await DatabaseAsync(migrate: false);

        var (code, output) = await RunAsync(db, args);

        Assert.Equal(1, code);
        Assert.Equal(StatsCommand.MissingTableMessage + "\n", output);
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync(Cancellation));
    }

    [Fact]
    public async Task Missing_database_gets_a_clear_message()
    {
        await using var db = Context("Host=127.0.0.1;Port=9;Database=taxbear;Username=taxbear;Password=x;Timeout=3");

        var (code, output) = await RunAsync(db, "list");

        Assert.Equal(1, code);
        Assert.StartsWith("Keine Verbindung zur Datenbank: ", output, StringComparison.Ordinal);
    }

    /// <summary>Für <c>Program</c>: Ein falscher Aufruf endet vor der Verbindung zur Datenbank.</summary>
    [Fact]
    public async Task Program_entry_shows_the_usage_without_a_database()
    {
        using var output = new StringWriter();

        var code = await StatsCommand.RunAsync(["delete"], output);

        Assert.Equal(2, code);
        Assert.StartsWith("Aufruf:", output.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Vier Tage in anderer Reihenfolge als ihrer zeitlichen: der 22. Dezember vor den letzten 30 Tagen, der 23. Dezember
    /// als ihr erster, der 20. Januar, der in UTC noch heute wäre, und der 21. Januar als heute in der Schweiz.
    /// </summary>
    private static async Task AddSamplesAsync(TaxBearDbContext db)
    {
        db.DailyStats.Add(new DailyStat { Day = new DateOnly(2027, 1, 20), Started = 12, Completed = 9 });
        db.DailyStats.Add(new DailyStat { Day = new DateOnly(2026, 12, 22), Started = 5, Completed = 4 });
        db.DailyStats.Add(new DailyStat { Day = new DateOnly(2027, 1, 21), Started = 1, Completed = 0 });
        db.DailyStats.Add(new DailyStat { Day = new DateOnly(2026, 12, 23), Started = 3, Completed = 2 });
        await db.SaveChangesAsync(Cancellation);
        db.ChangeTracker.Clear();
    }

    private static async Task<(int Code, string Output)> RunAsync(TaxBearDbContext db, params string[] args)
    {
        using var output = new StringWriter();
        var code = await StatsCommand.RunAsync(args, output, db, Clock, Cancellation);
        return (code, output.ToString().ReplaceLineEndings("\n"));
    }

    private static TaxBearDbContext Context(string connectionString) =>
        new(new DbContextOptionsBuilder<TaxBearDbContext>().UseNpgsql(connectionString).Options);

    /// <summary>Ein Kontext, der nie eine Verbindung öffnet: Falsche Aufrufe enden vorher.</summary>
    private static TaxBearDbContext Unused() => Context("Host=unbenutzt.invalid;Database=taxbear;Username=taxbear;Password=x");

    private async Task<TaxBearDbContext> DatabaseAsync(bool migrate = true)
    {
        var db = Context(postgres.ConnectionStringFor(postgres.NewDatabase()));
        if (migrate)
        {
            await db.Database.MigrateAsync(Cancellation);
        }

        return db;
    }
}
