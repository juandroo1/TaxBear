using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Umschalter für die Darstellung im Browser (Spec 002, Task 2.3; AK-2.1 bis AK-2.5; plan.md, Abschnitt 4): ab Tablet die
/// Gruppe «Darstellung» mit drei Radioknöpfen, auf dem Smartphone ein Knopf, der weiterschaltet. Die Wahl wirkt sofort, ohne
/// Request und ohne Cookie, und gilt nach einem Reload, nach dem Seitenwechsel mit Enhanced Navigation, im Fragebogen, in
/// neuen und in anderen Tabs. Die Seite erscheint gleich in der gewählten Darstellung. Ohne JavaScript fehlt der Umschalter,
/// ohne Speicher gilt die Wahl im Tab. «Daten löschen» lässt sie stehen.
/// </summary>
public sealed class ThemeSwitchTests(StackFixture stack)
{
    private const string Key = "taxbear.darstellung";

    private static readonly Dictionary<string, (string Light, string Dark)> Colors =
        Palette.Colors(File.ReadAllText(RepositoryLayout.PathOf(Palette.AppCss)));

    /// <summary>Jeder Wert, auch ein leerer: mit <c>Not</c> heisst das «Attribut fehlt».</summary>
    private static readonly Regex Any = new(".*", RegexOptions.None, TimeSpan.FromSeconds(1));

