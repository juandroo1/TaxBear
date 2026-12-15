using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Startseite, «So funktioniert TaxBear», Datenschutz und Impressum im Browser (Task 5.1; AK-1.1 bis AK-1.3, AK-7.1,
/// AK-7.2): über die Fussleiste mit der Tastatur auf 390 px erreichbar, ohne horizontales Scrollen und CSP-Verstösse, nur
/// der eigene Origin, nur das Antiforgery-Cookie. Der Fragebogen behält seine Antworten über einen Besuch dieser Seiten.
/// </summary>
public sealed class ContentPagesTests(StackFixture stack)
{
    [Fact]
    public async Task Footer_reaches_every_content_page_with_the_keyboard_at_390_px()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await AssertNoHorizontalScrollingAsync(page);
        await Expect(page.Locator("main p.notice a[href='/datenschutz']")).ToHaveTextAsync("Datenschutz");

        // Vorwärts durch die Fussleiste, zurück zur Startseite rückwärts.
        await OpenFromFooterAsync(page, "So funktioniert TaxBear", "So funktioniert TaxBear");
        await Expect(page.Locator("section.year-data")).ToHaveCountAsync(stack.OfferedTaxYears.Count);
        await OpenFromFooterAsync(page, "Datenschutz", "Datenschutz");
        await Expect(page.Locator("main")).ToContainTextAsync("sessionStorage");
        await OpenFromFooterAsync(page, "Impressum", "Impressum");
        await OpenFromFooterAsync(page, "Startseite", StartPageTitle, backwards: true);

        // «Quellen» lässt sich mit der Tastatur öffnen; die Links öffnen einen neuen Tab.
        await OpenFromFooterAsync(page, "So funktioniert TaxBear", "So funktioniert TaxBear");
        var sources = page.Locator("details.year-sources").First;
        await TabToAsync(page, await sources.Locator("summary").InnerTextAsync(), maxTabs: 60, backwards: true);
        await page.Keyboard.PressAsync("Enter");
        await Expect(sources).ToHaveAttributeAsync("open", string.Empty);
        await Expect(sources.Locator("ul.source-list a").First).ToHaveAttributeAsync("target", "_blank");
        await AssertNoHorizontalScrollingAsync(page);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Empty(observer.WebSocketUrls);
        Assert.All(observer.RequestUrls, url =>
            Assert.True(
                url.StartsWith("data:", StringComparison.Ordinal) || new Uri(url).GetLeftPart(UriPartial.Authority) == stack.Origin,
                $"Request an fremden Origin: {url}"));

        // Die Inhaltsseiten sind statisch: Sie fragen die Katalog-API nicht an.
        Assert.Empty(observer.ApiPaths);

        // AK-7.2: nur das technisch notwendige Antiforgery-Cookie.
        var cookie = Assert.Single(await context.CookiesAsync());
        Assert.StartsWith(".AspNetCore.Antiforgery.", cookie.Name, StringComparison.Ordinal);
    }

    /// <summary>
    /// Vom Fragebogen über die Fussleiste zu «Datenschutz» und mit «Zurück» des Browsers wieder zurück: Karte und Antworten
    /// bleiben (AK-2.6; Enhanced Navigation, plan.md, Abschnitt 1).
    /// </summary>
    [Fact]
    public async Task Answers_stay_when_the_questionnaire_visits_a_content_page()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await AnswerSteuerpflichtAsync(page);

        await Footer(page).GetByRole(AriaRole.Link, new() { Name = "Datenschutz", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Datenschutz", Exact = true, Level = 1 })).ToBeVisibleAsync();

        await page.GoBackAsync();
        await Expect(Card(page, "Haushalt")).ToBeVisibleAsync();
        await Zurueck(page).ClickAsync();
        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
        await Expect(page.Locator("#q-wohnsitz-household-true")).ToBeCheckedAsync();
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();
    }

    /// <summary>
    /// Die Kopfzeile mit Bearys Kopf steht auf jeder Seite, auch im Fragebogen; ihr Link «TaxBear» ist mit der Tastatur
    /// erreichbar und führt zur Startseite mit dem ganzen Beary (Task 5.4; Entscheidungsprotokoll vom 2026-12-15). Nach dem
    /// Laden liegt der Fokus auf der Überschrift (FocusOnNavigate), im Fragebogen auf der Karte; die Kopfzeile liegt davor.
    /// Die Bilder laden unter der CSP, die Seiten scrollen auf 390 px nicht horizontal.
    /// </summary>
    [Fact]
    public async Task Header_leads_to_the_start_page_with_the_keyboard_at_390_px()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);

        foreach (var path in new[] { "/impressum", "/fragebogen", "/gibt-es-nicht" })
        {
            await page.GotoAsync(path);
            if (path == "/fragebogen")
            {
                await StartAsync(page, stack);
            }

            var beary = page.Locator("header.site-header img");
            await Expect(beary).ToHaveAttributeAsync("alt", string.Empty);
            await AssertLoadedAsync(beary, $"Bearys Kopf auf {path}");
            await AssertNoHorizontalScrollingAsync(page);

            await TabToAsync(page, "TaxBear", backwards: true);
            await Expect(page.Locator("header.site-header").GetByRole(AriaRole.Link, new() { Name = "TaxBear", Exact = true })).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Expect(StartPageHeading(page)).ToBeVisibleAsync();
            var hero = page.Locator("main .hero img");
            await Expect(hero).ToHaveAttributeAsync("alt", string.Empty);
            await AssertLoadedAsync(hero, "Beary auf der Startseite");
            await AssertNoHorizontalScrollingAsync(page);
        }

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>Wartet, bis der Browser das Bild fertig geladen hat; ein Fehler beim Laden lässt es ohne Breite.</summary>
    private static async Task AssertLoadedAsync(ILocator image, string what)
    {
        await Expect(image).ToHaveJSPropertyAsync("complete", true);
        Assert.True(await image.EvaluateAsync<bool>("image => image.naturalWidth > 0"), $"{what} lädt nicht.");
    }

    private static ILocator Footer(IPage page) => page.Locator("footer.site-footer");

    /// <summary>Geht mit Tab zum Link in der Fussleiste, öffnet ihn mit Enter und prüft Überschrift und aktuellen Link.</summary>
    private static async Task OpenFromFooterAsync(IPage page, string link, string heading, bool backwards = false)
    {
        for (var tab = 0; ; tab++)
        {
            Assert.True(tab < 80, $"«{link}» in der Fussleiste ist mit Tab nicht erreichbar.");
            await page.Keyboard.PressAsync(backwards ? "Shift+Tab" : "Tab");
            if (await page.EvaluateAsync<bool>(
                "name => { const e = document.activeElement; return !!e && !!e.closest('footer') && e.textContent.trim() === name; }",
                link))
            {
                break;
            }
        }

        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = heading, Exact = true, Level = 1 })).ToBeVisibleAsync();
        await Expect(Footer(page).GetByRole(AriaRole.Link, new() { Name = link, Exact = true })).ToHaveAttributeAsync("aria-current", "page");
        await AssertNoHorizontalScrollingAsync(page);
    }
}
