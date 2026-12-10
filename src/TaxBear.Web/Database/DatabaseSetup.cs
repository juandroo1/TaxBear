using System.Data.Common;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

using Npgsql;

using TaxBear.Data;

namespace TaxBear.Web.Database;

/// <summary>Verbindung zu Postgres, Migration beim Start und Schlüssel von Data Protection in der DB.</summary>
internal static class DatabaseSetup
{
    public const string ConnectionStringName = "Default";

    public const string MissingConnectionStringMessage =
        "Connection string 'Default' is missing. Docker: set ConnectionStrings__Default in .env. " +
        "dotnet run: set it with dotnet user-secrets, see README.";

    public static IServiceCollection AddTaxBearDatabase(this IServiceCollection services)
    {
        // Die Verbindung wird erst beim ersten Gebrauch gelesen, damit Tests sie über die Konfiguration ersetzen können.
        // Sensitive Data Logging bleibt aus: Parameterwerte (z. B. Feedback-Texte) kommen nie ins Log.
        services.AddDbContext<TaxBearDbContext>((provider, options) =>
            options.UseNpgsql(PrepareConnectionString(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName))));

        services.AddDataProtection()
            .SetApplicationName("TaxBear")
            .PersistKeysToDbContext<TaxBearDbContext>();

        return services;
    }

    /// <summary>Bringt die DB auf den Stand der Migrationen, bevor der Server Anfragen annimmt.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<TaxBearDbContext>().Database;

        await database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Prüft die Verbindung und schaltet GSS-Verschlüsselung (Kerberos) aus, wenn sie nicht ausdrücklich angegeben ist.
    /// Npgsql 10 versucht sie sonst bei jeder Verbindung und meldet im Image ohne Kerberos-Bibliothek einen Fehler;
    /// TaxBear nutzt kein Kerberos (npgsql.org/doc/security.html).
    /// </summary>
    internal static string PrepareConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(MissingConnectionStringMessage);
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!SpecifiesGssEncryption(connectionString))
        {
            builder.GssEncryptionMode = GssEncryptionMode.Disable;
        }

        return builder.ConnectionString;
    }

    // NpgsqlConnectionStringBuilder kennt alle Schlüssel mit Standardwert; nur der rohe Text zeigt, was angegeben ist.
    private static bool SpecifiesGssEncryption(string connectionString) =>
        new DbConnectionStringBuilder { ConnectionString = connectionString }.Keys
            .Cast<string>()
            .Any(key => key.Replace(" ", string.Empty, StringComparison.Ordinal).Equals("GssEncryptionMode", StringComparison.OrdinalIgnoreCase));
}
