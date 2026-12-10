using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

using TaxBear.Data;
using TaxBear.Web.Database;

namespace TaxBear.Web.Tests;

/// <summary>
/// Startet die App mit einer eigenen, leeren Datenbank im Test-Container (oder der angegebenen). Beim Start migriert die App wie im Container.
/// Die Verbindung ersetzt auch die User Secrets, die in Development sonst geladen würden.
/// </summary>
public class TaxBearAppFactory : WebApplicationFactory<Program>
{
    private readonly string environment;

    public TaxBearAppFactory(PostgresServer postgres, string environment, string? databaseName = null)
    {
        this.environment = environment;
        DatabaseName = databaseName ?? postgres.NewDatabase();
        ConnectionString = postgres.ConnectionStringFor(DatabaseName);
    }

    public string DatabaseName { get; }

    /// <summary>Wert für <c>ConnectionStrings:Default</c>; standardmässig die eigene Datenbank im Test-Container.</summary>
    public string ConnectionString { get; init; }

    /// <summary>Startet die App, falls sie noch nicht läuft; dabei migriert sie die Datenbank.</summary>
    public void Start() => _ = Services;

    /// <summary>Ein eigener Kontext auf die Datenbank der App, für Prüfungen im Test.</summary>
    public TaxBearDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<TaxBearDbContext>().UseNpgsql(ConnectionString).Options);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionStringName}", ConnectionString);
    }
}

/// <summary>Die App wie im Container. Ohne Angabe startet WebApplicationFactory in Development.</summary>
public sealed class ProductionAppFactory(PostgresServer postgres) : TaxBearAppFactory(postgres, Environments.Production);

/// <summary>Die App wie bei <c>dotnet run</c> auf dem Entwicklungsrechner.</summary>
public sealed class DevelopmentAppFactory(PostgresServer postgres) : TaxBearAppFactory(postgres, Environments.Development);
