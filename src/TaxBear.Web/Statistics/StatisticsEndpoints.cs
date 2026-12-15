using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using TaxBear.Data;
using TaxBear.Domain.Statistics;
using TaxBear.Web.Database;
using TaxBear.Web.Security;

namespace TaxBear.Web.Statistics;

/// <summary>
/// <c>POST /api/stats/event</c> (Task 5.3, AK-8.3): zählt ein Ereignis zum Kalendertag in Schweizer Zeit. Die Nachricht
/// nennt nur das Ereignis; gespeichert werden nur die beiden Zähler des Tages, weder die Nachricht noch eine Adresse noch
/// ein Zeitpunkt. Nur JSON und ohne Antiforgery-Token, aus denselben Gründen wie beim Feedback.
/// </summary>
internal static partial class StatisticsEndpoints
{
    public const string Path = "/api/stats/event";

    /// <summary>Grösster Body: Eine Nachricht hat rund 20 Bytes; was über 1 KB geht, ist keine Nachricht von TaxBear.</summary>
    public const int MaxBodyBytes = 1024;

    public const string UnsupportedMediaTypeTitle = "Nachrichten für die Nutzungszahlen nimmt TaxBear nur als JSON an.";

    public const string TooLargeTitle = "Die Nachricht ist zu gross.";

    public const string InvalidTitle = "Die Nachricht ist ungültig.";

    public const string CountFailedTitle = "Der Zähler konnte nicht erhöht werden.";

    /// <summary>Kategorie der Nutzungszahlen im Log.</summary>
    public const string LogCategory = "TaxBear.Web.Statistics";

    public static IEndpointRouteBuilder MapStatisticsApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path, CountAsync).RequireRateLimiting(RateLimits.StatisticsPolicy);
        return endpoints;
    }

    private static async Task<IResult> CountAsync(HttpContext context, TaxBearDbContext db, TimeProvider clock, ILoggerFactory loggers)
    {
        var request = context.Request;
        if (!request.HasJsonContentType())
        {
            return Results.Problem(statusCode: StatusCodes.Status415UnsupportedMediaType, title: UnsupportedMediaTypeTitle);
        }

        var body = await RequestBody.ReadAsync(request, MaxBodyBytes, context.RequestAborted);
        if (body is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: TooLargeTitle);
        }

        if (Read(body) is not { } usageEvent)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: InvalidTitle);
        }

        var day = SwissTime.Today(clock);
        var started = usageEvent == UsageEvents.Started ? 1 : 0;
        var completed = usageEvent == UsageEvents.Completed ? 1 : 0;
        try
        {
            // Ein einziger Befehl: Gleichzeitige Nachrichten zum selben Tag gehen nicht verloren.
            await db.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO daily_stats (day, started, completed) VALUES ({day}, {started}, {completed})
                ON CONFLICT (day) DO UPDATE
                SET started = daily_stats.started + excluded.started, completed = daily_stats.completed + excluded.completed
                """,
                context.RequestAborted);
        }
        catch (Exception exception) when (DatabaseErrors.Find(exception) is not null)
        {
            StatisticsLog.CountFailed(loggers.CreateLogger(LogCategory), exception);
            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: CountFailedTitle);
        }

        return Results.NoContent();
    }

    /// <summary>Das Ereignis der Nachricht; <c>null</c>, wenn sie kein JSON, unvollständig oder unbekannt ist.</summary>
    private static string? Read(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize(body, UsageEventJsonContext.Default.UsageEvent) is { } message
                && UsageEvents.IsKnown(message.Event)
                ? message.Event
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Meldungen der Nutzungszahlen im Log, ohne Adresse und ohne Inhalt der Anfrage.</summary>
internal static partial class StatisticsLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Ein Zähler konnte nicht erhöht werden.")]
    public static partial void CountFailed(ILogger logger, Exception exception);
}
