namespace TaxBear.Web.Security;

/// <summary>
/// Content-Security-Policy der App (plan.md, Abschnitt 6): nur der eigene Origin, keine Inline-Skripte ausser
/// der Import-Map von Blazor, die die Nonce des Requests trägt.
/// </summary>
internal static class ContentSecurityPolicy
{
    public static string Build(string nonce) => string.Join("; ",
        "default-src 'self'",
        // 'wasm-unsafe-eval': Der Browser kompiliert die .NET-Laufzeit von Blazor WebAssembly.
        $"script-src 'self' 'wasm-unsafe-eval' 'nonce-{nonce}'",
        "style-src 'self'",
        // data: für das Warnsymbol der Blazor-Fehleranzeige in app.css
        "img-src 'self' data:",
        "connect-src 'self'",
        "base-uri 'self'",
        "form-action 'self'",
        "object-src 'none'",
        "frame-ancestors 'none'");
}
