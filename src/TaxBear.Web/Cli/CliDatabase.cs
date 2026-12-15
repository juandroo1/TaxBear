using Npgsql;

using TaxBear.Data;
using TaxBear.Web.Database;

namespace TaxBear.Web.Cli;

/// <summary>Die Datenbank für die CLI-Befehle <c>feedback</c> und <c>stats</c> (Tasks 5.2 und 5.3).</summary>
internal static class CliDatabase
{
    /// <summary>
    /// Öffnet die Datenbank mit der Verbindung wie bei <c>web</c> aus Umgebung, appsettings und in Development den User
    /// Secrets und führt den Befehl aus. Fehlt die Verbindung, schreibt es das und gibt 1 zurück.
    /// </summary>
    public static async Task<int> RunAsync(TextWriter output, Func<TaxBearDbContext, Task<int>> execute)
    {
        // Ohne die Argumente: Der Konfiguration sagen die Argumente der Befehle nichts.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [] });
        builder.Logging.ClearProviders();
        builder.Services.AddTaxBearDatabase();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        TaxBearDbContext db;
        try
        {
            db = scope.ServiceProvider.GetRequiredService<TaxBearDbContext>();
        }
        catch (InvalidOperationException exception) when (exception.Message == DatabaseSetup.MissingConnectionStringMessage)
        {
            output.WriteLine(exception.Message);
            return 1;
        }

        return await execute(db);
    }

    /// <summary>Ein Fehler der Datenbank als Satz für die Konsole; eine fehlende Tabelle mit dem Hinweis des Befehls.</summary>
    public static string Describe(NpgsqlException exception, string missingTableMessage) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.UndefinedTable } => missingTableMessage,
        PostgresException postgres => $"Fehler der Datenbank: {postgres.Message}",
        _ => $"Keine Verbindung zur Datenbank: {exception.Message}",
    };
}
