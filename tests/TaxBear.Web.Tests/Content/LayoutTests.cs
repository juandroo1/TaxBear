using System.Net;
using System.Text.RegularExpressions;

using AngleSharp.Dom;

using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Kopfzeile mit Beary, Favicon und Fehlerseiten (Task 5.4; Entscheidungsprotokoll vom 2026-12-15): Die Kopfzeile steht
/// auf jeder Seite vor <c>main</c>, auch im Fragebogen und auf den Fehlerseiten; Bearys Kopf ist dekorativ und zugleich das
/// Favicon. Die Texte der Fehlerseiten und der Meldung bei unerwarteten Fehlern stehen in Pages.resx. Seit Spec 002,
/// Task 2.4 steht Beary auf runder Fläche, und Fehlerseiten und Meldung sehen aus wie im Entwurf.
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
        var disc = image.ParentElement;
        Assert.Equal(["SPAN", "beary-disc"], [disc?.TagName, disc?.ClassName]);
        Assert.Equal(link, disc?.ParentElement);
    }

    /// <summary>
    /// Umschalter für die Darstellung rechts neben dem Namen, auf jeder Seite (Spec 002, AK-2.1 und AK-2.5; Task 2.3): ab
    /// Tablet drei Radioknöpfe in der Gruppe «Darstellung», auf dem Smartphone ein Knopf, dessen Name die Wahl nennt, dazu
    /// eine leere Live-Region. Gruppe und Knopf rendert der Server mit <c>hidden</c>; erst theme.js zeigt sie, also fehlen
    /// sie ohne JavaScript. Ohne Wahl gilt «System».
    /// </summary>
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/so-funktioniert-taxbear", HttpStatusCode.OK)]
    [InlineData("/datenschutz", HttpStatusCode.OK)]
    [InlineData("/impressum", HttpStatusCode.OK)]
    [InlineData("/fragebogen", HttpStatusCode.OK)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound)]
    [InlineData("/Error", HttpStatusCode.OK)]
    public async Task Every_page_has_the_theme_switch_hidden_until_the_script_shows_it(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        var header = Assert.Single(page.QuerySelectorAll("header"));
        var bar = Assert.Single(header.Children, child => child.ClassList.Contains("site-header-bar"));
        Assert.Equal(["A", "FIELDSET", "BUTTON", "P"], bar.Children.Select(child => child.TagName));

        var group = bar.Children[1];
        Assert.Equal(["theme-switch"], group.ClassList);
        Assert.True(group.HasAttribute("hidden"), "Die Gruppe ist ohne JavaScript sichtbar.");
        var legend = Assert.Single(group.QuerySelectorAll("legend"));
        Assert.Equal(["visually-hidden"], legend.ClassList);
        Assert.Equal("Darstellung", Html.Text(legend));
        var radios = group.QuerySelectorAll("input").ToArray();
        Assert.Equal(["system", "light", "dark"], radios.Select(radio => radio.GetAttribute("value")));
        Assert.Equal(["darstellung-system", "darstellung-hell", "darstellung-dunkel"], radios.Select(radio => radio.Id));
        Assert.All(radios, radio => Assert.Equal(["radio", "darstellung"], [radio.GetAttribute("type"), radio.GetAttribute("name")]));
        Assert.Equal(["system"], radios.Where(radio => radio.HasAttribute("checked")).Select(radio => radio.GetAttribute("value")));
        var labels = radios.Select(radio => Assert.Single(group.QuerySelectorAll($"label[for='{radio.Id}']"))).ToArray();
        Assert.Equal(["System", "Hell", "Dunkel"], labels.Select(Html.Text));
        Assert.Equal(["#i-bildschirm", "#i-sonne", "#i-mond"], labels.Select(label => Assert.Single(Icons(label))));

        var button = bar.Children[2];
        Assert.Equal(["theme-cycle"], button.ClassList);
        Assert.Equal(["button", "system"], [button.GetAttribute("type"), button.GetAttribute("data-value")]);
        Assert.True(button.HasAttribute("hidden"), "Der Knopf ist ohne JavaScript sichtbar.");
        Assert.Equal(["#i-bildschirm", "#i-sonne", "#i-mond"], Icons(button));
        var names = button.QuerySelectorAll(".theme-name").ToArray();
        Assert.Equal(["Darstellung: System", "Darstellung: Hell", "Darstellung: Dunkel"], names.Select(Html.Text));
        Assert.Equal(["theme-name-system", "theme-name-light", "theme-name-dark"], names.Select(name => name.ClassList.Last()));

        var live = bar.Children[3];
        Assert.Equal(["visually-hidden", "theme-status"], live.ClassList);
        Assert.Equal("status", live.GetAttribute("role"));
        Assert.Empty(live.TextContent);
    }

    /// <summary>
    /// Die eigenen Symbole stehen am Anfang jeder Seite, für Screenreader verborgen (Spec 002, Task 2.3). Jedes Symbol, das
    /// die Seite einbindet, steht dort, und jedes Symbol ist dekorativ.
    /// </summary>
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/fragebogen", HttpStatusCode.OK)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound)]
    public async Task Every_page_starts_with_the_icons_it_uses(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);
        var body = page.Body;
        Assert.NotNull(body);

        var sprite = body.FirstElementChild;
        Assert.NotNull(sprite);
        Assert.Equal(["svg", "true"], [sprite.LocalName, sprite.GetAttribute("aria-hidden")]);
        Assert.Equal(["icon-sprite"], sprite.ClassList);
        var symbols = sprite.QuerySelectorAll("symbol").Select(symbol => $"#{symbol.Id}").ToArray();
        Assert.Equal(
            [
                "#i-info", "#i-warnung", "#i-fehler", "#i-frage", "#i-haekchen", "#i-blitz", "#i-gluehbirne", "#i-pfeil", "#i-chevron",
                "#i-drucker", "#i-bildschirm", "#i-sonne", "#i-mond", "#i-kreuz", "#i-extern",
            ],
            symbols);

        var icons = body.QuerySelectorAll("svg.icon").ToArray();
        Assert.NotEmpty(icons);
        Assert.All(icons, icon => Assert.Equal(["true", "false"], [icon.GetAttribute("aria-hidden"), icon.GetAttribute("focusable")]));
        Assert.All(Icons(body), href => Assert.Contains(href, symbols));
    }

    /// <summary>
    /// theme.js ist das erste Skript im <c>head</c>, blockierend, also ohne <c>async</c>, <c>defer</c> oder <c>type</c>: So
    /// steht die Darstellung fest, bevor der Browser zeichnet (Spec 002, AK-2.4). Es steht vor jedem Link, auch vor den
    /// Preloads des Fragebogens; hinter ihnen wartet es, und WebAssembly startet später (Task 2.3, gemessen). Der Server
    /// liefert die Datei aus dem Repo als JavaScript.
    /// </summary>
    [Theory]
    [InlineData("/", false)]
    [InlineData("/fragebogen", true)]
    public async Task Theme_script_comes_first_in_the_head_before_preloads_and_style_sheets(string path, bool preloads)
    {
        var page = await Html.GetAsync(app.Factory, path);

        Assert.Equal(preloads, page.Head!.QuerySelectorAll("link[rel='preload']").Length > 0);
        var first = page.Head.QuerySelectorAll("script, link").First();
        Assert.Equal("SCRIPT", first.TagName);
        Assert.Equal(["src"], first.Attributes.Select(attribute => attribute.Name));
        var source = first.GetAttribute("src") ?? string.Empty;
        Assert.Matches(Asset("theme", "js"), source);
        Assert.Single(page.QuerySelectorAll("script"), script => Asset("theme", "js").IsMatch(script.GetAttribute("src") ?? string.Empty));

        using var client = app.Factory.CreateClient();
        using var response = await client.GetAsync($"/{source}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/javascript", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(
            await File.ReadAllTextAsync(RepositoryLayout.PathOf("src/TaxBear.Web/wwwroot/theme.js"), TestContext.Current.CancellationToken),
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// help.js öffnet und schliesst die Hilfe im Fragebogen (Spec 002, Task 2.5; Entscheidungsprotokoll vom 2026-12-18),
    /// evaluation.js ergänzt die Karten und die Übersicht der Auswertung (Task 2.6; Entscheidungsprotokoll vom 2026-12-20).
    /// Beide stehen auf jeder Seite als letzte Skripte, nach blazor.web.js und mit <c>async</c>: So halten sie weder das
    /// Zeichnen noch DOMContentLoaded auf, wirken auch nach Seitenwechseln mit Enhanced Navigation, und kein Request hängt
    /// vom Fortschritt im Fragebogen ab. Der Server liefert die Dateien aus dem Repo als JavaScript.
    /// </summary>
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/fragebogen", HttpStatusCode.OK)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound)]
    public async Task Help_and_evaluation_scripts_come_last_after_blazor_with_async(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        var scripts = page.QuerySelectorAll("script").ToArray();
        Assert.Matches(Asset("_framework/blazor.web", "js"), scripts[^3].GetAttribute("src") ?? string.Empty);
        using var client = app.Factory.CreateClient();
        foreach (var (script, name) in new[] { (scripts[^2], "help"), (scripts[^1], "evaluation") })
        {
            Assert.Equal(page.Body, script.ParentElement);
            Assert.Equal(["src", "async"], script.Attributes.Select(attribute => attribute.Name));
            var source = script.GetAttribute("src") ?? string.Empty;
            Assert.Matches(Asset(name, "js"), source);
            Assert.Single(scripts, other => Asset(name, "js").IsMatch(other.GetAttribute("src") ?? string.Empty));

            using var response = await client.GetAsync($"/{source}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/javascript", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(
                await File.ReadAllTextAsync(RepositoryLayout.PathOf($"src/TaxBear.Web/wwwroot/{name}.js"), TestContext.Current.CancellationToken),
                await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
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

    /// <summary>
    /// Seite nicht gefunden wie im Entwurf (Spec 002, Task 2.4): in der Hülle <c>error-page</c> Bearys Kopf auf runder
    /// Fläche, dekorativ, dann Titel, Text und der Link zur Startseite als Knopf.
    /// </summary>
    [Fact]
    public async Task Not_found_page_has_its_texts_from_the_resources()
    {
        var page = await Html.GetAsync(app.Factory, "/gibt-es-nicht", HttpStatusCode.NotFound);
        var main = Html.MainOf(page);

        Assert.Equal("Seite nicht gefunden – TaxBear", page.Title);
        var wrapper = Assert.Single(main.Children);
        Assert.Equal(["DIV", "error-page"], [wrapper.TagName, wrapper.ClassName]);
        Assert.Equal(["SPAN", "H1", "P", "P"], wrapper.Children.Select(child => child.TagName));
        Assert.Equal("beary-disc", wrapper.Children[0].ClassName);
        var beary = Assert.Single(wrapper.Children[0].Children);
        Assert.Equal(["IMG", string.Empty], [beary.TagName, beary.GetAttribute("alt")]);
        Assert.Equal(["120", "120"], [beary.GetAttribute("width"), beary.GetAttribute("height")]);
        Assert.Matches(Asset("beary-head"), beary.GetAttribute("src") ?? string.Empty);
        Assert.Equal("Seite nicht gefunden", Html.Text(Assert.Single(main.QuerySelectorAll("h1"))));
        Assert.Equal(["Diese Seite gibt es nicht.", "Zur Startseite"], main.QuerySelectorAll("p").Select(Html.Text));
        var home = Assert.Single(main.QuerySelectorAll("a"));
        Assert.Equal("/", home.GetAttribute("href"));
        Assert.Equal(["button", "button-secondary"], home.ClassList);
    }

    /// <summary>Fehlerseite wie im Entwurf (Spec 002, Task 2.4): in der Hülle <c>error-page</c>, die Fehler-ID für sich.</summary>
    [Fact]
    public async Task Error_page_has_its_texts_from_the_resources_and_the_request_id()
    {
        var page = await Html.GetAsync(app.Factory, "/Error");
        var main = Html.MainOf(page);

        Assert.Equal("Fehler – TaxBear", page.Title);
        var wrapper = Assert.Single(main.Children);
        Assert.Equal(["DIV", "error-page"], [wrapper.TagName, wrapper.ClassName]);
        Assert.Equal(["H1", "P", "P"], wrapper.Children.Select(child => child.TagName));
        Assert.Equal("Etwas ist schiefgelaufen", Html.Text(Assert.Single(main.QuerySelectorAll("h1"))));
        var paragraphs = main.QuerySelectorAll("p");
        Assert.Equal(2, paragraphs.Length);
        Assert.Equal("Bitte versuche es später noch einmal.", Html.Text(paragraphs[0]));
        Assert.Equal(["error-id"], paragraphs[1].ClassList);
        var id = Html.Text(Assert.Single(paragraphs[1].QuerySelectorAll("code")));
        Assert.NotEmpty(id);
        Assert.Equal($"Fehler-ID: {id}", Html.Text(paragraphs[1]));
    }

    /// <summary>
    /// Die Meldung bei unerwarteten Fehlern; blazor.web.js zeigt sie mit <c>display: block</c> an und bindet «Neu laden» und
    /// Schliessen. Das Aussehen aus dem Entwurf trägt deshalb die innere Hülle <c>app-error</c>; der Knopf zum Schliessen
    /// zeigt das Symbol Kreuz und heisst für Screenreader «Meldung schliessen». Als Alert liest ein Screenreader die
    /// Meldung vor, sobald sie erscheint (Spec 002, Task 2.4; Entscheidungsprotokoll).
    /// </summary>
    [Fact]
    public async Task Error_banner_has_its_texts_from_the_resources()
    {
        var page = await Html.GetAsync(app.Factory, "/");

        var banner = page.GetElementById("blazor-error-ui");
        Assert.NotNull(banner);
        Assert.Null(banner.GetAttribute("class"));
        Assert.Equal("alert", banner.GetAttribute("role"));
        var inner = Assert.Single(banner.Children);
        Assert.Equal(["DIV", "app-error"], [inner.TagName, inner.ClassName]);
        Assert.Equal(["SPAN", "A", "BUTTON"], inner.Children.Select(child => child.TagName));
        Assert.Equal("Ein unerwarteter Fehler ist aufgetreten.", Html.Text(inner.Children[0]));
        var reload = Assert.Single(banner.QuerySelectorAll("a.reload"));
        Assert.Equal("Neu laden", Html.Text(reload));
        var dismiss = Assert.Single(banner.QuerySelectorAll("button.dismiss"));
        Assert.Equal("button", dismiss.GetAttribute("type"));
        Assert.Equal("Meldung schliessen", dismiss.GetAttribute("aria-label"));
        Assert.Equal(string.Empty, Html.Text(dismiss));
        Assert.Equal(["#i-kreuz"], Icons(dismiss));
    }

    /// <summary>
    /// Alles Aussehen steht in app.css (CLAUDE.md, «Code-Konventionen»): Jede Seite lädt app.css als einziges Stylesheet,
    /// und keine Komponente hat eigenes CSS, also gibt es kein Bündel <c>TaxBear.Web.styles.css</c> (Spec 002, Task 2.4).
    /// </summary>
    [Theory]
    [InlineData("/")]
    [InlineData("/fragebogen")]
    public async Task Pages_load_app_css_as_their_only_style_sheet(string path)
    {
        var page = await Html.GetAsync(app.Factory, path);

        var sheet = Assert.Single(page.Head!.QuerySelectorAll("link[rel='stylesheet']"));
        Assert.Matches(Asset("app", "css"), sheet.GetAttribute("href") ?? string.Empty);
        Assert.Empty(SourceTree.Files("*.razor.css"));
    }

    /// <summary>Der Name einer Datei aus wwwroot, wie <c>@Assets</c> ihn ausgibt: mit oder ohne Fingerabdruck.</summary>
    private static Regex Asset(string name, string extension = "svg") =>
        new($@"^{Regex.Escape(name)}(\.[a-z0-9]+)?\.{Regex.Escape(extension)}$", RegexOptions.None, TimeSpan.FromSeconds(1));

    /// <summary>Die Symbole, die ein Element mit <c>&lt;use&gt;</c> einbindet, in ihrer Reihenfolge.</summary>
    private static string?[] Icons(IElement element) => [.. element.QuerySelectorAll("use").Select(use => use.GetAttribute("href"))];
}
