using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Zustand des Fragebogens: übersteht statische Seiten und Reloads und gilt pro Tab
/// (AK-2.6; plan.md, Abschnitt 1, «Render-Modi, Zustand und Requests»).
/// </summary>
public sealed class StateTests(StackFixture stack)
{
    [Fact]
    public async Task Answers_survive_a_static_page_and_a_reload_but_a_new_tab_starts_fresh()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await AnswerSteuerpflichtAsync(page);

        await Link(page, "Zur Startseite").ClickAsync();
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await Link(page, "Zum Fragebogen").ClickAsync();
        await Expect(Card(page, "Haushalt")).ToBeVisibleAsync();

        await page.ReloadAsync();
        await Expect(Card(page, "Haushalt")).ToBeVisibleAsync();
        await Zurueck(page).ClickAsync();
        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
        await Expect(page.Locator("#q-wohnsitz-household-true")).ToBeCheckedAsync();
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();

        var newTab = await context.NewPageAsync();
        await newTab.GotoAsync("/fragebogen");
        await StartAsync(newTab, stack);
        await Expect(newTab.Locator("#q-wohnsitz-household-true")).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task WebAssembly_keeps_the_answers_while_a_static_page_is_shown()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await AnswerSteuerpflichtAsync(page);
        await page.EvaluateAsync("() => { window.taxbearProbe = 'gleiches Dokument'; }");

        await Link(page, "Zur Startseite").ClickAsync();
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();

        // Ein anderer gültiger Eintrag im sessionStorage: Steht der Fragebogen danach weiter auf «Haushalt», kam der
        // Zustand aus dem Arbeitsspeicher der weiterlaufenden WebAssembly-Laufzeit.
        await page.EvaluateAsync(
            "() => sessionStorage.setItem('taxbear.fragebogen', JSON.stringify({ version: 1, taxYear: 2026, "
            + "position: 'steuerpflicht@household', visited: [], answers: { persons: [{}] } }))");
        await Link(page, "Zum Fragebogen").ClickAsync();

        await Expect(Card(page, "Haushalt")).ToBeVisibleAsync();
        Assert.Equal("gleiches Dokument", await page.EvaluateAsync<string>("() => window.taxbearProbe"));
    }
}
