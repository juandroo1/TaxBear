using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Zustand des Fragebogens: übersteht statische Seiten und Reloads und gilt pro Tab
/// (AK-2.6; plan.md, Abschnitt 1, «Render-Modi, Zustand und Requests»).
/// </summary>
public sealed class StateTests(StackFixture stack)
{
    [Fact]
    public async Task Step_survives_a_static_page_and_a_reload_but_a_new_tab_starts_fresh()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await GoToStepAsync(page, 3);

        await Link(page, "Zur Startseite").ClickAsync();
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await Link(page, "Zum Fragebogen").ClickAsync();
        await ExpectStepAsync(page, 3);

        await page.ReloadAsync();
        await ExpectStepAsync(page, 3);

        var newTab = await context.NewPageAsync();
        await newTab.GotoAsync("/fragebogen");
        await ExpectStepAsync(newTab, 1);
    }

    [Fact]
    public async Task WebAssembly_keeps_running_while_a_static_page_is_shown()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await GoToStepAsync(page, 3);
        await page.EvaluateAsync("() => { window.taxbearProbe = 'gleiches Dokument'; }");

        await Link(page, "Zur Startseite").ClickAsync();
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        // Ein anderer Wert im sessionStorage: Zeigt der Fragebogen danach Schritt 3, kam der Zustand aus dem
        // Arbeitsspeicher der weiterlaufenden WebAssembly-Laufzeit.
        await page.EvaluateAsync("() => sessionStorage.setItem('taxbear.fragebogen', '{\"step\":7}')");
        await Link(page, "Zum Fragebogen").ClickAsync();

        await ExpectStepAsync(page, 3);
        Assert.Equal("gleiches Dokument", await page.EvaluateAsync<string>("() => window.taxbearProbe"));
    }
}
