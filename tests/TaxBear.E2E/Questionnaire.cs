namespace TaxBear.E2E;

/// <summary>Bedienung des Fragebogens und der Startseite in den Tests.</summary>
internal static class Questionnaire
{
    /// <summary>Das Steuerjahr, mit dem die Tests den Fragebogen durchgehen; es hat Vorrang (spec.md).</summary>
    public const int TaxYear = 2026;

    public static ILocator Weiter(IPage page) => Button(page, "Weiter");

    public static ILocator Zurueck(IPage page) => Button(page, "Zurück");

    public static ILocator Button(IPage page, string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    public static ILocator StartPageHeading(IPage page) =>
        page.GetByRole(AriaRole.Heading, new() { Name = "TaxBear", Exact = true });

    public static ILocator Link(IPage page, string name) => page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true });

    /// <summary>Die Überschrift einer Karte.</summary>
    public static ILocator Card(IPage page, string title) =>
        page.GetByRole(AriaRole.Heading, new() { Name = title, Exact = true, Level = 2 });

    /// <summary>
    /// Wählt bei mehreren angebotenen Steuerjahren 2026 und geht weiter; danach steht die erste Karte aus questions.yaml
    /// da. Der Klick wartet, bis die Seite interaktiv ist.
    /// </summary>
    public static async Task StartAsync(IPage page, StackFixture stack)
    {
        if (stack.OfferedTaxYears.Count > 1)
        {
            await Expect(Card(page, "Steuerjahr")).ToBeVisibleAsync();
            await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
            await Weiter(page).ClickAsync();
        }

        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
    }

    /// <summary>Beantwortet die Karte «Steuerpflicht» (Wohnsitz in Bern, ganzes Jahr, keine Quellensteuer) und geht weiter.</summary>
    public static async Task AnswerSteuerpflichtAsync(IPage page)
    {
        await page.Locator("#q-wohnsitz-household-true").CheckAsync();
        await page.Locator("#q-ganzes-jahr-household-true").CheckAsync();
        await page.Locator("#q-quellensteuer-household-false").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(Card(page, "Haushalt")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Die Requests, die der Fragebogen an die API schickt: der Index und die Kataloge aller angebotenen Steuerjahre, je
    /// einmal und unabhängig von den Antworten (CLAUDE.md, Datenschutz).
    /// </summary>
    public static IReadOnlyList<string> CatalogRequests(StackFixture stack) =>
        [.. new[] { "/api/catalog" }.Concat(stack.OfferedTaxYears.Select(year => $"/api/catalog/{year}")).Order(StringComparer.Ordinal)];

    /// <summary>
    /// Drückt Tab (mit <paramref name="backwards"/> Umschalt+Tab), bis das Element mit dem Text (bei Eingabefeldern: mit der
    /// ID) den Fokus hat.
    /// </summary>
    public static async Task TabToAsync(IPage page, string target, int maxTabs = 40, bool backwards = false)
    {
        for (var tab = 0; tab < maxTabs; tab++)
        {
            await page.Keyboard.PressAsync(backwards ? "Shift+Tab" : "Tab");
            if (await FocusedAsync(page) == target)
            {
                return;
            }
        }

        Assert.Fail($"«{target}» ist mit Tab nicht erreichbar.");
    }

    public static async Task AssertNoHorizontalScrollingAsync(IPage page) =>
        Assert.True(
            await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"),
            "Die Seite scrollt auf 390 px horizontal.");

    private static Task<string> FocusedAsync(IPage page) =>
        page.EvaluateAsync<string>(
            "() => { const e = document.activeElement; return e?.tagName === 'INPUT' ? e.id : (e?.textContent?.trim() ?? ''); }");
}
