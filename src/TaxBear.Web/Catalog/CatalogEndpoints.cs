using System.Globalization;

using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

using TaxBear.Web.Security;

namespace TaxBear.Web.Catalog;

/// <summary>
/// Katalog-API (Task 1.9): <c>GET /api/catalog</c> nennt die angebotenen Steuerjahre, <c>GET /api/catalog/{jahr}</c>
/// liefert den Katalog eines angebotenen Steuerjahrs. Die Antworten liegen fertig im Speicher; der Browser fragt mit dem
/// ETag jedes Mal nach und erhält 304, wenn sich nichts geändert hat (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
internal static class CatalogEndpoints
{
    public const string Path = "/api/catalog";

    public const string JsonContentType = "application/json; charset=utf-8";

    public const string NotOfferedTitle = "Für dieses Steuerjahr gibt es keinen Katalog.";

    public static IEndpointRouteBuilder MapCatalogApi(this IEndpointRouteBuilder endpoints)
    {
        // Rate-Limiting je Adresse (Task 5.2, AK-8.1): ein Aufruf des Fragebogens braucht 3 Anfragen.
        var api = endpoints.MapGroup(Path).RequireRateLimiting(RateLimits.CatalogPolicy);
        api.MapGet(string.Empty, (HttpContext context, CatalogStore store) => Serve(context, store.Index));
        api.MapGet("/{year}", (string year, HttpContext context, CatalogStore store) =>
            TryParseYear(year, out var taxYear) && store.Years.TryGetValue(taxYear, out var response)
                ? Serve(context, response)
                : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: NotOfferedTitle));
        return endpoints;
    }

    /// <summary>Wählt die Codierung nach <c>Accept-Encoding</c>: Brotli vor gzip, bei gleicher Gewichtung; sonst ohne.</summary>
    internal static string? ChooseEncoding(IList<StringWithQualityHeaderValue> accepted)
    {
        var brotli = Quality(accepted, "br");
        var gzip = Quality(accepted, "gzip");
        if (brotli > 0 && brotli >= gzip)
        {
            return "br";
        }

        return gzip > 0 ? "gzip" : null;
    }

    private static IResult Serve(HttpContext context, CatalogResponse response)
    {
        var headers = context.Response.Headers;
        headers.CacheControl = "no-cache";
        headers.Vary = HeaderNames.AcceptEncoding;
        headers.ETag = response.ETag.ToString();

        var request = context.Request.GetTypedHeaders();
        if (request.IfNoneMatch.Any(tag => tag.Equals(EntityTagHeaderValue.Any) || tag.Compare(response.ETag, useStrongComparison: false)))
        {
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }

        var encoding = ChooseEncoding(request.AcceptEncoding);
        if (encoding is not null)
        {
            headers.ContentEncoding = encoding;
        }

        var body = encoding switch
        {
            "br" => response.Brotli,
            "gzip" => response.Gzip,
            _ => response.Json,
        };
        return Results.Bytes(body, JsonContentType);
    }

    /// <summary>Nur die übliche Schreibweise, z. B. 2026, nicht 02026.</summary>
    private static bool TryParseYear(string text, out int year) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out year)
        && year.ToString(CultureInfo.InvariantCulture) == text;

    /// <summary>Gewichtung einer Codierung; ohne eigenen Eintrag gilt die von <c>*</c>, sonst 0.</summary>
    private static double Quality(IList<StringWithQualityHeaderValue> accepted, string encoding)
    {
        var entry = accepted.FirstOrDefault(value => StringSegment.Equals(value.Value, encoding, StringComparison.OrdinalIgnoreCase))
            ?? accepted.FirstOrDefault(value => StringSegment.Equals(value.Value, "*", StringComparison.Ordinal));
        return entry is null ? 0 : entry.Quality ?? 1;
    }
}
