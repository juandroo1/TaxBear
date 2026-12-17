using System.Net;
using System.Text.Json;

using AngleSharp.Dom;
using AngleSharp.Html.Dom;

using TaxBear.Domain.Catalog;
using TaxBear.Web.Catalog;
using TaxBear.Web.Components;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Vorladen auf der Seite des Fragebogens (Task 5.4b; Entscheidungsprotokoll vom 2026-12-15): Preload-Links für den Index
/// und den Katalog jedes angebotenen Steuerjahrs, wie der Client sie lädt, und das Modul <c>resource-collection.js</c> mit
/// Adresse und Prüfsumme aus der Import-Map; auf den anderen Seiten nichts davon.
/// </summary>
public sealed class PreloadTests(PublishedCatalogApp app) : IClassFixture<PublishedCatalogApp>
{
    [Fact]
    public async Task Questionnaire_preloads_the_index_and_the_catalog_of_the_offered_year()
    {
        var page = await Html.GetAsync(app.Factory, "/fragebogen");

        Assert.Equal([CatalogEndpoints.Path, $"{CatalogEndpoints.Path}/2099"], CatalogPreloads(page));
    }

    /// <summary>Das Modul kommt mit derselben Adresse und Prüfsumme wie in der Import-Map, die Blazor beim Start nutzt.</summary>
    [Fact]
    public async Task Questionnaire_preloads_the_resource_collection_module_from_the_import_map()
    {
        var page = await Html.GetAsync(app.Factory, "/fragebogen");

        using var importMap = JsonDocument.Parse(Assert.Single(page.QuerySelectorAll("script[type='importmap']")).TextContent);
        var url = importMap.RootElement.GetProperty("imports").GetProperty(QuestionnairePreload.ResourceCollectionModule).GetString();
        var integrity = importMap.RootElement.GetProperty("integrity").GetProperty(url!).GetString();
        Assert.Matches(@"^\./_framework/resource-collection\.[^/]+\.js$", url);
        Assert.StartsWith("sha256-", integrity, StringComparison.Ordinal);

        var module = Assert.Single(page.Head!.QuerySelectorAll("link[rel='modulepreload']"));
        Assert.Equal(url, module.GetAttribute("href"));
        Assert.Equal(integrity, module.GetAttribute("integrity"));
    }

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/so-funktioniert-taxbear", HttpStatusCode.OK)]
    [InlineData("/datenschutz", HttpStatusCode.OK)]
    [InlineData("/impressum", HttpStatusCode.OK)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound)]
    [InlineData("/Error", HttpStatusCode.OK)]
    public async Task Other_pages_preload_nothing(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        Assert.Empty(page.QuerySelectorAll("link[rel='preload'][as='fetch'], link[rel='preload'][href^='/api/'], link[rel='modulepreload']"));
    }

    /// <summary>
    /// Die Preload-Links für die Kataloge, mit den Attributen, die der Browser braucht, um sie dem Request des Clients
    /// zuzuordnen: <c>as="fetch"</c> und <c>crossorigin="anonymous"</c>; <c>fetchpriority="low"</c>, damit sie Skripte und
    /// CSS nicht bremsen. Den Link für <c>dotnet.js</c> (<c>as="script"</c>) setzt Blazor selbst.
    /// </summary>
    internal static IReadOnlyList<string> CatalogPreloads(IHtmlDocument page)
    {
        var links = page.QuerySelectorAll("link[rel='preload']:not([as='script'])").ToList();
        Assert.All(links, link => Assert.Same(page.Head, link.ParentElement));
        Assert.All(links, link => Assert.Equal(
            ["fetch", "anonymous", "low"],
            [link.GetAttribute("as"), link.GetAttribute("crossorigin"), link.GetAttribute("fetchpriority")]));
        return [.. links.Select(link => link.GetAttribute("href") ?? string.Empty)];
    }
}

/// <summary>Vorladen ohne angebotenes Steuerjahr: nur der Index, den der Client auch dann lädt.</summary>
public sealed class PreloadWithoutTaxYearTests(UnpublishedCatalogApp app) : IClassFixture<UnpublishedCatalogApp>
{
    [Fact]
    public async Task Questionnaire_preloads_only_the_index()
    {
        var page = await Html.GetAsync(app.Factory, "/fragebogen");

        Assert.Equal([CatalogEndpoints.Path], PreloadTests.CatalogPreloads(page));
    }
}

/// <summary>
/// Vorladen mit dem Katalog im Repository im Demo-Modus, wie lokal, in der CI und auf dem Server: alle angebotenen
/// Steuerjahre, heute nur 2026, weil der Entwurf 2027 noch keine Fragekarten hat (Spec 002, AK-1.3).
/// </summary>
public sealed class RepositoryPreloadTests(PostgresServer postgres)
{
    [Fact]
    public async Task Questionnaire_preloads_every_catalog_the_client_loads_including_drafts()
    {
        await using var factory = new CatalogAppFactory(postgres, showUnverified: "true");
        using var client = factory.CreateClient();
        var index = await CatalogApi.GetAsync(client, CatalogEndpoints.Path, CatalogContractJsonContext.Default.CatalogIndex);

        var page = await Html.GetAsync(factory, "/fragebogen");

        Assert.Equal([2026], index.Years.Select(year => year.TaxYear));
        Assert.All(index.Years, year => Assert.Equal("draft", year.Status));
        Assert.Equal(
            [CatalogEndpoints.Path, .. index.Years.Select(year => $"{CatalogEndpoints.Path}/{year.TaxYear}")],
            PreloadTests.CatalogPreloads(page));
    }
}
