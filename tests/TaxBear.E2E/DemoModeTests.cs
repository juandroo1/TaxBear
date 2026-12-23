using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Demo-Modus im Browser (Spec 002, Task 1.1): Jede Seite zeigt oben in der Kopfzeile den Hinweis, auch der Fragebogen,
/// wenn WebAssembly ihn übernommen hat, und die Fehlerseiten (AK-1.2); jede Seite trägt <c>X-Robots-Tag</c> (AK-1.4). Den
/// Vermerk «Nicht geprüft» auf Ergebnis- und Tippkarten prüfen EvaluationViewTests und ChecklistViewTests, den Hinweis in der gedruckten
/// Checkliste EvaluationTests.
/// </summary>
public sealed class DemoModeTests(StackFixture stack)
{
    internal const string Notice = "Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.";

    [Fact]
    public async Task Every_page_shows_the_notice_at_the_top_and_keeps_search_engines_away()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);

        foreach (var (path, status) in new[]
        {
            ("/", 200), ("/so-funktioniert-taxbear", 200), ("/datenschutz", 200), ("/impressum", 200), ("/fragebogen", 200),
            ("/gibt-es-nicht", 404), ("/Error", 200),
        })
        {
            var response = await page.GotoAsync(path);

            Assert.NotNull(response);
            Assert.Equal(status, response.Status);
            Assert.Equal("noindex, nofollow", (await response.AllHeadersAsync()).GetValueOrDefault("x-robots-tag"));
            await ExpectNoticeAsync(page);
        }

        // Im Fragebogen bleibt der Hinweis, wenn WebAssembly die Seite übernimmt.
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await ExpectNoticeAsync(page);
        await AnswerSteuerpflichtAsync(page);
        await ExpectNoticeAsync(page);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    // Genau ein Hinweis, in der Kopfzeile und beim Laden im sichtbaren Bereich.
    private static async Task ExpectNoticeAsync(IPage page)
    {
        await Expect(page.Locator(".notice-demo")).ToHaveCountAsync(1);
        var notice = page.Locator("header.site-header > p.notice-demo");
        await Expect(notice).ToHaveTextAsync(Notice);
        await Expect(notice).ToBeInViewportAsync();
    }
}
