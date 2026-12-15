using System.Text.Json;

using TaxBear.Data;
using TaxBear.Domain.Feedback;
using TaxBear.Web.Catalog;
using TaxBear.Web.Database;
using TaxBear.Web.Security;

using FeedbackRow = TaxBear.Data.Feedback;

namespace TaxBear.Web.Feedback;

/// <summary>
/// <c>POST /api/feedback</c> (Task 5.2; AK-5.1, AK-8.1): speichert eine Meldung mit genau Text, Art, Abzug, Steuerjahr und
/// dem Zeitpunkt des Servers, ohne IP-Adresse und User-Agent. Nur JSON: Fremde Websites können JSON nur nach einem
/// CORS-Preflight schicken, den TaxBear nicht erlaubt, und ihre Formulare schicken kein JSON; ein Antiforgery-Token braucht
/// es so nicht. Weder Text noch Abzug noch Adresse kommen ins Log.
/// </summary>
internal static partial class FeedbackEndpoints
{
    public const string Path = "/api/feedback";

    /// <summary>Grösster Body: 1'000 Zeichen auch dann, wenn jedes als <c>\uXXXX</c> kommt, dazu die übrigen Felder.</summary>
    public const int MaxBodyBytes = 16 * 1024;

    public const string UnsupportedMediaTypeTitle = "Meldungen nimmt TaxBear nur als JSON an.";
    public const string TooLargeTitle = "Die Meldung ist zu gross.";
    public const string InvalidTitle = "Die Meldung ist ungültig.";
    public const string SaveFailedTitle = "Die Meldung konnte nicht gespeichert werden.";

    /// <summary>Kategorie der Meldungen im Log.</summary>
    public const string LogCategory = "TaxBear.Web.Feedback";

    public static IEndpointRouteBuilder MapFeedbackApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path, SaveAsync).RequireRateLimiting(RateLimits.FeedbackPolicy);
        return endpoints;
    }

    private static async Task<IResult> SaveAsync(
        HttpContext context,
        CatalogStore store,
        TaxBearDbContext db,
        TimeProvider clock,
        FeedbackTotalLimiter total,
        ILoggerFactory loggers)
    {
        var request = context.Request;
        if (!request.HasJsonContentType())
        {
            return Results.Problem(statusCode: StatusCodes.Status415UnsupportedMediaType, title: UnsupportedMediaTypeTitle);
        }

        var body = await ReadBodyAsync(request, context.RequestAborted);
        if (body is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: TooLargeTitle);
        }

        FeedbackSubmission? submission;
        try
        {
            submission = JsonSerializer.Deserialize(body, FeedbackJsonContext.Default.FeedbackSubmission);
        }
        catch (JsonException)
        {
            submission = null;
        }

        if (submission is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: InvalidTitle);
        }

        var check = FeedbackValidation.Check(submission, store.Catalogs);
        if (check.Errors.Count > 0)
        {
            return Results.ValidationProblem(check.Errors, title: InvalidTitle);
        }

        // Erst nach dem Limit je Adresse und der Prüfung: Abgelehnte Meldungen brauchen die Gesamtgrenze nicht auf.
        using var lease = total.Acquire();
        if (!lease.IsAcquired)
        {
            RateLimits.SetRetryAfter(context.Response, lease);
            return RateLimits.TooManyRequests();
        }

        db.Feedback.Add(new FeedbackRow
        {
            CreatedAt = clock.GetUtcNow(),
            Year = submission.Year,
            RuleId = check.RuleId,
            Kind = check.Kind,
            Message = check.Message,
            Status = FeedbackStatus.New,
        });
        try
        {
            await db.SaveChangesAsync(context.RequestAborted);
        }
        catch (Exception exception) when (DatabaseErrors.Find(exception) is not null)
        {
            // Die Meldungen von Npgsql und EF enthalten keine Werte (ohne Sensitive Data Logging und Error Detail).
            FeedbackLog.SaveFailed(loggers.CreateLogger(LogCategory), exception);
            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: SaveFailedTitle);
        }

        return Results.NoContent();
    }

    /// <summary>Liest den Body bis <see cref="MaxBodyBytes"/>; ist er grösser, <c>null</c>.</summary>
    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (request.ContentLength > MaxBodyBytes)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBodyBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}

/// <summary>Meldungen im Log; sie enthalten nie Text, Abzug oder Adresse einer Meldung.</summary>
internal static partial class FeedbackLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Eine Meldung konnte nicht gespeichert werden.")]
    public static partial void SaveFailed(ILogger logger, Exception exception);
}
