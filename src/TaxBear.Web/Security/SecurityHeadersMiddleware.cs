using TaxBear.Web.Catalog;

namespace TaxBear.Web.Security;

/// <summary>
/// Setzt die Security-Header für jede Antwort (plan.md, Abschnitt 6). In Development nur als Report-Only,
/// damit der Browser-Refresh von <c>dotnet watch</c> funktioniert (Entscheidungsprotokoll). Im Demo-Modus dazu
/// <c>X-Robots-Tag</c>, damit Suchmaschinen die Demo nicht aufnehmen (Spec 002, AK-1.4).
/// </summary>
internal sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment, CatalogStore catalog)
{
    public const string PermissionsPolicy = "camera=(), geolocation=(), microphone=(), payment=(), usb=()";

    /// <summary>Im Demo-Modus auf jeder Antwort, auch auf Fehlern, Dateien und der API.</summary>
    public const string RobotsTag = "noindex, nofollow";

    private readonly string cspHeaderName = environment.IsDevelopment()
        ? "Content-Security-Policy-Report-Only"
        : "Content-Security-Policy";

    public Task InvokeAsync(HttpContext context)
    {
        var nonce = CspNonceFeature.Create();
        context.Features.Set(nonce);

        // Erst kurz vor dem Senden setzen: Der Exception-Handler leert die Header, bevor er die Fehlerseite rendert.
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers[cspHeaderName] = ContentSecurityPolicy.Build(nonce.Value);
            headers["X-Content-Type-Options"] = "nosniff";
            // Für Browser ohne frame-ancestors; ersetzt das SAMEORIGIN, das Antiforgery setzt.
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = PermissionsPolicy;
            if (catalog.IncludesUnverified)
            {
                headers["X-Robots-Tag"] = RobotsTag;
            }

            return Task.CompletedTask;
        });

        return next(context);
    }
}

internal static class SecurityHeadersApplicationBuilderExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.UseMiddleware<SecurityHeadersMiddleware>();
}
