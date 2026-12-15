using System.Collections.Concurrent;
using System.Net;
using System.Text;

using TaxBear.Domain.Catalog;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Server für den Client im Test: liefert den Index und die Kataloge unter <c>/api/catalog</c> und merkt sich jeden Request.
/// So prüfen die Tests, dass der Client die Kataloge aller Steuerjahre lädt und danach nichts mehr (AK-2.8). Meldungen an
/// <c>POST /api/feedback</c> nimmt er mit dem Status aus <see cref="FeedbackStatus"/> an (Task 5.2).
/// </summary>
internal sealed class FakeCatalogServer : HttpMessageHandler
{
    public static readonly Uri BaseAddress = new("http://localhost/");

    private readonly ConcurrentDictionary<string, string> responses = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> failures = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> requests = new();
    private readonly ConcurrentQueue<FeedbackPost> posts = new();

    /// <summary>Pfade aller Requests in ihrer Reihenfolge, z. B. <c>/api/catalog/2026</c>.</summary>
    public IReadOnlyCollection<string> Requests => requests;

    /// <summary>Die Meldungen, die der Client geschickt hat, mit Content-Type und Body.</summary>
    public IReadOnlyCollection<FeedbackPost> Posts => posts;

    /// <summary>Antwort auf <c>POST /api/feedback</c>; <c>null</c> heisst, der Server ist nicht erreichbar.</summary>
    public HttpStatusCode? FeedbackStatus { get; set; } = HttpStatusCode.NoContent;

    /// <summary>Hält die Antwort auf Meldungen zurück, bis die Aufgabe fertig ist; für Doppelklicks.</summary>
    public Task? FeedbackDelay { get; set; }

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

        if (request.Method != HttpMethod.Get)
        {
            return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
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
}

/// <summary>Eine Meldung an <c>POST /api/feedback</c>, wie sie beim Server ankommt.</summary>
internal sealed record FeedbackPost(string? ContentType, string Body);
