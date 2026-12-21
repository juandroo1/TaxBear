using System.Text.Json;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Vorladen auf der Seite des Fragebogens (Task 5.4b; Entscheidungsprotokoll vom 2026-12-15): Direkt aufgerufen wie über
/// die Startseite lädt der Browser den Index, die Kataloge aller angebotenen Steuerjahre und das Modul
/// <c>resource-collection.js</c> je genau einmal; die Kataloge über die Preload-Links, und der Client nutzt diese
/// Antworten. Gezählt wird mit Resource Timing: Jeder Request ergibt einen Eintrag, auch aus dem HTTP-Cache; nutzt der
/// Client eine vorgeladene Antwort, kommt keiner dazu. Beim Modul nennt Chromium als Auslöser mal «script», mal «other»;
/// dort zählt nur, dass es einmal kommt. Dazu bleibt der Fortschritt, den Blazor beim Laden setzt, auf <c>html</c> (Spec
/// 002, Task 2.5). Beary auf der Ladeanzeige (Spec 002, Task 4.3) hat im Browser wie beim Server die Adresse mit
/// Fingerprint der Startseite: Er kommt einmal, über die Startseite aus dem Cache, und nach dem Wechsel zu WebAssembly
/// ohne neuen Request (Plan 002, Abschnitt 8).
/// </summary>
public sealed class PreloadTests(StackFixture stack)
{
    private const string ResourceCollection = "/_framework/resource-collection.";

    /// <summary>
    /// Hält fest, was die Ladeanzeige nach dem Wechsel zu WebAssembly zeigt: Sobald die Karte aus dem Prerendering weg
    /// ist und eine neue dasteht, deren Klassen und die Adresse ihres Bilds, ob es geladen ist und die Adresse vorher.
    /// </summary>
    private const string Takeover = """
        document.addEventListener('DOMContentLoaded', () => {
          const card = document.querySelector('main .loading-step');
          const before = new URL(card.querySelector('img').src).pathname;
          new MutationObserver((_, observer) => {
            const next = document.querySelector('main .loading-step');
            if (document.contains(card) || !next) {
              return;
            }
            const image = next.querySelector('img');
            window.taxbearTakeover = {
              card: next.className,
              before,
              after: image ? new URL(image.src).pathname : '',
              complete: image?.complete ?? false,
            };
            observer.disconnect();
          }).observe(document, { childList: true, subtree: true });
        });
        """;

    private const string Resources = """
        () => performance.getEntriesByType('resource')
          .map(entry => ({ path: new URL(entry.name).pathname, initiator: entry.initiatorType }))
        """;

