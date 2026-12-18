using System.Net;

using TaxBear.Web.Security;
using TaxBear.Web.Tests.Content;

namespace TaxBear.Web.Tests;

/// <summary>
/// Demo-Modus mit dem Entwurf 2099 (Spec 002, Task 1.1): Die Kopfzeile jeder Seite nennt den Hinweis, auch im Fragebogen und
/// auf den Fehlerseiten, sonst steht er nirgends (AK-1.2). Jede Antwort trägt <c>X-Robots-Tag</c>, auch die API, der
/// Healthcheck, Dateien und Fehler (AK-1.4).
/// </summary>
public sealed class DemoModeTests(DraftCatalogApp app) : IClassFixture<DraftCatalogApp>
{
    internal const string DemoNotice = "Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.";

    internal const string RobotsTag = "X-Robots-Tag";

    public static TheoryData<string, HttpStatusCode> Pages => new()
    {
        { "/", HttpStatusCode.OK },
        { "/so-funktioniert-taxbear", HttpStatusCode.OK },
        { "/datenschutz", HttpStatusCode.OK },
        { "/impressum", HttpStatusCode.OK },
        { "/fragebogen", HttpStatusCode.OK },
        { "/gibt-es-nicht", HttpStatusCode.NotFound },
        { "/Error", HttpStatusCode.OK },
    };

    /// <summary>Seiten, Fehler, API, Healthcheck und eine Datei, mit dem Status, den die App für den Katalog 2099 liefert.</summary>
    public static TheoryData<string, HttpStatusCode> Responses => new()
    {
        { "/", HttpStatusCode.OK },
        { "/fragebogen", HttpStatusCode.OK },
        { "/gibt-es-nicht", HttpStatusCode.NotFound },
        { "/Error", HttpStatusCode.OK },
        { "/api/catalog", HttpStatusCode.OK },
        { "/api/catalog/2099", HttpStatusCode.OK },
        { "/api/catalog/2098", HttpStatusCode.NotFound },
        { "/health", HttpStatusCode.OK },
        { "/app.css", HttpStatusCode.OK },
    };

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Every_page_shows_the_notice_in_the_header_and_nowhere_else(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        var notice = Assert.Single(page.QuerySelectorAll(".notice-demo"));
        Assert.Equal("P", notice.TagName);
        Assert.Equal(["notice-demo"], notice.ClassList);
        Assert.Same(Assert.Single(page.QuerySelectorAll("header")), notice.ParentElement);
        Assert.Equal(DemoNotice, Html.Text(notice));
        Assert.Equal(["svg", "SPAN"], notice.Children.Select(child => child.TagName));
        Assert.Equal(["#i-warnung"], notice.QuerySelectorAll("use").Select(use => use.GetAttribute("href")));
    }

    [Theory]
    [MemberData(nameof(Responses))]
    public async Task Every_response_carries_the_robots_tag(string path, HttpStatusCode status)
    {
        using var client = app.Factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("noindex, nofollow", SecurityHeadersTests.SingleHeader(response, RobotsTag));
        Assert.Equal(SecurityHeadersMiddleware.RobotsTag, SecurityHeadersTests.SingleHeader(response, RobotsTag));
    }
}

/// <summary>
/// Ohne Demo-Modus gilt Spec 001 unverändert (Spec 002, AK-1.5), hier mit dem veröffentlichten Katalog 2099: kein Hinweis
/// und kein <c>X-Robots-Tag</c>.
/// </summary>
public sealed class WithoutDemoModeTests(PublishedCatalogApp app) : IClassFixture<PublishedCatalogApp>
{
    [Theory]
    [MemberData(nameof(DemoModeTests.Pages), MemberType = typeof(DemoModeTests))]
    public async Task No_page_shows_the_notice(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        Assert.Single(page.QuerySelectorAll("header"));
        Assert.Empty(page.QuerySelectorAll(".notice-demo"));
        Assert.DoesNotContain(DemoModeTests.DemoNotice, page.Body!.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(DemoModeTests.Responses), MemberType = typeof(DemoModeTests))]
    public async Task No_response_carries_the_robots_tag(string path, HttpStatusCode status)
    {
        using var client = app.Factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(status, response.StatusCode);
        Assert.False(response.Headers.Contains(DemoModeTests.RobotsTag), $"{path} trägt {DemoModeTests.RobotsTag}.");
    }
}
