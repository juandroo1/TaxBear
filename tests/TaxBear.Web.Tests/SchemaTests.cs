using Microsoft.EntityFrameworkCore;

using Npgsql;

using TaxBear.Data;

using FeedbackRow = TaxBear.Data.Feedback;

namespace TaxBear.Web.Tests;

/// <summary>Eine Datenbank, die die App beim Start migriert hat, geteilt von den Tests einer Klasse.</summary>
public sealed class MigratedDatabase : IAsyncLifetime
{
    private readonly ProductionAppFactory factory;

    public MigratedDatabase(PostgresServer postgres) => factory = new ProductionAppFactory(postgres);

    public TaxBearDbContext CreateDbContext() => factory.CreateDbContext();

    public async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    public ValueTask InitializeAsync()
    {
        factory.Start();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => factory.DisposeAsync();
}

/// <summary>Tabellen der ersten Migration gemäss plan.md, Abschnitt 5.</summary>
public sealed class SchemaTests(MigratedDatabase database) : IClassFixture<MigratedDatabase>
{
    [Fact]
    public async Task Columns_match_the_data_model()
    {
        string[] expected =
        [
            "daily_stats.day date not null",
            "daily_stats.year integer not null",
            "daily_stats.started integer not null default 0",
            "daily_stats.completed integer not null default 0",
            "data_protection_keys.id integer not null identity",
            "data_protection_keys.friendly_name text null",
            "data_protection_keys.xml text null",
            "feedback.id uuid not null",
            "feedback.created_at timestamp with time zone not null",
            "feedback.year integer not null",
            "feedback.rule_id character varying(100) null",
            "feedback.kind text not null",
            "feedback.message character varying(1000) not null",
            "feedback.status text not null default 'new'::text",
        ];

        var actual = await QueryAsync(
            """
            SELECT table_name || '.' || column_name || ' ' || data_type
                || coalesce('(' || character_maximum_length || ')', '')
                || CASE is_nullable WHEN 'YES' THEN ' null' ELSE ' not null' END
                || coalesce(' default ' || column_default, '')
                || CASE is_identity WHEN 'YES' THEN ' identity' ELSE '' END
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory'
            ORDER BY table_name, ordinal_position
            """);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task Keys_and_checks_have_the_expected_names()
    {
        string[] expected =
        [
            "daily_stats ck_daily_stats_completed CHECK ((completed >= 0))",
            "daily_stats ck_daily_stats_started CHECK ((started >= 0))",
            "daily_stats pk_daily_stats PRIMARY KEY (day, year)",
            "data_protection_keys pk_data_protection_keys PRIMARY KEY (id)",
            "feedback ck_feedback_kind CHECK ((kind = ANY (ARRAY['wrong'::text, 'missing'::text, 'other'::text])))",
            "feedback ck_feedback_status CHECK ((status = ANY (ARRAY['new'::text, 'done'::text])))",
            "feedback pk_feedback PRIMARY KEY (id)",
        ];

        var actual = await QueryAsync(
            """
            SELECT conrelid::regclass::text || ' ' || conname || ' ' || pg_get_constraintdef(oid)
            FROM pg_constraint
            WHERE connamespace = 'public'::regnamespace AND contype IN ('p', 'c', 'u', 'f')
                AND conrelid::regclass::text <> '"__EFMigrationsHistory"'
            ORDER BY 1
            """);

        Assert.Equal(expected, actual);
    }

    private async Task<string[]> QueryAsync(string sql)
    {
        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        var rows = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add(reader.GetString(0));
        }

        return [.. rows];
    }
}

/// <summary>Die Datenbank selbst lehnt ungültige Werte ab, unabhängig von der Prüfung in der API.</summary>
public sealed class ConstraintTests(MigratedDatabase database) : IClassFixture<MigratedDatabase>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Feedback_is_stored_with_lowercase_kind_default_status_and_a_version_7_id()
    {
        var feedback = NewFeedback(FeedbackKind.Missing, "Abzug für Velo fehlt");

