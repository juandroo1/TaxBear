using System.Collections.Concurrent;

namespace TaxBear.E2E;

/// <summary>
/// Beobachtet eine Seite über alle Navigationen hinweg: CSP-Verstösse, Skriptfehler, Requests und WebSockets.
/// </summary>
public sealed class PageObserver
{
    // Meldet jeden CSP-Verstoss als Konsolenfehler; so übersteht die Meldung auch einen vollen Seitenwechsel.
    private const string CspProbe =
        "document.addEventListener('securitypolicyviolation', e => " +
        "console.error('securitypolicyviolation: ' + e.violatedDirective + ' ' + e.blockedURI));";

    private readonly ConcurrentQueue<string> consoleErrors = new();
    private readonly ConcurrentQueue<string> pageErrors = new();
    private readonly ConcurrentQueue<string> requestUrls = new();
    private readonly ConcurrentQueue<string> webSocketUrls = new();

    private PageObserver()
    {
    }

    /// <summary>Verstösse aus dem Probe-Skript und die eigenen CSP-Meldungen von Chromium.</summary>
    public IReadOnlyList<string> CspViolations => consoleErrors
        .Where(text => text.Contains("securitypolicyviolation", StringComparison.Ordinal)
            || text.Contains("Content Security Policy", StringComparison.OrdinalIgnoreCase))
        .ToArray();

    public IReadOnlyList<string> PageErrors => pageErrors.ToArray();

    public IReadOnlyList<string> RequestUrls => requestUrls.ToArray();

    public IReadOnlyList<string> WebSocketUrls => webSocketUrls.ToArray();

    /// <summary>Die Pfade der Requests an die API, sortiert.</summary>
    public IReadOnlyList<string> ApiPaths =>
        [.. requestUrls
            .Where(url => !url.StartsWith("data:", StringComparison.Ordinal))
            .Select(url => new Uri(url).PathAndQuery)
            .Where(path => path.StartsWith("/api/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];

    public static async Task<PageObserver> AttachAsync(IPage page)
    {
        var observer = new PageObserver();
        await page.AddInitScriptAsync(CspProbe);
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                observer.consoleErrors.Enqueue(message.Text);
            }
        };
        page.PageError += (_, error) => observer.pageErrors.Enqueue(error);
        page.Request += (_, request) => observer.requestUrls.Enqueue(request.Url);
        page.WebSocket += (_, socket) => observer.webSocketUrls.Enqueue(socket.Url);
        return observer;
    }
}
