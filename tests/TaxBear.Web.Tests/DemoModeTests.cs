using System.Net;

using TaxBear.Web.Tests.Content;

namespace TaxBear.Web.Tests;

/// <summary>
/// Demo-Modus mit dem Entwurf 2099 (Spec 002, Task 1.1): Die Kopfzeile jeder Seite nennt den Hinweis, auch im Fragebogen und
/// auf den Fehlerseiten, sonst steht er nirgends (AK-1.2).
/// </summary>
public sealed class DemoModeTests(DraftCatalogApp app) : IClassFixture<DraftCatalogApp>
{
    internal const string DemoNotice = "Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.";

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


    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Every_page_shows_the_notice_in_the_header_and_nowhere_else(string path, HttpStatusCode status)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        var notice = Assert.Single(page.QuerySelectorAll(".notice-demo"));
        Assert.Equal("P", notice.TagName);
        Assert.Equal(["notice", "notice-demo"], notice.ClassList);
        Assert.Same(Assert.Single(page.QuerySelectorAll("header")), notice.ParentElement);
        Assert.Equal(DemoNotice, Html.Text(notice));
    }
}

/// <summary>
/// Ohne Demo-Modus gilt Spec 001 unverändert (Spec 002, AK-1.5), hier mit dem veröffentlichten Katalog 2099: kein Hinweis.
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
}
