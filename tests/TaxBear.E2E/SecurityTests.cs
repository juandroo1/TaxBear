using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// CSP im echten Browser, Security-Header des Containers, nur der eigene Origin, keine SignalR-Verbindung und keine
/// Requests, die von Antworten abhängen (plan.md, Abschnitt 6; spec.md, Abschnitt 6; AK-2.8, AK-7.2, AK-8.1).
/// </summary>
public sealed class SecurityTests(StackFixture stack)
{
    [Fact]
    public async Task Csp_blocks_nothing_and_the_browser_contacts_only_the_own_origin()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);

        var response = await page.GotoAsync("/");

        Assert.NotNull(response);
        var headers = await response.AllHeadersAsync();
        Assert.StartsWith("default-src 'self'", headers["content-security-policy"], StringComparison.Ordinal);
        Assert.Equal("nosniff", headers["x-content-type-options"]);
        Assert.Equal("DENY", headers["x-frame-options"]);
        Assert.DoesNotContain("server", headers.Keys);

        // Startseite → Fragebogen (WebAssembly startet, lädt die Kataloge) → erste Karte beantworten → Startseite → Seite, die es nicht gibt
        await Link(page, "Zum Fragebogen").ClickAsync();
        await StartAsync(page, stack);
        await AnswerSteuerpflichtAsync(page);
        await Link(page, "Zur Startseite").ClickAsync();
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await page.GotoAsync("/gibt-es-nicht");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Seite nicht gefunden" })).ToBeVisibleAsync();

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Empty(observer.WebSocketUrls);
        Assert.NotEmpty(observer.RequestUrls);
        Assert.All(observer.RequestUrls, url =>
            Assert.True(
                url.StartsWith("data:", StringComparison.Ordinal) || new Uri(url).GetLeftPart(UriPartial.Authority) == stack.Origin,
                $"Request an fremden Origin: {url}"));

        // An die API gehen nur der Index und die Kataloge aller angebotenen Steuerjahre, je einmal (CLAUDE.md, Datenschutz).
        var api = observer.RequestUrls
            .Where(url => !url.StartsWith("data:", StringComparison.Ordinal))
            .Select(url => new Uri(url).PathAndQuery)
            .Where(path => path.StartsWith("/api/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
        Assert.Equal(new[] { "/api/catalog" }.Concat(stack.OfferedTaxYears.Select(year => $"/api/catalog/{year}")).Order(StringComparer.Ordinal), api);
    }
}
