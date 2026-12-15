using Microsoft.EntityFrameworkCore;

using TaxBear.Data;
using TaxBear.Web.Cli;

using FeedbackRow = TaxBear.Data.Feedback;

namespace TaxBear.Web.Tests;

/// <summary>
/// CLI <c>feedback list</c> und <c>feedback done</c> (Task 5.2, AK-5.2; Entscheidungsprotokoll vom 2026-12-15), je Test
/// mit einer eigenen Datenbank im Test-Container.
/// </summary>
public sealed class FeedbackCommandTests(PostgresServer postgres)
{
    private static readonly Guid First = Guid.Parse("0194b8c2-5a1e-7d3f-9c4b-2e8f6a1d3c5b");
    private static readonly Guid Second = Guid.Parse("0194b8c2-6b2f-7e40-8d5c-3f9a7b2e4d6c");
    private static readonly Guid Third = Guid.Parse("0194b8c2-7c30-7f51-ae6d-4a0b8c3f5e7d");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_shows_new_feedback_oldest_first_with_the_time_in_utc()
    {
        await using var db = await DatabaseAsync();
        await AddSamplesAsync(db);

        var (code, output) = await RunAsync(db, "list");

        Assert.Equal(0, code);
        Assert.Equal(
            """
            2 neue Meldungen.

            0194b8c2-5a1e-7d3f-9c4b-2e8f6a1d3c5b
              2026-12-15 09:42 UTC · Steuerjahr 2026 · Fehler · saeule-3a
              Der Höchstbetrag stimmt nicht.

            0194b8c2-6b2f-7e40-8d5c-3f9a7b2e4d6c
              2026-12-15 10:05 UTC · Steuerjahr 2027 · Abzug fehlt
              Es fehlt der Abzug für Velofahrten.
              Zweite Zeile.

            """,
            output);
    }

    [Fact]
    public async Task List_all_shows_done_feedback_too()
    {
        await using var db = await DatabaseAsync();
        await AddSamplesAsync(db);

        var (code, output) = await RunAsync(db, "list", "--all");

        Assert.Equal(0, code);
        Assert.Equal(
            """
            3 Meldungen, davon 2 neu.

            0194b8c2-7c30-7f51-ae6d-4a0b8c3f5e7d
              2026-12-14 23:59 UTC · Steuerjahr 2026 · Fehler · kinderabzug · erledigt
              Schon behoben.

            0194b8c2-5a1e-7d3f-9c4b-2e8f6a1d3c5b
              2026-12-15 09:42 UTC · Steuerjahr 2026 · Fehler · saeule-3a
              Der Höchstbetrag stimmt nicht.

            0194b8c2-6b2f-7e40-8d5c-3f9a7b2e4d6c
              2026-12-15 10:05 UTC · Steuerjahr 2027 · Abzug fehlt
              Es fehlt der Abzug für Velofahrten.
              Zweite Zeile.

            """,
            output);
    }

    [Theory]
    [InlineData(new[] { "list" }, "Keine neuen Meldungen.")]
    [InlineData(new[] { "list", "--all" }, "Keine Meldungen.")]
    public async Task List_says_when_there_is_nothing(string[] args, string expected)
    {
        await using var db = await DatabaseAsync();

        var (code, output) = await RunAsync(db, args);

        Assert.Equal(0, code);
        Assert.Equal(expected + "\n", output);
    }

