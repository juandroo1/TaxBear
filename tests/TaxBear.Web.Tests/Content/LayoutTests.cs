using System.Net;
using System.Text.RegularExpressions;

using AngleSharp.Dom;

using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Kopfzeile mit Beary, Favicon und Fehlerseiten (Task 5.4; Entscheidungsprotokoll vom 2026-12-15): Die Kopfzeile steht
/// auf jeder Seite vor <c>main</c>, auch im Fragebogen und auf den Fehlerseiten; Bearys Kopf ist dekorativ und zugleich das
/// Favicon. Die Texte der Fehlerseiten und der Meldung bei unerwarteten Fehlern stehen in Pages.resx.
/// </summary>
public sealed class LayoutTests(UnpublishedCatalogApp app) : IClassFixture<UnpublishedCatalogApp>
{
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/so-funktioniert-taxbear", HttpStatusCode.OK)]
    [InlineData("/datenschutz", HttpStatusCode.OK)]
    [InlineData("/impressum", HttpStatusCode.OK)]
    [InlineData("/fragebogen", HttpStatusCode.OK)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound)]
    [InlineData("/Error", HttpStatusCode.OK)]
    public async Task Every_page_has_the_header_with_Bearys_head_and_a_link_to_the_start_page(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        var header = Assert.Single(page.QuerySelectorAll("header"));
        Assert.Equal(["site-header", "no-print"], header.ClassList);
        Assert.Equal("MAIN", header.NextElementSibling?.TagName);
        var link = Assert.Single(header.QuerySelectorAll("a"));
        Assert.Equal("/", link.GetAttribute("href"));
        Assert.Equal("TaxBear", Html.Text(link));
        var image = Assert.Single(link.QuerySelectorAll("img"));
        Assert.Equal(string.Empty, image.GetAttribute("alt"));
        Assert.Equal(["36", "36"], [image.GetAttribute("width"), image.GetAttribute("height")]);
        Assert.Matches(Asset("beary-head"), image.GetAttribute("src") ?? string.Empty);
    }

    /// <summary>Das Favicon ist dieselbe Datei wie Bearys Kopf in der Kopfzeile; beide Bilder liefert der Server als SVG.</summary>
    [Fact]
    public async Task Favicon_is_Bearys_head_and_both_pictures_are_served_as_svg()
    {
        var page = await Html.GetAsync(app.Factory, "/");

        var icon = Assert.Single(page.Head!.QuerySelectorAll("link[rel='icon']"));
        Assert.Equal("image/svg+xml", icon.GetAttribute("type"));
        var head = Assert.Single(page.QuerySelectorAll("header img")).GetAttribute("src");
        Assert.Equal(head, icon.GetAttribute("href"));
        var beary = Assert.Single(Html.MainOf(page).QuerySelectorAll("img")).GetAttribute("src");
        Assert.Matches(Asset("beary"), beary ?? string.Empty);

        using var client = app.Factory.CreateClient();
        foreach (var (url, file) in new[] { (head, "beary-head.svg"), (beary, "beary.svg") })
        {
            using var response = await client.GetAsync($"/{url}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(
                await File.ReadAllTextAsync(RepositoryLayout.PathOf($"src/TaxBear.Web/wwwroot/{file}"), TestContext.Current.CancellationToken),
                await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task Not_found_page_has_its_texts_from_the_resources()
    {
        var page = await Html.GetAsync(app.Factory, "/gibt-es-nicht", HttpStatusCode.NotFound);
        var main = Html.MainOf(page);

        Assert.Equal("Seite nicht gefunden – TaxBear", page.Title);
        Assert.Equal("Seite nicht gefunden", Html.Text(Assert.Single(main.QuerySelectorAll("h1"))));
        Assert.Equal(["Diese Seite gibt es nicht.", "Zur Startseite"], main.QuerySelectorAll("p").Select(Html.Text));
        Assert.Equal("/", Assert.Single(main.QuerySelectorAll("a")).GetAttribute("href"));
    }

    [Fact]
    public async Task Error_page_has_its_texts_from_the_resources_and_the_request_id()
    {
        var page = await Html.GetAsync(app.Factory, "/Error");
        var main = Html.MainOf(page);

        Assert.Equal("Fehler – TaxBear", page.Title);
        Assert.Equal("Etwas ist schiefgelaufen", Html.Text(Assert.Single(main.QuerySelectorAll("h1"))));
        var paragraphs = main.QuerySelectorAll("p");
        Assert.Equal(2, paragraphs.Length);
        Assert.Equal("Bitte versuche es später noch einmal.", Html.Text(paragraphs[0]));
        var id = Html.Text(Assert.Single(paragraphs[1].QuerySelectorAll("code")));
        Assert.NotEmpty(id);
        Assert.Equal($"Fehler-ID: {id}", Html.Text(paragraphs[1]));
    }

    /// <summary>Die Meldung bei unerwarteten Fehlern; blazor.web.js zeigt sie an und bindet «Neu laden» und Schliessen.</summary>
    [Fact]
    public async Task Error_banner_has_its_texts_from_the_resources()
    {
        var page = await Html.GetAsync(app.Factory, "/");

        var banner = page.GetElementById("blazor-error-ui");
        Assert.NotNull(banner);
        Assert.StartsWith("Ein unerwarteter Fehler ist aufgetreten.", Html.Text(banner), StringComparison.Ordinal);
        var reload = Assert.Single(banner.QuerySelectorAll("a.reload"));
        Assert.Equal("Neu laden", Html.Text(reload));
        var dismiss = Assert.Single(banner.QuerySelectorAll("button.dismiss"));
        Assert.Equal("button", dismiss.GetAttribute("type"));
        Assert.Equal("Meldung schliessen", dismiss.GetAttribute("aria-label"));
    }

    /// <summary>Der Name eines Bilds aus wwwroot, wie <c>@Assets</c> ihn ausgibt: mit oder ohne Fingerabdruck.</summary>
    private static Regex Asset(string name) => new($@"^{Regex.Escape(name)}(\.[a-z0-9]+)?\.svg$", RegexOptions.None, TimeSpan.FromSeconds(1));
}
