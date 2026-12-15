using System.Text.Json;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Vorladen auf der Seite des Fragebogens (Task 5.4b; Entscheidungsprotokoll vom 2026-12-15): Direkt aufgerufen wie über
/// die Startseite lädt der Browser den Index, die Kataloge aller angebotenen Steuerjahre und das Modul
/// <c>resource-collection.js</c> je genau einmal; die Kataloge über die Preload-Links, und der Client nutzt diese
/// Antworten. Gezählt wird mit Resource Timing: Jeder Request ergibt einen Eintrag, auch aus dem HTTP-Cache; nutzt der
/// Client eine vorgeladene Antwort, kommt keiner dazu. Beim Modul nennt Chromium als Auslöser mal «script», mal «other»;
/// dort zählt nur, dass es einmal kommt.
/// </summary>
public sealed class PreloadTests(StackFixture stack)
{
    private const string ResourceCollection = "/_framework/resource-collection.";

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

    private async Task AssertLoadedOnceAsync(IPage page, PageObserver observer)
    {
        await Expect(Weiter(page)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Die Links stehen im Kopf der Seite; ohne sie liefe der Test ins Leere.
        var preloads = await page.Locator("head link[rel=preload][as=fetch]")
            .EvaluateAllAsync<string[]>("links => links.map(link => new URL(link.href).pathname)");
        Assert.Equal(CatalogRequests(stack), preloads.Order(StringComparer.Ordinal));
        await Expect(page.Locator("head link[rel=modulepreload]")).ToHaveCountAsync(1);

        var resources = (await page.EvaluateAsync<JsonElement>(Resources)).EnumerateArray()
            .Select(entry => (Path: entry.GetProperty("path").GetString()!, Initiator: entry.GetProperty("initiator").GetString()))
            .ToList();
        foreach (var path in CatalogRequests(stack))
        {
            Assert.Equal([(path, "link")], resources.Where(resource => resource.Path == path));
        }

        Assert.Single(resources, resource => resource.Path.StartsWith(ResourceCollection, StringComparison.Ordinal));

        // Auch Playwright sieht jeden Request an die API nur einmal; die anderen Tests zählen damit.
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
        Assert.Empty(observer.PageErrors);
    }
}