        await using (var db = database.CreateDbContext())
        {
            db.Feedback.Add(feedback);
            await db.SaveChangesAsync(CancellationToken);
        }

        Assert.Equal(7, feedback.Id.Version);
        var stored = await ScalarAsync($"SELECT kind || ' ' || status FROM feedback WHERE id = '{feedback.Id}'");
        Assert.Equal("missing new", stored);
    }

    [Fact]
    public async Task Feedback_round_trips_all_fields()
    {
        var feedback = NewFeedback(FeedbackKind.Wrong, new string('ä', FeedbackRow.MessageMaxLength));
        feedback.RuleId = new string('r', FeedbackRow.RuleIdMaxLength);
        feedback.Status = FeedbackStatus.Done;

        await using (var db = database.CreateDbContext())
        {
            db.Feedback.Add(feedback);
            await db.SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.CreateDbContext();
        var stored = await reader.Feedback.SingleAsync(item => item.Id == feedback.Id, CancellationToken);
        Assert.Equal(
            (feedback.CreatedAt, feedback.Year, feedback.RuleId, feedback.Kind, feedback.Message, feedback.Status),
            (stored.CreatedAt, stored.Year, stored.RuleId, stored.Kind, stored.Message, stored.Status));
    }

    [Fact]
    public async Task Message_longer_than_the_limit_is_rejected()
    {
        await using var db = database.CreateDbContext();
        db.Feedback.Add(NewFeedback(FeedbackKind.Other, new string('x', FeedbackRow.MessageMaxLength + 1)));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(CancellationToken));

        Assert.Equal(PostgresErrorCodes.StringDataRightTruncation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [Theory]
    [InlineData("kind", "lob", "ck_feedback_kind")]
    [InlineData("kind", "Wrong", "ck_feedback_kind")]
    [InlineData("status", "open", "ck_feedback_status")]
    public async Task Unknown_kind_or_status_is_rejected(string column, string value, string constraint)
    {
        var values = new Dictionary<string, string> { ["kind"] = "other", ["status"] = "new", [column] = value };

        var exception = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(
            "INSERT INTO feedback (id, created_at, year, kind, message, status) " +
            $"VALUES ('{Guid.CreateVersion7()}', now(), 2026, '{values["kind"]}', 'Test', '{values["status"]}')"));

        Assert.Equal((PostgresErrorCodes.CheckViolation, constraint), (exception.SqlState, exception.ConstraintName));
    }

    [Theory]
    [InlineData("started", "ck_daily_stats_started")]
    [InlineData("completed", "ck_daily_stats_completed")]
    public async Task Negative_counter_is_rejected(string column, string constraint)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteAsync($"INSERT INTO daily_stats (day, year, {column}) VALUES ('2027-03-01', 2026, -1)"));

        Assert.Equal((PostgresErrorCodes.CheckViolation, constraint), (exception.SqlState, exception.ConstraintName));
    }

    [Fact]
    public async Task Same_day_and_year_exists_only_once_but_other_years_are_separate()
    {
        await ExecuteAsync("INSERT INTO daily_stats (day, year) VALUES ('2027-04-01', 2026), ('2027-04-01', 2027)");

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteAsync("INSERT INTO daily_stats (day, year) VALUES ('2027-04-01', 2026)"));

        Assert.Equal((PostgresErrorCodes.UniqueViolation, "pk_daily_stats"), (exception.SqlState, exception.ConstraintName));
        Assert.Equal("0 0", await ScalarAsync("SELECT started || ' ' || completed FROM daily_stats WHERE day = '2027-04-01' AND year = 2027"));
    }

    private static FeedbackRow NewFeedback(FeedbackKind kind, string message) => new()
    {
        CreatedAt = new DateTimeOffset(2027, 3, 15, 9, 30, 0, TimeSpan.Zero),
        Year = 2026,
        Kind = kind,
        Message = message,
    };

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(CancellationToken);
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (string?)await command.ExecuteScalarAsync(CancellationToken);
    }
}
