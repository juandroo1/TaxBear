namespace TaxBear.Web.Security;

/// <summary>
/// Setzt die Security-Header für jede Antwort (plan.md, Abschnitt 6). In Development nur als Report-Only,
/// damit der Browser-Refresh von <c>dotnet watch</c> funktioniert (Entscheidungsprotokoll).
/// </summary>
internal sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    public const string PermissionsPolicy = "camera=(), geolocation=(), microphone=(), payment=(), usb=()";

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
