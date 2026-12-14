using System.Collections.Concurrent;
using System.Net;
using System.Text;

using TaxBear.Domain.Catalog;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Server für den Client im Test: liefert den Index und die Kataloge unter <c>/api/catalog</c> und merkt sich jeden Request.
/// So prüfen die Tests, dass der Client die Kataloge aller Steuerjahre lädt und danach nichts mehr (AK-2.8).
/// </summary>
internal sealed class FakeCatalogServer : HttpMessageHandler
{
    public static readonly Uri BaseAddress = new("http://localhost/");

    private readonly ConcurrentDictionary<string, string> responses = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> failures = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> requests = new();

    /// <summary>Pfade aller Requests in ihrer Reihenfolge, z. B. <c>/api/catalog/2026</c>.</summary>
    public IReadOnlyCollection<string> Requests => requests;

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

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        requests.Enqueue(path);
        if (request.Method != HttpMethod.Get)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.MethodNotAllowed));
        }

        if (failures.TryGetValue(path, out var left) && left > 0)
        {
            failures[path] = left - 1;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }

        return Task.FromResult(responses.TryGetValue(path, out var json)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
