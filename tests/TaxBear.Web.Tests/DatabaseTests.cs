using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Npgsql;

using TaxBear.Data;
using TaxBear.Web.Database;

namespace TaxBear.Web.Tests;

/// <summary>Migration beim Start von <c>web</c> (Task 0.3) gegen PostgreSQL im Test-Container.</summary>
public sealed class DatabaseStartupTests(PostgresServer postgres)
{
    [Fact]
    public async Task Start_applies_all_migrations_to_a_new_database()
    {
        await using var factory = new ProductionAppFactory(postgres);

        factory.Start();

        await using var db = factory.CreateDbContext();
        var cancellationToken = TestContext.Current.CancellationToken;
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync(cancellationToken));
        Assert.Contains(db.Database.GetMigrations(), migration => migration.EndsWith("_InitialCreate", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Second_start_keeps_schema_and_data()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databaseName = postgres.NewDatabase();
        var day = new DateOnly(2027, 2, 1);
        string[] appliedAfterFirstStart;

        await using (var first = new TaxBearAppFactory(postgres, Environments.Production, databaseName))
        {
            first.Start();
            await using var db = first.CreateDbContext();
            db.DailyStats.Add(new DailyStat { Day = day, Year = 2026, Started = 3, Completed = 1 });
            await db.SaveChangesAsync(cancellationToken);
            appliedAfterFirstStart = [.. await db.Database.GetAppliedMigrationsAsync(cancellationToken)];
        }

        await using (var second = new TaxBearAppFactory(postgres, Environments.Production, databaseName))
        {
            second.Start();
            await using var db = second.CreateDbContext();
            Assert.Equal(appliedAfterFirstStart, await db.Database.GetAppliedMigrationsAsync(cancellationToken));
            var stat = await db.DailyStats.SingleAsync(cancellationToken);
            Assert.Equal((day, 2026, 3, 1), (stat.Day, stat.Year, stat.Started, stat.Completed));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Start_without_connection_string_fails_with_a_clear_message(string connectionString)
    {
        await using var factory = new ProductionAppFactory(postgres) { ConnectionString = connectionString };

        var exception = Assert.Throws<InvalidOperationException>(factory.Start);

        Assert.Equal(DatabaseSetup.MissingConnectionStringMessage, exception.Message);
    }

    [Fact]
    public async Task Development_uses_the_configured_connection_and_not_the_user_secrets()
    {
        await using var factory = new DevelopmentAppFactory(postgres);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaxBearDbContext>();

        Assert.Equal(factory.DatabaseName, new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString()).Database);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Sensitive_data_logging_is_off(string environment)
    {
        await using var factory = new TaxBearAppFactory(postgres, environment);

        using var scope = factory.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<TaxBearDbContext>>();

        Assert.False(options.FindExtension<CoreOptionsExtension>()?.IsSensitiveDataLoggingEnabled ?? false);
    }

    [Fact]
    public async Task Data_protection_keys_are_stored_in_the_database_and_survive_a_new_container()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databaseName = postgres.NewDatabase();
        string protectedText;

        await using (var first = new TaxBearAppFactory(postgres, Environments.Production, databaseName))
        {
            protectedText = Protector(first).Protect("TaxBear");
            await using var db = first.CreateDbContext();
            Assert.NotEmpty(await db.DataProtectionKeys.ToListAsync(cancellationToken));
        }

        await using var second = new TaxBearAppFactory(postgres, Environments.Production, databaseName);

        Assert.Equal("TaxBear", Protector(second).Unprotect(protectedText));
    }

    private static IDataProtector Protector(TaxBearAppFactory factory) =>
        factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("TaxBear.Web.Tests");
}

/// <summary>Das Modell und die Migrationen passen zusammen; dafür braucht es keine Datenbank.</summary>
public sealed class DatabaseModelTests
{
    [Fact]
    public void Model_has_no_changes_missing_in_a_migration()
    {
        using var db = new TaxBearDbContext(new DbContextOptionsBuilder<TaxBearDbContext>().UseNpgsql("Host=unused").Options);

        Assert.False(db.Database.HasPendingModelChanges(), "Modell geändert ohne Migration: dotnet ef migrations add <Name> --project src/TaxBear.Data");
    }
}

/// <summary>Aufbereitung der Verbindung aus der Konfiguration, ohne Datenbank.</summary>
public sealed class ConnectionStringTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_connection_string_fails_with_a_clear_message(string? connectionString)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => DatabaseSetup.PrepareConnectionString(connectionString));

        Assert.Equal(DatabaseSetup.MissingConnectionStringMessage, exception.Message);
    }

    [Fact]
    public void Gss_encryption_is_disabled_unless_configured()
    {
        var prepared = new NpgsqlConnectionStringBuilder(DatabaseSetup.PrepareConnectionString("Host=db;Database=taxbear;Username=taxbear"));

        Assert.Equal(GssEncryptionMode.Disable, prepared.GssEncryptionMode);
        Assert.Equal(("db", "taxbear", "taxbear"), (prepared.Host, prepared.Database, prepared.Username));
    }

    [Fact]
    public void Configured_gss_encryption_is_kept()
    {
        var prepared = new NpgsqlConnectionStringBuilder(DatabaseSetup.PrepareConnectionString("Host=db;GSS Encryption Mode=Require"));

        Assert.Equal(GssEncryptionMode.Require, prepared.GssEncryptionMode);
    }
}