    [Fact]
    public async Task List_counts_one_feedback_in_the_singular()
    {
        await using var db = await DatabaseAsync();
        db.Feedback.Add(Row(First, new DateTimeOffset(2026, 12, 15, 9, 42, 0, TimeSpan.Zero), FeedbackKind.Missing, null, "Eine."));
        await db.SaveChangesAsync(Cancellation);

        Assert.StartsWith("1 neue Meldung.\n", (await RunAsync(db, "list")).Output, StringComparison.Ordinal);
        Assert.StartsWith("1 Meldung, davon 1 neu.\n", (await RunAsync(db, "list", "--all")).Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Done_marks_feedback_so_list_no_longer_shows_it()
    {
        await using var db = await DatabaseAsync();
        await AddSamplesAsync(db);

        var (code, output) = await RunAsync(db, "done", First.ToString(), Third.ToString().ToUpperInvariant());

        Assert.Equal(0, code);
        Assert.Equal($"Erledigt: {First}\nSchon erledigt: {Third}\n", output);
        Assert.Equal(
            [(First, FeedbackStatus.Done), (Second, FeedbackStatus.New), (Third, FeedbackStatus.Done)],
            await StatusAsync(db));
        Assert.StartsWith($"1 neue Meldung.\n\n{Second}\n", (await RunAsync(db, "list")).Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Done_with_an_unknown_id_changes_nothing()
    {
        await using var db = await DatabaseAsync();
        await AddSamplesAsync(db);
        var unknown = Guid.Parse("0194b8c2-0000-7000-8000-000000000000");

        var (code, output) = await RunAsync(db, "done", First.ToString(), unknown.ToString());

        Assert.Equal(1, code);
        Assert.Equal($"Keine Meldung mit der ID {unknown}.\nNichts geändert.\n", output);
        Assert.Equal(
            [(First, FeedbackStatus.New), (Second, FeedbackStatus.New), (Third, FeedbackStatus.Done)],
            await StatusAsync(db));
    }

    /// <summary>Steuerzeichen und Zeichen, die die Schreibrichtung ändern, steuern das Terminal nicht, sondern stehen da.</summary>
    [Fact]
    public async Task List_escapes_control_and_direction_characters()
    {
        await using var db = await DatabaseAsync();
        db.Feedback.Add(Row(
            First,
            new DateTimeOffset(2026, 12, 15, 9, 42, 0, TimeSpan.Zero),
            FeedbackKind.Wrong,
            "regel\u0007",
            "Rot \u001b[31mText‮egnäl\nZeile\tmit Tab\r⁦x⁩‏\u0085"));
        await db.SaveChangesAsync(Cancellation);

        var (_, output) = await RunAsync(db, "list");

        Assert.Equal(
            "1 neue Meldung.\n\n" +
            $"{First}\n" +
            "  2026-12-15 09:42 UTC · Steuerjahr 2026 · Fehler · regel\\u0007\n" +
            "  Rot \\u001B[31mText\\u202Eegnäl\n" +
            "  Zeile\tmit Tab\\u000D\\u2066x\\u2069\\u200F\\u0085\n",
            output);
    }

    public static TheoryData<string[]> WrongCalls => new()
    {
        Array.Empty<string>(),
        new[] { "liste" },
        new[] { "list", "--alle" },
        new[] { "list", "--all", "--all" },
        new[] { "done" },
        new[] { "LIST" },
    };

    public static TheoryData<string[]> AnyCall => new()
    {
        new[] { "list" },
        new[] { "done", "0194b8c2-5a1e-7d3f-9c4b-2e8f6a1d3c5b" },
    };

    [Theory]
    [MemberData(nameof(WrongCalls))]
    public async Task Wrong_calls_show_the_usage(string[] args)
    {
        await using var db = Unused();

        var (code, output) = await RunAsync(db, args);

        Assert.Equal(2, code);
        Assert.StartsWith("Aufruf:\n  feedback list [--all]\n  feedback done <id> [<id> …]\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Done_without_a_valid_id_shows_the_usage()
    {
        await using var db = Unused();

        var (code, output) = await RunAsync(db, "done", First.ToString(), "nicht-\u001b-gültig");

        Assert.Equal(2, code);
        Assert.StartsWith("Keine gültige ID: nicht-\\u001B-gültig\n\nAufruf:", output, StringComparison.Ordinal);
    }

    /// <summary>Die CLI migriert nicht; fehlt die Tabelle, sagt sie, was zu tun ist.</summary>
    [Theory]
    [MemberData(nameof(AnyCall))]
    public async Task Missing_table_gets_a_clear_message(string[] args)
    {
        await using var db = await DatabaseAsync(migrate: false);

        var (code, output) = await RunAsync(db, args);

        Assert.Equal(1, code);
        Assert.Equal(FeedbackCommand.MissingTableMessage + "\n", output);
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

        var code = await FeedbackCommand.RunAsync(["delete"], output);

        Assert.Equal(2, code);
        Assert.StartsWith("Aufruf:", output.ToString(), StringComparison.Ordinal);
    }

    private static FeedbackRow Row(
        Guid id,
        DateTimeOffset createdAt,
        FeedbackKind kind,
        string? ruleId,
        string message,
        FeedbackStatus status = FeedbackStatus.New,
        int year = 2026) =>
        new() { Id = id, CreatedAt = createdAt, Year = year, Kind = kind, RuleId = ruleId, Message = message, Status = status };

    /// <summary>Drei Meldungen in anderer Reihenfolge als ihrer zeitlichen: zwei neue und eine erledigte.</summary>
    private static async Task AddSamplesAsync(TaxBearDbContext db)
    {
        db.Feedback.Add(Row(Second, new DateTimeOffset(2026, 12, 15, 10, 5, 59, TimeSpan.Zero), FeedbackKind.Missing, null, "Es fehlt der Abzug für Velofahrten.\nZweite Zeile.", year: 2027));
        db.Feedback.Add(Row(First, new DateTimeOffset(2026, 12, 15, 9, 42, 0, TimeSpan.Zero), FeedbackKind.Wrong, "saeule-3a", "Der Höchstbetrag stimmt nicht."));
        db.Feedback.Add(Row(Third, new DateTimeOffset(2026, 12, 14, 23, 59, 30, TimeSpan.Zero), FeedbackKind.Wrong, "kinderabzug", "Schon behoben.", FeedbackStatus.Done));
        await db.SaveChangesAsync(Cancellation);
        db.ChangeTracker.Clear();
    }

    private static async Task<(int Code, string Output)> RunAsync(TaxBearDbContext db, params string[] args)
    {
        using var output = new StringWriter();
        var code = await FeedbackCommand.RunAsync(args, output, db, Cancellation);
        return (code, output.ToString().ReplaceLineEndings("\n"));
    }

    private static async Task<List<(Guid, FeedbackStatus)>> StatusAsync(TaxBearDbContext db)
    {
        db.ChangeTracker.Clear();
        var rows = await db.Feedback.AsNoTracking().OrderBy(row => row.Id).Select(row => new { row.Id, row.Status }).ToListAsync(Cancellation);
        return [.. rows.Select(row => (row.Id, row.Status))];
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