    [Fact]
    public async Task Direct_call_loads_the_catalogs_and_the_module_once_through_the_preload_links()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);

        await page.GotoAsync("/fragebogen");

        await AssertLoadedOnceAsync(page, observer);
    }

    [Fact]
    public async Task Way_over_the_start_page_loads_the_catalogs_and_the_module_once_through_the_preload_links()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);

        await page.GotoAsync("/");
        await Link(page, "Zum Fragebogen").ClickAsync();

        await AssertLoadedOnceAsync(page, observer);
    }

    /// <summary>
    /// Spec 002, AK-4.1: Wenn WebAssembly übernimmt, ersetzt Blazor die Ladeanzeige aus dem Prerendering durch eine
    /// neue (Plan 002, Entscheidungsprotokoll vom 2026-12-21). Sie zeigt Beary mit derselben Adresse, also ohne neuen
    /// Request und sofort geladen. Der Test hält die Kataloge zurück, bis der Client die Ladeanzeige ersetzt hat.
    /// </summary>
    [Fact]
    public async Task After_webassembly_takes_over_the_loading_screen_shows_the_same_beary()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var catalogs = new TaskCompletionSource();
        await page.RouteAsync("**/api/catalog**", async route =>
        {
            await catalogs.Task;
            await route.ContinueAsync();
        });
        await page.AddInitScriptAsync(Takeover);

        await page.GotoAsync("/fragebogen");
        await page.WaitForFunctionAsync("() => window.taxbearTakeover !== undefined");
        var takeover = await page.EvaluateAsync<JsonElement>("() => window.taxbearTakeover");
        catalogs.SetResult();
        await Expect(Weiter(page)).ToBeVisibleAsync();

        Assert.Equal("card-step loading-step", takeover.GetProperty("card").GetString());
        var before = takeover.GetProperty("before").GetString()!;
        Assert.Matches(@"^/beary\.[a-z0-9]+\.svg$", before);
        Assert.Equal(before, takeover.GetProperty("after").GetString());
        Assert.True(takeover.GetProperty("complete").GetBoolean(), "Beary war nach dem Wechsel nicht sofort da.");
        Assert.Single(await ResourcesAsync(page), resource => IsBeary(resource.Path));
    }

    /// <summary>
    /// Blazor setzt beim Laden von WebAssembly für jede Datei den Fortschritt als Variablen auf <c>html</c>. app.css meldet
    /// sie mit <c>@property</c> als nicht vererbt an; sonst berechnete der Browser dafür jedes Mal den Stil der ganzen Seite
    /// neu (Spec 002, Task 2.5; Entscheidungsprotokoll von Plan 002 vom 2026-12-18). Nach dem Laden trägt <c>html</c> den
    /// Fortschritt, die Elemente darin erben ihn nicht.
    /// </summary>
    [Fact]
    public async Task Progress_of_blazor_stays_on_the_html_element()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync("/fragebogen");
        await Expect(Weiter(page)).ToBeVisibleAsync();

        var values = await page.EvaluateAsync<string[]>("""
            () => ['--blazor-load-percentage', '--blazor-load-percentage-text'].flatMap(name => [
              document.documentElement.style.getPropertyValue(name),
              getComputedStyle(document.documentElement).getPropertyValue(name),
              getComputedStyle(document.body).getPropertyValue(name),
              getComputedStyle(document.querySelector('main h1')).getPropertyValue(name)])
            """);

        Assert.Equal(["100%", "100%", "", "", "\"100%\"", "\"100%\"", "", ""], values.Select(value => value.Trim()));
    }

    private async Task AssertLoadedOnceAsync(IPage page, PageObserver observer)
    {
        await Expect(Weiter(page)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Die Links stehen im Kopf der Seite; ohne sie liefe der Test ins Leere.
        var preloads = await page.Locator("head link[rel=preload][as=fetch]")
            .EvaluateAllAsync<string[]>("links => links.map(link => new URL(link.href).pathname)");
        Assert.Equal(CatalogRequests(stack), preloads.Order(StringComparer.Ordinal));
        await Expect(page.Locator("head link[rel=modulepreload]")).ToHaveCountAsync(1);

        var resources = await ResourcesAsync(page);
        foreach (var path in CatalogRequests(stack))
        {
            Assert.Equal([(path, "link")], resources.Where(resource => resource.Path == path));
        }

        Assert.Single(resources, resource => resource.Path.StartsWith(ResourceCollection, StringComparison.Ordinal));

        // Beary der Ladeanzeige: einmal, mit Fingerprint. Mit einer anderen Adresse im Browser käme ein Eintrag dazu.
        var beary = Assert.Single(resources, resource => IsBeary(resource.Path));
        Assert.Matches(@"^/beary\.[a-z0-9]+\.svg$", beary.Path);

        // Auch Playwright sieht jeden Request an die API nur einmal; die anderen Tests zählen damit.
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
        Assert.Empty(observer.PageErrors);
    }

    private static async Task<List<(string Path, string? Initiator)>> ResourcesAsync(IPage page) =>
        [.. (await page.EvaluateAsync<JsonElement>(Resources)).EnumerateArray()
            .Select(entry => (Path: entry.GetProperty("path").GetString()!, Initiator: entry.GetProperty("initiator").GetString()))];

    /// <summary>Das ganze Bild von Beary, mit oder ohne Fingerprint; nicht der Kopf (<c>beary-head</c>).</summary>
    private static bool IsBeary(string path) =>
        path.StartsWith("/beary.", StringComparison.Ordinal) && path.EndsWith(".svg", StringComparison.Ordinal);
}
