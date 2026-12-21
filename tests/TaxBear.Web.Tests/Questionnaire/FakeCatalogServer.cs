using System.Collections.Concurrent;
using System.Net;
using System.Text;

using TaxBear.Domain.Catalog;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Server für den Client im Test: liefert den Index und die Kataloge unter <c>/api/catalog</c> und merkt sich jeden Request.
/// So prüfen die Tests, dass der Client die Kataloge aller Steuerjahre lädt und danach nichts mehr (AK-2.8). Meldungen an
/// <c>POST /api/feedback</c> nimmt er mit dem Status aus <see cref="FeedbackStatus"/> an (Task 5.2), Nachrichten für die
/// Nutzungszahlen an <c>POST /api/stats/event</c> mit dem Status aus <see cref="UsageStatus"/> (Task 5.3).
/// </summary>
internal sealed class FakeCatalogServer : HttpMessageHandler
{
    public static readonly Uri BaseAddress = new("http://localhost/");

    private readonly ConcurrentDictionary<string, string> responses = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> failures = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> requests = new();
    private readonly ConcurrentQueue<FeedbackPost> posts = new();
    private readonly ConcurrentQueue<UsagePost> usagePosts = new();

    /// <summary>Pfade aller Requests in ihrer Reihenfolge, z. B. <c>/api/catalog/2026</c>.</summary>
    public IReadOnlyCollection<string> Requests => requests;

    /// <summary>Die Meldungen, die der Client geschickt hat, mit Content-Type und Body.</summary>
    public IReadOnlyCollection<FeedbackPost> Posts => posts;

    /// <summary>Die Nachrichten für die Nutzungszahlen, die der Client geschickt hat, in ihrer Reihenfolge.</summary>
    public IReadOnlyCollection<UsagePost> UsagePosts => usagePosts;

    /// <summary>Antwort auf <c>POST /api/stats/event</c>; <c>null</c> heisst, der Server ist nicht erreichbar.</summary>
    public HttpStatusCode? UsageStatus { get; set; } = HttpStatusCode.NoContent;

    /// <summary>Läuft, sobald eine Nachricht für die Nutzungszahlen ankommt; z. B. um den Speicher in diesem Moment zu lesen.</summary>
    public Action? OnUsagePost { get; set; }

    /// <summary>Antwort auf <c>POST /api/feedback</c>; <c>null</c> heisst, der Server ist nicht erreichbar.</summary>
    public HttpStatusCode? FeedbackStatus { get; set; } = HttpStatusCode.NoContent;

    /// <summary>Hält die Antwort auf Meldungen zurück, bis die Aufgabe fertig ist; für Doppelklicks.</summary>
    public Task? FeedbackDelay { get; set; }

    /// <summary>Hält Index und Kataloge zurück, bis die Aufgabe fertig ist; für die Ladeanzeige.</summary>
    public Task? CatalogDelay { get; set; }

    /// <summary>Liefert die Kataloge; der Index nennt sie in dieser Reihenfolge.</summary>
    public FakeCatalogServer Serve(bool includesUnverified, params TaxYearCatalog[] catalogs)
    {
        responses["/api/catalog"] = RepositoryCatalogs.Json(RepositoryCatalogs.Index(includesUnverified, catalogs));
        foreach (var catalog in catalogs)
        {
            responses[$"/api/catalog/{catalog.TaxYear}"] = RepositoryCatalogs.Json(catalog);
        }

        return this;
    }

    /// <summary>Liefert für den Pfad dieses JSON, z. B. einen Katalog, dessen Abzüge sich nicht lesen lassen.</summary>
    public FakeCatalogServer Respond(string path, string json)
    {
        responses[path] = json;
        return this;
    }

    /// <summary>Die nächsten <paramref name="times"/> Requests auf den Pfad scheitern mit Status 500.</summary>
    public FakeCatalogServer Fail(string path, int times = 1)
    {
        failures[path] = times;
        return this;
    }

    public HttpClient CreateClient() => new(this, disposeHandler: false) { BaseAddress = BaseAddress };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        requests.Enqueue(path);
        if (request.Method == HttpMethod.Post && path == "/api/feedback")
        {
            posts.Enqueue(new FeedbackPost(
                request.Content?.Headers.ContentType?.ToString(),
                request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));
            if (FeedbackDelay is { } delay)
            {
                await delay;
            }

            return FeedbackStatus is { } status
                ? new HttpResponseMessage(status)
                : throw new HttpRequestException("Der Server ist nicht erreichbar.");
        }

        if (request.Method == HttpMethod.Post && path == "/api/stats/event")
        {
            // Synchron gelesen, damit die Nachrichten in der Reihenfolge ihres Versands in der Liste stehen.
            var body = string.Empty;
            if (request.Content is { } content)
            {
                using var reader = new StreamReader(content.ReadAsStream(cancellationToken), Encoding.UTF8);
                body = reader.ReadToEnd();
            }

            usagePosts.Enqueue(new UsagePost(request.Content?.Headers.ContentType?.ToString(), body, FetchOption(request, "credentials")));
            OnUsagePost?.Invoke();
            return UsageStatus is { } status
                ? new HttpResponseMessage(status)
                : throw new HttpRequestException("Der Server ist nicht erreichbar.");
        }

        if (request.Method != HttpMethod.Get)
        {
            return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
        }

        if (CatalogDelay is { } hold && path.StartsWith("/api/catalog", StringComparison.Ordinal))
        {
            await hold;
        }

        if (failures.TryGetValue(path, out var left) && left > 0)
        {
            failures[path] = left - 1;
            return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        }

        return responses.TryGetValue(path, out var json)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Eine Option für <c>fetch</c> im Browser, wie sie <c>SetBrowserRequestCredentials</c> und
    /// <c>SetBrowserRequestOption</c> am Request ablegen; <c>null</c> ohne Option.
    /// </summary>
    private static string? FetchOption(HttpRequestMessage request, string name) =>
        request.Options.TryGetValue(new HttpRequestOptionsKey<IDictionary<string, object>>("WebAssemblyFetchOptions"), out var options)
        && options.TryGetValue(name, out var value)
            ? value as string
            : null;
}

/// <summary>Eine Meldung an <c>POST /api/feedback</c>, wie sie beim Server ankommt.</summary>
internal sealed record FeedbackPost(string? ContentType, string Body);

/// <summary>
/// Eine Nachricht an <c>POST /api/stats/event</c>, wie sie beim Server ankommt, mit der Option <c>credentials</c> für
/// <c>fetch</c>: <c>omit</c> heisst, der Browser schickt kein Cookie mit.
/// </summary>
internal sealed record UsagePost(string? ContentType, string Body, string? Credentials);