    /// <summary>
    /// Ab Tablet die Gruppe mit sichtbarem Text, ohne den Knopf. Jede Wahl wirkt sofort: «Hell» und «Dunkel» schreiben den
    /// Eintrag, «System» entfernt ihn, und die Seite folgt wieder dem Gerät. Dabei geht kein Request weg, und kein Cookie
    /// entsteht (AK-2.1 bis AK-2.3).
    /// </summary>
    [Theory]
    [InlineData(768)]
    [InlineData(1280)]
    public async Task Group_changes_the_theme_at_once_without_request_or_cookie(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 }, ColorScheme = ColorScheme.Dark });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Group(page)).ToBeVisibleAsync();
        await Expect(Group(page).Locator("label")).ToHaveTextAsync(["System", "Hell", "Dunkel"]);
        await Expect(Cycle(page)).ToBeHiddenAsync();
        await ExpectChoiceAsync(page, "System", "dark");

        var cookies = await CookieNamesAsync(context);
        var requests = observer.RequestUrls.Count;
        await ChooseAsync(page, "Hell");
        await ExpectChoiceAsync(page, "Hell", "light");
        await ChooseAsync(page, "Dunkel");
        await ExpectChoiceAsync(page, "Dunkel", "dark");
        await ChooseAsync(page, "System");
        await ExpectChoiceAsync(page, "System", "dark");

        Assert.Empty(observer.RequestUrls.Skip(requests));
        Assert.Equal(cookies, await CookieNamesAsync(context));
        Assert.Empty(observer.PageErrors);
        Assert.Empty(observer.CspViolations);
    }

    /// <summary>
    /// Mit der Tastatur: Umschalt+Tab von der Überschrift führt zur Gruppe, zur gewählten Option mit sichtbarem Fokus; die
    /// Pfeiltasten wählen und wirken sofort, nach «Dunkel» wieder «System» (AK-2.5).
    /// </summary>
    [Fact]
    public async Task Group_works_with_the_keyboard()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await Expect(page.Locator("main h1")).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Shift+Tab");
        await Expect(Radio(page, "System")).ToBeFocusedAsync();
        Assert.Equal("solid", await StyleAsync(page, "label[for='darstellung-system']", "outlineStyle"));

        await page.Keyboard.PressAsync("ArrowRight");
        await Expect(Radio(page, "Hell")).ToBeFocusedAsync();
        await ExpectChoiceAsync(page, "Hell", "light");
        await page.Keyboard.PressAsync("ArrowRight");
        await ExpectChoiceAsync(page, "Dunkel", "dark");
        await page.Keyboard.PressAsync("ArrowRight");
        await ExpectChoiceAsync(page, "System", "light");

        await page.Keyboard.PressAsync("Shift+Tab");
        await Expect(page.Locator("header.site-header").GetByRole(AriaRole.Link, new() { Name = "TaxBear", Exact = true })).ToBeFocusedAsync();
    }

    /// <summary>
    /// Auf dem Smartphone statt der Gruppe ein Knopf: Jeder Tipp schaltet weiter, «System», «Hell», «Dunkel», wieder
    /// «System». Sein Name nennt die Wahl, er zeigt nur ihr Symbol, und die Live-Region meldet die Wahl. Mit der Tastatur
    /// erreicht man ihn mit Umschalt+Tab von der Überschrift; Enter und Leertaste schalten weiter, und der Fokus bleibt auf
    /// ihm (AK-2.5). Auch auf 320 px scrollt die Seite nicht waagrecht.
    /// </summary>
    [Theory]
    [InlineData(320)]
    [InlineData(390)]
    public async Task Phone_button_cycles_through_the_choices(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 800 }, ColorScheme = ColorScheme.Light, HasTouch = true });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");

        await Expect(Group(page)).ToBeHiddenAsync();
        await Expect(Cycle(page)).ToBeVisibleAsync();
        await ExpectCycleAsync(page, "System");
        await Expect(page.Locator(".theme-status")).ToBeEmptyAsync();
        await AssertNoHorizontalScrollingAsync(page);

        await Cycle(page).TapAsync();
        await ExpectCycleAsync(page, "Hell", announced: true);
        await ExpectChoiceAsync(page, "Hell", "light");
        await Cycle(page).TapAsync();
        await ExpectCycleAsync(page, "Dunkel", announced: true);
        await ExpectChoiceAsync(page, "Dunkel", "dark");
        await Cycle(page).TapAsync();
        await ExpectCycleAsync(page, "System", announced: true);
        await ExpectChoiceAsync(page, "System", "light");

        await page.Locator("main h1").FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await Expect(Cycle(page)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await ExpectCycleAsync(page, "Hell", announced: true);
        await ExpectChoiceAsync(page, "Hell", "light");
        await Expect(Cycle(page)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Space");
        await ExpectCycleAsync(page, "Dunkel", announced: true);
        await ExpectChoiceAsync(page, "Dunkel", "dark");
        await Expect(Cycle(page)).ToBeFocusedAsync();
        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// Die Wahl gilt nach einem Reload, nach dem Seitenwechsel mit Enhanced Navigation, im Fragebogen und in einem neuen Tab
    /// desselben Browsers (AK-2.2). Beim Seitenwechsel bleibt das Dokument; Blazor entfernt dabei <c>data-theme</c>, und
    /// theme.js setzt es nach <c>enhancedload</c> neu, ebenso die Wahl im Umschalter.
    /// </summary>
    [Fact]
    public async Task Choice_holds_after_reload_page_change_in_the_questionnaire_and_in_a_new_tab()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/");
        await ChooseAsync(page, "Dunkel");
        await ExpectChoiceAsync(page, "Dunkel", "dark");

        await page.ReloadAsync();
        await ExpectChoiceAsync(page, "Dunkel", "dark");

        await page.EvaluateAsync("() => window.taxbearSameDocument = true");
        await page.Locator("footer.site-footer").GetByRole(AriaRole.Link, new() { Name = "Datenschutz", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Datenschutz", Exact = true, Level = 1 })).ToBeVisibleAsync();
        await AssertSameDocumentAsync(page);
        await ExpectChoiceAsync(page, "Dunkel", "dark");

        await page.EvaluateAsync("() => Blazor.navigateTo('/fragebogen')");
        await StartAsync(page, stack);
        await AssertSameDocumentAsync(page);
        await ExpectChoiceAsync(page, "Dunkel", "dark");

        var newTab = await context.NewPageAsync();
        await newTab.GotoAsync("/impressum");
        await ExpectChoiceAsync(newTab, "Dunkel", "dark");

        Assert.Empty(observer.PageErrors);
        Assert.Empty(observer.CspViolations);
    }

    /// <summary>Wählt ein Tab eine Darstellung, folgen die anderen Tabs desselben Browsers sofort, ohne Reload (AK-2.2).</summary>
    [Fact]
    public async Task Other_tabs_follow_the_choice_at_once()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var first = await context.NewPageAsync();
        await first.GotoAsync("/");
        var second = await context.NewPageAsync();
        await second.GotoAsync("/datenschutz");
        await ExpectChoiceAsync(second, "System", "light");

        await ChooseAsync(first, "Dunkel");
        await ExpectChoiceAsync(second, "Dunkel", "dark");
        await ChooseAsync(first, "System");
        await ExpectChoiceAsync(second, "System", "light");
    }

    /// <summary>
    /// Kein Aufblitzen (AK-2.4): Auch wenn theme.js langsam lädt, ist schon das erste Bild, das der Browser zeichnet, in der
    /// gewählten Darstellung, und <c>data-theme</c> steht vor <c>DOMContentLoaded</c>. Das Skript blockiert im <c>head</c>;
    /// vorher zeichnet der Browser nichts.
    /// </summary>
    [Fact]
    public async Task Page_appears_in_the_chosen_theme_without_flashing()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await Cycle(page).ClickAsync();
        await Cycle(page).ClickAsync();
        await ExpectChoiceAsync(page, "Dunkel", "dark");

        await page.AddInitScriptAsync("""
            requestAnimationFrame(() => {
                window.taxbearFirstFrame = [document.documentElement.dataset.theme ?? '', document.body ? getComputedStyle(document.body).backgroundColor : ''];
            });
            document.addEventListener('DOMContentLoaded', () => { window.taxbearAtDomContentLoaded = document.documentElement.dataset.theme ?? ''; });
            """);
        await page.RouteAsync("**/theme*.js", async route =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            await route.ContinueAsync();
        });
        await page.ReloadAsync();
        await page.WaitForFunctionAsync("() => window.taxbearFirstFrame !== undefined");

        Assert.Equal(["dark", Expected("--bg", "dark")], await page.EvaluateAsync<string[]>("() => window.taxbearFirstFrame"));
        Assert.Equal("dark", await page.EvaluateAsync<string>("() => window.taxbearAtDomContentLoaded"));
    }

    /// <summary>
    /// Der Umschalter steht schon im ersten Bild, das ihn zeigen kann, mit der Wahl; danach schreibt theme.js weder
    /// <c>hidden</c> noch <c>data-theme</c> oder <c>data-value</c>. Erschiene er erst bei <c>DOMContentLoaded</c>, müsste
    /// Blazor die gezeichnete Seite gleich neu anordnen, und WebAssembly startete später (Task 2.3, gemessen). Das verzögerte
    /// <c>blazor.web.js</c> hält <c>DOMContentLoaded</c> sicher hinter dem ersten Bild.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Switcher_is_drawn_with_the_choice_in_the_first_frame(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await ChooseAsync(page, "Dunkel");
        await ExpectChoiceAsync(page, "Dunkel", "dark");
        await page.SetViewportSizeAsync(width, 844);

        await page.AddInitScriptAsync("""
            window.taxbearLate = [];
            let drawn = false;
            new MutationObserver(records => {
                if (drawn) {
                    for (const record of records) {
                        window.taxbearLate.push(`${record.target.getAttribute('class') || record.target.tagName}: ${record.attributeName}`);
                    }
                }
            }).observe(document, { attributes: true, subtree: true, attributeFilter: ['hidden', 'data-theme', 'data-value'] });
            const frame = () => {
                const cycle = document.querySelector('.theme-cycle');
                if (!cycle) {
                    requestAnimationFrame(frame);
                    return;
                }
                window.taxbearFirstFrame = [
                    document.documentElement.dataset.theme ?? '',
                    String(document.querySelector('.theme-switch')?.hidden),
                    document.querySelector('.theme-switch input:checked')?.value ?? '',
                    String(cycle.hidden),
                    cycle.dataset.value ?? '',
                    document.readyState,
                ];
                drawn = true;
            };
            requestAnimationFrame(frame);
            """);
        await page.RouteAsync("**/_framework/blazor.web*.js", async route =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            await route.ContinueAsync();
        });
        await page.GotoAsync("/fragebogen");
        await Expect(Weiter(page)).ToBeVisibleAsync();

        Assert.Equal(["dark", "false", "dark", "false", "dark", "loading"], await page.EvaluateAsync<string[]>("() => window.taxbearFirstFrame"));
        Assert.Empty(await page.EvaluateAsync<string[]>("() => window.taxbearLate"));
    }

    /// <summary>Auch mit «Dunkel» druckt TaxBear hell auf weissem Grund (AK-2.6).</summary>
    [Fact]
    public async Task Print_is_light_with_dark_chosen()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await ChooseAsync(page, "Dunkel");
        await ExpectChoiceAsync(page, "Dunkel", "dark");

        await page.EmulateMediaAsync(new() { Media = Media.Print });
        Assert.Equal("light", await StyleAsync(page, "html", "colorScheme"));
        Assert.Equal(Palette.Rgb(Colors["--surface"].Light), await StyleAsync(page, "body", "backgroundColor"));
        Assert.Equal(Palette.Rgb(Colors["--text"].Light), await StyleAsync(page, "body", "color"));
    }

    /// <summary>Ohne JavaScript fehlen Gruppe und Knopf, und die Seite folgt dem Gerät (AK-2.5).</summary>
    [Theory]
    [InlineData(390, "dark")]
    [InlineData(1280, "light")]
    public async Task Without_javascript_the_switcher_is_missing_and_the_device_decides(int width, string device)
    {
        await using var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = width, Height = 900 },
            ColorScheme = device == "dark" ? ColorScheme.Dark : ColorScheme.Light,
            JavaScriptEnabled = false,
        });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await Expect(page.Locator("main h1")).ToBeVisibleAsync();

        await Expect(page.Locator(".theme-switch")).ToBeHiddenAsync();
        await Expect(Cycle(page)).ToBeHiddenAsync();
        await Expect(page.Locator("html")).Not.ToHaveAttributeAsync("data-theme", Any);
        await Expect(page.Locator("body")).ToHaveCSSAsync("background-color", Expected("--bg", device));
    }

    /// <summary>
    /// Ohne Zugriff auf den localStorage wirkt die Wahl trotzdem sofort und gilt im Tab auch über Seitenwechsel; nach dem
    /// nächsten Laden gilt wieder «System» (Entscheidungsprotokoll vom 2026-12-18).
    /// </summary>
    [Fact]
    public async Task Without_storage_the_choice_holds_in_the_tab()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync("Object.defineProperty(window, 'localStorage', { get() { throw new DOMException('Speicher gesperrt', 'SecurityError'); } });");
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/");

        await ChooseAsync(page, "Dunkel");
        await ExpectChoiceAsync(page, "Dunkel", "dark", stored: false);

        await page.EvaluateAsync("() => window.taxbearSameDocument = true");
        await page.Locator("footer.site-footer").GetByRole(AriaRole.Link, new() { Name = "Datenschutz", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Datenschutz", Exact = true, Level = 1 })).ToBeVisibleAsync();
        await AssertSameDocumentAsync(page);
        await ExpectChoiceAsync(page, "Dunkel", "dark", stored: false);

        await page.ReloadAsync();
        await ExpectChoiceAsync(page, "System", "light", stored: false);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>«Daten löschen» im Fragebogen betrifft nur die Antworten, nicht die Darstellung (AK-2.3).</summary>
    [Fact]
    public async Task Deleting_the_answers_keeps_the_theme()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 }, ColorScheme = ColorScheme.Light });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await ChooseAsync(page, "Dunkel");

        await Button(page, "Daten löschen").ClickAsync();
        await Button(page, "Ja, löschen").ClickAsync();
        await Expect(page.Locator("main").GetByRole(AriaRole.Status)).ToHaveTextAsync("Deine Antworten sind gelöscht.");
        Assert.Null(await StoredAsync(page, "sessionStorage"));

        await ExpectChoiceAsync(page, "Dunkel", "dark");
    }

    private static ILocator Group(IPage page) => page.GetByRole(AriaRole.Group, new() { Name = "Darstellung", Exact = true });

    private static ILocator Radio(IPage page, string name) => page.GetByRole(AriaRole.Radio, new() { Name = name, Exact = true });

    private static ILocator Cycle(IPage page) => page.Locator(".theme-cycle");

    /// <summary>Klickt auf die Beschriftung der Option, wie man es mit der Maus tut.</summary>
    private static Task ChooseAsync(IPage page, string name) =>
        Group(page).Locator("label").Filter(new() { HasTextRegex = new Regex($"^{name}$", RegexOptions.None, TimeSpan.FromSeconds(1)) }).ClickAsync();

    /// <summary>
    /// Die Wahl ist überall dieselbe: <c>data-theme</c>, der Eintrag im localStorage, die Option in der Gruppe, der Wert
    /// des Knopfs, und die Seite hat die Farben der Hälfte, die gilt.
    /// </summary>
    private static async Task ExpectChoiceAsync(IPage page, string name, string half, bool stored = true)
    {
        var choice = Choice(name);
        var html = page.Locator("html");
        if (choice.Theme is null)
        {
            await Expect(html).Not.ToHaveAttributeAsync("data-theme", Any);
        }
        else
        {
            await Expect(html).ToHaveAttributeAsync("data-theme", choice.Theme);
        }

        await Expect(page.Locator($"#darstellung-{choice.Id}")).ToBeCheckedAsync();
        await Expect(Cycle(page)).ToHaveAttributeAsync("data-value", choice.Value);
        if (stored)
        {
            Assert.Equal(choice.Entry, await page.EvaluateAsync<string?>("key => localStorage.getItem(key)", Key));
        }

        Assert.Equal(Expected("--bg", half), await StyleAsync(page, "body", "backgroundColor"));
        Assert.Equal(Expected("--text", half), await StyleAsync(page, "body", "color"));
    }

    /// <summary>
    /// Name des Knopfs und sein einziges sichtbares Symbol; nach einem Wechsel meldet die Live-Region die Wahl mit dem Namen
    /// des Knopfs.
    /// </summary>
    private static async Task ExpectCycleAsync(IPage page, string name, bool announced = false)
    {
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = $"Darstellung: {name}", Exact = true })).ToBeVisibleAsync();
        await Expect(Cycle(page).Locator("svg:visible")).ToHaveCountAsync(1);
        await Expect(Cycle(page).Locator($"svg.theme-icon-{Choice(name).Value}")).ToBeVisibleAsync();
        if (announced)
        {
            await Expect(page.Locator(".theme-status")).ToHaveTextAsync($"Darstellung: {name}");
        }
    }

    /// <summary>Eine Wahl nach dem Text ihrer Option: ID der Option, Wert, <c>data-theme</c> und Eintrag im localStorage.</summary>
    private static (string Id, string Value, string? Theme, string? Entry) Choice(string name) => name switch
    {
        "Hell" => ("hell", "light", "light", "hell"),
        "Dunkel" => ("dunkel", "dark", "dark", "dunkel"),
        "System" => ("system", "system", null, null),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Keine Option des Umschalters."),
    };

    private static async Task AssertSameDocumentAsync(IPage page) =>
        Assert.True(await page.EvaluateAsync<bool>("() => window.taxbearSameDocument === true"), "Der Seitenwechsel hat die Seite neu geladen.");

    private static async Task<string[]> CookieNamesAsync(IBrowserContext context) =>
        [.. (await context.CookiesAsync()).Select(cookie => cookie.Name).Order(StringComparer.Ordinal)];

    private static string Expected(string variable, string half) =>
        Palette.Rgb(half == "dark" ? Colors[variable].Dark : Colors[variable].Light);

    private static Task<string> StyleAsync(IPage page, string selector, string property) =>
        page.EvaluateAsync<string>("([selector, property]) => getComputedStyle(document.querySelector(selector))[property]", new[] { selector, property });
}
