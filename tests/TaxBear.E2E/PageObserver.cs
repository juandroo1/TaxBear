using System.Collections.Concurrent;

namespace TaxBear.E2E;

/// <summary>
/// Beobachtet eine Seite über alle Navigationen hinweg: CSP-Verstösse, Skriptfehler, Requests, die Nachrichten für die
/// Nutzungszahlen und WebSockets.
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
    private readonly ConcurrentQueue<string> usageEvents = new();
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

    /// <summary>Die Bodys der Nachrichten für die Nutzungszahlen, in ihrer Reihenfolge, z. B. <c>{"event":"started"}</c>.</summary>
    public IReadOnlyList<string> UsageEvents => usageEvents.ToArray();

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
        page.Request += (_, request) =>
        {
            observer.requestUrls.Enqueue(request.Url);
            if (request.Method == "POST" && IsUsage(request.Url))
            {
                observer.usageEvents.Enqueue(request.PostData ?? string.Empty);
            }
        };
        page.WebSocket += (_, socket) => observer.webSocketUrls.Enqueue(socket.Url);
        return observer;
    }

    /// <summary>
    /// Wartet höchstens 15 Sekunden, bis der Browser so viele Nachrichten für die Nutzungszahlen geschickt hat: Sie gehen
    /// im Hintergrund weg, ohne dass die Seite etwas anzeigt.
    /// </summary>
    public async Task WaitForUsageEventsAsync(int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (usageEvents.Count < count && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Geht der Request an <c>/api/stats/event</c>?</summary>
    public static bool IsUsage(string url) =>
        !url.StartsWith("data:", StringComparison.Ordinal) && new Uri(url).AbsolutePath == StackFixture.UsagePath;
}
