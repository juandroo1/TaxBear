using System.Text.Json.Nodes;

using TaxBear.Tests.Shared;

namespace TaxBear.E2E;

/// <summary>Bedienung des Fragebogens und der Startseite in den Tests.</summary>
internal static class Questionnaire
{
    /// <summary>Das Steuerjahr, mit dem die Tests den Fragebogen durchgehen; es hat Vorrang (spec.md).</summary>
    public const int TaxYear = 2026;

    /// <summary>Der Schlüssel, unter dem der Client die Antworten im sessionStorage bzw. localStorage ablegt.</summary>
    public const string StorageKey = "taxbear.fragebogen";

    /// <summary>Die Nachricht für die Nutzungszahlen nach dem ersten «Weiter» (Task 5.3).</summary>
    public const string Started = """{"event":"started"}""";

    /// <summary>Die Nachricht für die Nutzungszahlen beim ersten Erreichen der Auswertung oder des Endes (Task 5.3).</summary>
    public const string Completed = """{"event":"completed"}""";

    public static ILocator Weiter(IPage page) => Button(page, "Weiter");

    public static ILocator Zurueck(IPage page) => Button(page, "Zurück");

    public static ILocator Button(IPage page, string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    /// <summary>Die Überschrift der Startseite (Task 5.4; Entscheidungsprotokoll vom 2026-12-15).</summary>
    public const string StartPageTitle = "Welche Steuerabzüge kommen für dich in Frage?";

    public static ILocator StartPageHeading(IPage page) =>
        page.GetByRole(AriaRole.Heading, new() { Name = StartPageTitle, Exact = true, Level = 1 });

    public static ILocator Link(IPage page, string name) => page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true });

    /// <summary>Die Überschrift einer Karte.</summary>
    public static ILocator Card(IPage page, string title) =>
        page.GetByRole(AriaRole.Heading, new() { Name = title, Exact = true, Level = 2 });

    /// <summary>
    /// Wählt bei mehreren angebotenen Steuerjahren 2026 und geht weiter; danach steht die erste Karte aus questions.yaml
    /// da. Der Klick wartet, bis die Seite interaktiv ist.
    /// </summary>
    public static Task StartAsync(IPage page, StackFixture stack) => StartAsync(page, stack.OfferedTaxYears);

    /// <summary>Wie oben, mit den Steuerjahren, die der Browser sieht, z. B. mit einem eingespielten zweiten (SecondTaxYear).</summary>
    public static async Task StartAsync(IPage page, IReadOnlyList<int> taxYears)
    {
        if (taxYears.Count > 1)
        {
            await Expect(Card(page, "Steuerjahr")).ToBeVisibleAsync();
            await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
            await Weiter(page).ClickAsync();
        }

        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Der Stand nach dem Referenzfall, wie ihn der Client in den sessionStorage schreibt; EvaluationPageTests in
    /// TaxBear.Web.Tests hält die Datei aktuell.
    /// </summary>
    public const string ReferenceStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026.json";

    /// <summary>Öffnet die Auswertung des Referenzfalls aus dem gespeicherten Stand, ohne den Fragebogen durchzugehen.</summary>
    public static async Task OpenReferenceEvaluationAsync(IPage page)
    {
        await page.GotoAsync("/");
        await page.EvaluateAsync(
            "state => sessionStorage.setItem('taxbear.fragebogen', state)",
            await File.ReadAllTextAsync(RepositoryLayout.PathOf(ReferenceStatePath), TestContext.Current.CancellationToken));

        await Link(page, "Zum Fragebogen").ClickAsync();

        await Expect(Card(page, "Deine Auswertung")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Öffnet eine Karte des Referenzfalls aus dem gespeicherten Stand, z. B. die Themenwahl mit «themen@person:1», ohne den
    /// Fragebogen bis dahin durchzugehen.
    /// </summary>
    public static async Task OpenReferenceCardAsync(IPage page, string position, string title)
    {
        var state = JsonNode.Parse(await File.ReadAllTextAsync(RepositoryLayout.PathOf(ReferenceStatePath), TestContext.Current.CancellationToken))!;
        state["position"] = position;
        await page.GotoAsync("/");
        await page.EvaluateAsync("state => sessionStorage.setItem('taxbear.fragebogen', state)", state.ToJsonString());

        await Link(page, "Zum Fragebogen").ClickAsync();

        await Expect(Card(page, title)).ToBeVisibleAsync();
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
    /// Die Drehbücher und der gespeicherte Stand stammen aus dem Katalog mit Entwürfen und Unverifiziertem; ohne
    /// <c>TAXBEAR_SHOW_UNVERIFIED=true</c> zeigt der Stack andere Abzüge.
    /// </summary>
    public static void RequireDrafts(StackFixture stack) =>
        Assert.True(
            stack.IncludesUnverified,
            "Die Drehbücher stammen aus dem Katalog mit Entwürfen; der Stack braucht TAXBEAR_SHOW_UNVERIFIED=true (README, «E2E-Tests»).");

    /// <summary>
    /// Ein Skript für <c>AddInitScriptAsync</c>: Der Browser blockiert die Website-Daten, sessionStorage und localStorage
    /// werfen beim Zugriff.
    /// </summary>
    public const string NoStorageScript =
        "for (const name of ['sessionStorage', 'localStorage']) { Object.defineProperty(window, name, { configurable: true, "
        + "get() { throw new DOMException('Access is denied for this document.', 'SecurityError'); } }); }";

    /// <summary>Das Kästchen «Fortschritt auf diesem Gerät speichern».</summary>
    public static ILocator SaveBox(IPage page) => page.Locator("#fortschritt-speichern");

    /// <summary>Der Eintrag des Fragebogens im sessionStorage oder localStorage; <c>null</c> ohne Eintrag.</summary>
    public static Task<string?> StoredAsync(IPage page, string storage) =>
        page.EvaluateAsync<string?>($"key => {storage}.getItem(key)", StorageKey);

    /// <summary>
    /// Die Requests, die der Fragebogen an die API schickt: der Index und die Kataloge aller angebotenen Steuerjahre, je
    /// einmal und unabhängig von den Antworten (CLAUDE.md, Datenschutz).
    /// </summary>
    public static IReadOnlyList<string> CatalogRequests(StackFixture stack) => CatalogRequests(stack.OfferedTaxYears);

    /// <summary>Wie oben, mit den Steuerjahren, die der Browser sieht.</summary>
    public static IReadOnlyList<string> CatalogRequests(IReadOnlyList<int> taxYears) =>
        [.. new[] { "/api/catalog" }.Concat(taxYears.Select(year => $"/api/catalog/{year}")).Order(StringComparer.Ordinal)];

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

    /// <summary>Wie oben, bis das Element des Locators den Fokus hat, z. B. ein Knopf, dessen Text aus mehreren Teilen besteht.</summary>
    public static async Task TabToAsync(IPage page, ILocator target, int maxTabs = 40, bool backwards = false)
    {
        for (var tab = 0; tab < maxTabs; tab++)
        {
            await page.Keyboard.PressAsync(backwards ? "Shift+Tab" : "Tab");
            if (await target.EvaluateAsync<bool>("element => element === document.activeElement"))
            {
                return;
            }
        }

        Assert.Fail($"«{await target.TextContentAsync()}» ist mit Tab nicht erreichbar.");
    }

    public static async Task AssertNoHorizontalScrollingAsync(IPage page) =>
        Assert.True(
            await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"),
            "Die Seite scrollt auf 390 px horizontal.");

    private static Task<string> FocusedAsync(IPage page) =>
        page.EvaluateAsync<string>(
            "() => { const e = document.activeElement; return e?.tagName === 'INPUT' ? e.id : (e?.textContent?.trim() ?? ''); }");
}
