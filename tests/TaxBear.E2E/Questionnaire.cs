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

    /// <summary>Eine Überschrift der Ebene 2, z. B. «Deine Auswertung», «Hier endet der Fragebogen» oder die Frage eines Schritts.</summary>
    public static ILocator Card(IPage page, string title) =>
        page.GetByRole(AriaRole.Heading, new() { Name = title, Exact = true, Level = 2 });

    /// <summary>Die Stelle über der Frage, z. B. «Haushalt, Frage 1 von 4» (Spec 002, AK-4.3).</summary>
    public static ILocator StepPosition(IPage page) => page.Locator(".step-position");

    /// <summary>Die Frage des Schritts, seine Überschrift (Spec 002, AK-4.2).</summary>
    public static ILocator Question(IPage page) => page.Locator(".question-step h2");

    /// <summary>Wartet, bis der Schritt an der Stelle da ist, z. B. «Haushalt, Frage 1 von 4» oder «Steuerjahr».</summary>
    public static Task ExpectStepAsync(IPage page, string position) => Expect(StepPosition(page)).ToHaveTextAsync(position);

    /// <summary>
    /// Wählt bei mehreren angebotenen Steuerjahren 2026 und geht weiter; danach steht die erste Frage der ersten Karte aus
    /// questions.yaml da. Der Klick wartet, bis die Seite interaktiv ist.
    /// </summary>
    public static Task StartAsync(IPage page, StackFixture stack) => StartAsync(page, stack.OfferedTaxYears);

    /// <summary>
    /// Die Stelle des ersten Schritts: «Steuerjahr», wenn der Browser mehrere Steuerjahre sieht, sonst die erste Frage zur
    /// Steuerpflicht.
    /// </summary>
    public static string FirstStep(IReadOnlyList<int> taxYears) => taxYears.Count > 1 ? "Steuerjahr" : "Steuerpflicht, Frage 1 von 3";

    /// <summary>Wie oben, mit den Steuerjahren, die der Browser sieht, z. B. mit einem eingespielten zweiten (SecondTaxYear).</summary>
    public static async Task StartAsync(IPage page, IReadOnlyList<int> taxYears)
    {
        if (taxYears.Count > 1)
        {
            await ExpectStepAsync(page, "Steuerjahr");
            await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
            await Weiter(page).ClickAsync();
        }

        await ExpectStepAsync(page, "Steuerpflicht, Frage 1 von 3");
    }

    /// <summary>
    /// Der Stand nach dem Referenzfall, wie ihn der Client in den sessionStorage schreibt; EvaluationPageTests in
    /// TaxBear.Web.Tests hält die Datei aktuell.
    /// </summary>
    public const string ReferenceStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026.json";

    /// <summary>
    /// Der Stand nach «Zur Auswertung» beim Nettolohn des Referenzfalls, mit offenen Fragen (Spec 002, AK-4.4);
    /// EarlyEvaluationPageTests in TaxBear.Web.Tests hält die Datei aktuell.
    /// </summary>
    public const string EarlyStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026-nettolohn.json";

    /// <summary>Der Hinweis oben in Auswertung und Checkliste, solange Fragen offen sind (Spec 002, AK-4.4).</summary>
    public const string OpenQuestionsNotice = "Noch nicht alle Fragen beantwortet. Abzüge, die von offenen Fragen abhängen, stehen unter «Bitte prüfen».";

    /// <summary>Öffnet die Auswertung des Referenzfalls aus dem gespeicherten Stand, ohne den Fragebogen durchzugehen.</summary>
    public static Task OpenReferenceEvaluationAsync(IPage page) => OpenStoredEvaluationAsync(page, ReferenceStatePath);

    /// <summary>
    /// Öffnet die Auswertung vor dem Ende des Fragebogens aus dem Stand nach «Zur Auswertung» beim Nettolohn des
    /// Referenzfalls und wartet auf den Hinweis zu den offenen Fragen (Spec 002, AK-4.4).
    /// </summary>
    public static async Task OpenEarlyEvaluationAsync(IPage page)
    {
        await OpenStoredEvaluationAsync(page, EarlyStatePath);
        await Expect(page.Locator(".result-intro .notice-open p")).ToHaveTextAsync(OpenQuestionsNotice);
    }

    private static async Task OpenStoredEvaluationAsync(IPage page, string path)
    {
        await page.GotoAsync("/");
        await page.EvaluateAsync(
            "state => sessionStorage.setItem('taxbear.fragebogen', state)",
            await File.ReadAllTextAsync(RepositoryLayout.PathOf(path), TestContext.Current.CancellationToken));

        await Link(page, "Zum Fragebogen").ClickAsync();

        await Expect(Card(page, "Deine Auswertung")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Öffnet einen Schritt des Referenzfalls aus dem gespeicherten Stand, z. B. die Themenwahl mit
    /// «themen@person:1#themenwahl», ohne den Fragebogen bis dahin durchzugehen, und wartet auf seine Stelle, z. B.
    /// «Persönliche Themen, Frage 1 von 2».
    /// </summary>
    public static async Task OpenReferenceStepAsync(IPage page, string key, string position)
    {
        var state = JsonNode.Parse(await File.ReadAllTextAsync(RepositoryLayout.PathOf(ReferenceStatePath), TestContext.Current.CancellationToken))!;
        state["position"] = key;
        await page.GotoAsync("/");
        await page.EvaluateAsync("state => sessionStorage.setItem('taxbear.fragebogen', state)", state.ToJsonString());

        // Die Maus aus dem Weg und der Link mit der Tastatur: Stünde die Maus über dem Symbol einer Hilfe, z. B. nach einem
        // Klick an derselben Stelle, ginge ihre Blase auf.
        await page.Mouse.MoveAsync(0, 0);
        await Link(page, "Zum Fragebogen").FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        await ExpectStepAsync(page, position);
    }

    /// <summary>
    /// Beantwortet die drei Fragen der Karte «Steuerpflicht» (Wohnsitz in Bern, ganzes Jahr, keine Quellensteuer), je mit
    /// «Weiter»; danach steht die erste Frage zum Haushalt da.
    /// </summary>
    public static async Task AnswerSteuerpflichtAsync(IPage page)
    {
        await page.Locator("#q-wohnsitz-household-true").CheckAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 2 von 3");
        await page.Locator("#q-ganzes-jahr-household-true").CheckAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await page.Locator("#q-quellensteuer-household-false").CheckAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Haushalt, Frage 1 von 4");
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
