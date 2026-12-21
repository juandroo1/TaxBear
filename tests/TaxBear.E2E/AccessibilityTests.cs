using System.Text;
using System.Text.RegularExpressions;

using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// axe-Prüfung aller Seiten (Task 001/5.4; Spec 002, Tasks 2.2 und 3.1): die vier Inhaltsseiten, die beiden Fehlerseiten und
/// die Meldung bei unerwarteten Fehlern (Task 2.4), die Zustände des Fragebogens mit einem Schritt je Fragetyp (Task 4.4),
/// auch mit Fehlern beim Laden, ohne Steuerjahr und ohne Speicher im Browser, und die Auswertung mit Meldeformular und
/// Checkliste, diese auch im Druck (Task 2.7), beide auch vor dem Ende des Fragebogens (Task 4.5), je auf 390, 768 und
/// 1280 px, hell und dunkel. Geprüft werden die Regeln für WCAG 2.0 und 2.1, A und AA, und die Best Practices. Befunde
/// «critical» und «serious» lassen den Test scheitern; alle Befunde stehen im Bericht TestResults/e2e/barrierefreiheit.md.
/// <para>
/// In jedem Zustand legt der Test ein Bild der ganzen Seite in TestResults/e2e/bilder/ ab (Spec 002, plan.md, Abschnitt 5).
/// In den hellen Ansichten prüft er, dass nichts waagrecht scrollt, mit Schrift auf 200 % und auf 390 px auch bei 400 % Zoom
/// (AK-3.4), und geht am Bildschirm einmal mit Tab durch die ganze Seite, auf 390 px auch bei 400 % Zoom (Task 3.1).
/// </para>
/// </summary>
public sealed class AccessibilityTests(StackFixture stack, ITestOutputHelper output)
{
    public const string ReportPath = "TestResults/e2e/barrierefreiheit.md";

    public const string ImagesPath = "TestResults/e2e/bilder";

    /// <summary>400 % Zoom auf einem Fenster von 1280 × 1024 px (WCAG 1.4.10): 320 × 256 CSS-Pixel.</summary>
    private const string Zoom = "400 % Zoom";

    private const int ZoomWidth = 320;

    private const int ZoomHeight = 256;

    /// <summary>So viele Halte hat keine Seite; danach bricht der Rundgang mit Tab ab.</summary>
    private const int MaxStops = 400;

    /// <summary>
    /// Der Anfang des Rundgangs: Ein leeres Element am Anfang der Seite bekommt den Fokus, ohne dass sie scrollt; der erste
    /// Tab geht damit zum ersten Element der Seite, gleich, wo der Fokus vorher war.
    /// </summary>
    private const string StartScript = """
        () => {
            document.getElementById('rundgang-start')?.remove();
            const start = document.createElement('span');
            start.id = 'rundgang-start';
            start.tabIndex = -1;
            start.style.position = 'absolute';
            document.body.prepend(start);
            start.focus({ preventScroll: true });
            window.taxbearRundgang = new Set();
        }
        """;

    /// <summary>
    /// Ein Halt des Rundgangs: «ende», wenn der Fokus die Seite verlassen hat; «wieder» mit dem Namen, wenn er zu einem Element
    /// zurückkommt; sonst «halt», der Name und die Befunde.
    /// <list type="bullet">
    /// <item>Fokusring wie im Entwurf: eine Linie (outline) von mindestens 2 px am Element, bei versteckten Feldern am Label
    /// (Umschalter für die Darstellung) und bei zugeklappten Karten an der Karte (Task 2.6).</item>
    /// <item>Ganz im Fenster und in der Mitte nicht verdeckt (WCAG 2.4.7 und 2.4.11), bei Links über mehrere Zeilen in der
    /// Mitte einer ihrer Zeilen: Die Mitte des ganzen Rechtecks kann auf einem Nachbarn im Text liegen, und wo der Text
    /// umbricht, hängt von der Schrift ab. Eine Blase der Hilfe, die die Person geöffnet hat, darf zudecken: Escape schliesst
    /// sie, ohne dass der Fokus sich bewegt (Understanding WCAG 2.4.11).</item>
    /// <item>Knöpfe, Felder und Links in Navigationen mit einer Trefferfläche von mindestens 44 × 44 px (AK-3.5), bei
    /// Optionen und Kästchen mit Label das Label. Das Symbol der Hilfe ist kleiner gezeichnet; seine Fläche von 44 × 44 px
    /// prüft HelpTests.</item>
    /// </list>
    /// </summary>
    private const string StopScript = """
        () => {
            const element = document.activeElement;
            if (!element || element === document.body || element.id === 'rundgang-start') {
                return ['ende'];
            }

            const label = element.labels?.[0] ?? null;
            const text = (element.getAttribute('aria-label') || label?.textContent || element.textContent || '').trim().replace(/\s+/g, ' ');
            const name = element.tagName.toLowerCase() + (element.id ? '#' + element.id : '') + (text ? ' «' + text.slice(0, 40) + '»' : '');
            if (window.taxbearRundgang.has(element)) {
                return ['wieder', name];
            }

            window.taxbearRundgang.add(element);
            const problems = [];
            const ring = node => {
                if (!node) {
                    return false;
                }

                const style = getComputedStyle(node);
                return style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) >= 2
                    && !/^(transparent|rgba\(.*,\s*0\))$/.test(style.outlineColor);
            };
            if (!ring(element) && !ring(label) && !ring(element.closest('.result-card'))) {
                problems.push('kein Fokusring');
            }

            const own = element.getBoundingClientRect();
            const shown = own.width > 2 && own.height > 2 ? element : label ?? element;
            const box = shown.getBoundingClientRect();
            if (box.top < -1 || box.left < -1 || box.bottom > innerHeight + 1 || box.right > innerWidth + 1) {
                problems.push(`nicht ganz im Fenster (${Math.round(box.left)}, ${Math.round(box.top)}, ${Math.round(box.width)} × ${Math.round(box.height)} px)`);
            } else {
                const lines = [...shown.getClientRects()].filter(line => line.width > 0 && line.height > 0);
                const tops = (lines.length > 0 ? lines : [box])
                    .map(line => document.elementFromPoint(line.left + line.width / 2, line.top + line.height / 2));
                const free = top => !top || shown.contains(top) || top.contains(shown) || element.contains(top)
                    || top.closest('.help-bubble:not([hidden])');
                if (!tops.some(free)) {
                    const top = tops[0];
                    problems.push('verdeckt von ' + top.tagName.toLowerCase() + [...top.classList].map(name => '.' + name).join(''));
                }
            }

            if (element.matches('button, input, select, textarea, summary, nav a, a.button, .site-name') && !element.matches('.help-toggle')) {
                const choice = element.matches('input[type=radio], input[type=checkbox]');
                const target = (choice && label ? label : element).getBoundingClientRect();
                if (target.width < 43.5 || target.height < 43.5) {
                    problems.push(`Trefferfläche ${Math.round(target.width)} × ${Math.round(target.height)} px`);
                }
            }

            return ['halt', name, ...problems];
        }
        """;

    private static readonly AxeRunOptions Options = new()
    {
        RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "best-practice"] },
        ResultTypes = [ResultType.Violations, ResultType.Incomplete],
    };

    /// <summary>Die Schweregrade von axe, der schwerste zuerst; die ersten beiden lassen die Tests scheitern.</summary>
    private static readonly string[] Impacts = ["critical", "serious", "moderate", "minor"];

    private static readonly string[] Blocking = Impacts[..2];

    /// <summary>Alle Prüfungen dieses Laufs, in ihrer Reihenfolge; die E2E-Tests laufen nacheinander (StackFixture).</summary>
    private static readonly List<Check> Checks = [];

    private static bool imagesCleared;

    /// <summary>Der Bereich des Tests; er steht vor dem Ordner der Bilder, z. B. «fragebogen».</summary>
    private string area = string.Empty;

    public static TheoryData<string> Views => [.. View.All.Select(view => view.Name)];

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Content_and_error_pages_have_no_serious_findings(string view)
    {
        var (context, page) = await OpenAsync(view, "seiten");
        await using var _ = context;

        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await CheckAsync(page, view, "Startseite");

        await page.GotoAsync("/so-funktioniert-taxbear");
        await OpenAllDetailsAsync(page);
        await CheckAsync(page, view, "So funktioniert TaxBear, Quellen offen");

        await page.GotoAsync("/datenschutz");
        await CheckAsync(page, view, "Datenschutz");

        await page.GotoAsync("/impressum");
        await CheckAsync(page, view, "Impressum");

        await page.GotoAsync("/gibt-es-nicht");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Seite nicht gefunden", Level = 1 })).ToBeVisibleAsync();
        await CheckAsync(page, view, "Seite nicht gefunden");

        await page.GotoAsync("/Error");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Etwas ist schiefgelaufen", Level = 1 })).ToBeVisibleAsync();
        await CheckAsync(page, view, "Etwas ist schiefgelaufen");

        // Die Meldung bei unerwarteten Fehlern, angezeigt wie von blazor.web.js mit display: block (Spec 002, Task 2.4).
        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await page.EvaluateAsync("() => document.getElementById('blazor-error-ui').style.display = 'block'");
        await Expect(page.Locator("#blazor-error-ui .app-error")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Fehlermeldung der App");

        AssertNoBlockingFindings(view);
    }

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Questionnaire_has_no_serious_findings(string view)
    {
        var (context, page) = await OpenAsync(view, "fragebogen");
        await using var _ = context;

        // Die Ladeanzeige aus dem Prerendering (AK-4.1): Ohne blazor.web.js bleibt sie stehen.
        await page.RouteAsync("**/_framework/blazor.web.*", route => route.AbortAsync());
        await page.GotoAsync("/fragebogen");
        await Expect(page.Locator(".loading-step .loading-text")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Ladeanzeige");
        await page.UnrouteAsync("**/_framework/blazor.web.*");

        // Fehler beim Laden und kein Steuerjahr (Task 3.1): Die Antworten des Servers spielt der Test im Browser ein.
        await page.RouteAsync("**/api/catalog", route => route.FulfillAsync(new() { Status = 500 }));
        await page.GotoAsync("/fragebogen");
        await Expect(Button(page, "Erneut versuchen")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Fehler beim Laden der Kataloge");
        await page.UnrouteAsync("**/api/catalog");

        var noYears = $$"""{"includesUnverified":{{(stack.IncludesUnverified ? "true" : "false")}},"years":[]}""";
        await page.RouteAsync("**/api/catalog", route => route.FulfillAsync(new()
        {
            Status = 200,
            ContentType = "application/json; charset=utf-8",
            Body = noYears,
        }));
        await page.GotoAsync("/fragebogen");
        await Expect(page.Locator("p.notice.questionnaire-problem")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Kein Steuerjahr");
        await page.UnrouteAsync("**/api/catalog");

        // Ohne Speicher im Browser steht über dem Schritt ein Hinweis; auf einer eigenen Seite, deren Skript den Speicher sperrt.
        var withoutStorage = await context.NewPageAsync();
        await withoutStorage.AddInitScriptAsync(NoStorageScript);
        await withoutStorage.GotoAsync("/fragebogen");
        await Expect(withoutStorage.Locator(".questionnaire-notice")).ToBeVisibleAsync();
        await Expect(Weiter(withoutStorage)).ToBeVisibleAsync();
        await CheckAsync(withoutStorage, view, "Kein Speicher im Browser");
        await withoutStorage.CloseAsync();

        // Ein Schritt je Fragetyp wie im Entwurf (Spec 002, Task 4.4; Plan 002, Entscheidungsprotokoll vom 2026-12-21). Mit zwei
        // Steuerjahren, damit auch der Schritt zum Steuerjahr geprüft wird; bis Task 001/1.11 eingespielt.
        var years = await SecondTaxYear.RouteAsync(page, stack);
        await page.GotoAsync("/fragebogen");
        await ExpectStepAsync(page, "Steuerjahr");
        await CheckAsync(page, view, "Steuerjahr");

        await Weiter(page).ClickAsync();
        await Expect(page.Locator(".error-summary")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Steuerjahr ohne Wahl");

        await StartAsync(page, years);
        await CheckAsync(page, view, "Ja oder Nein");

        // Die Blase deckt einen Teil des Schritts zu; dort kann axe die Kontraste nicht prüfen, die Farben der Blase prüfen die
        // Tests der Farben (Entwurf).
        var help = page.Locator(".help-toggle").First;
        await help.ClickAsync();
        await Expect(help).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(page.Locator(".help-bubble:visible")).ToHaveCountAsync(1);
        await CheckAsync(page, view, "Hilfe offen");
        await page.Keyboard.PressAsync("Escape");

        await Button(page, "Daten löschen").ClickAsync();
        await Expect(Button(page, "Ja, löschen")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Rückfrage «Daten löschen»");
        await Button(page, "Abbrechen").ClickAsync();

        // Ohne Wohnsitz im Kanton Bern endet der Fragebogen nach der letzten Frage zur Steuerpflicht (Plan 001, Abschnitt 3,
        // Ausstiege; Plan 002, Abschnitt 8).
        await page.Locator("#q-wohnsitz-household-false").CheckAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 2 von 3");
        await page.Locator("#q-ganzes-jahr-household-true").CheckAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await page.Locator("#q-quellensteuer-household-false").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(Card(page, "Hier endet der Fragebogen")).ToBeVisibleAsync();
        await CheckAsync(page, view, "«Hier endet der Fragebogen»");

        // Die übrigen Fragetypen aus dem Referenzfall; die Themenwahl mit offener Hilfe bei einem Thema (Spec 002, Task 2.5)
        // und die erste Folgefrage des Themas.
        RequireDrafts(stack);
        await OpenReferenceStepAsync(page, "haushalt@household#wohnsituation", "Haushalt, Frage 2 von 4");
        await CheckAsync(page, view, "Auswahl");

        await OpenReferenceStepAsync(page, "haushalt@household#kinder", "Haushalt, Frage 3 von 4");
        await CheckAsync(page, view, "Anzahl");

        await OpenReferenceStepAsync(page, "erwerb@person:1#erwerb", "Erwerb und Pensionskasse, Frage 1 von 8");
        await CheckAsync(page, view, "Mehrfachauswahl");

        await OpenReferenceStepAsync(page, "erwerb@person:1#nettolohn", "Erwerb und Pensionskasse, Frage 2 von 8");
        await page.Locator("#q-nettolohn-person-1-unknown").CheckAsync();
        await Expect(page.Locator("#q-nettolohn-person-1")).ToBeDisabledAsync();
        await CheckAsync(page, view, "Betrag mit «Weiss nicht»");

        await OpenReferenceStepAsync(page, "erwerb@person:1#arbeitstage", "Erwerb und Pensionskasse, Frage 4 von 8");
        await page.Locator("#q-arbeitstage-person-1").FillAsync("zweihundert");
        await Weiter(page).ClickAsync();
        await Expect(page.Locator(".error-summary")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Zahl mit Fehlermeldung");

        await OpenReferenceStepAsync(page, "themen@person:1#themenwahl", "Persönliche Themen, Frage 1 von 2");
        await page.Locator("#q-saeule-3a-person-1").CheckAsync();
        await page.Locator("button.help-toggle[aria-controls='q-saeule-3a-person-1-hilfe']").ClickAsync();
        await Expect(page.Locator("#q-saeule-3a-person-1-hilfe")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Themenwahl mit Hilfe offen");
        await page.Keyboard.PressAsync("Escape");

        await Weiter(page).ClickAsync();
        await Expect(StepPosition(page)).ToHaveTextAsync(new Regex("^Persönliche Themen, Frage 2 von [3-9]$"));
        await CheckAsync(page, view, "Folgefrage eines Themas");

        // Nach «Daten löschen» beginnt der Fragebogen von vorn, mit der Meldung darüber (Task 3.1).
        await Button(page, "Daten löschen").ClickAsync();
        await Button(page, "Ja, löschen").ClickAsync();
        await Expect(page.Locator(".questionnaire-status .status-message")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Daten gelöscht");

        AssertNoBlockingFindings(view);
    }

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Evaluation_feedback_form_and_checklist_have_no_serious_findings(string view)
    {
        RequireDrafts(stack);
        var (context, page) = await OpenAsync(view, "auswertung");
        await using var _ = context;

        // Die Karten zu Beginn zugeklappt, dann alle Karten und ihre Angaben offen (Spec 002, Task 2.6).
        await OpenReferenceEvaluationAsync(page);
        await CheckAsync(page, view, "Auswertung, Karten zu");
        await OpenAllCardsAsync(page);
        await OpenAllDetailsAsync(page);
        await CheckAsync(page, view, "Auswertung, alle Karten und Details offen");

        // Das Meldeformular mit der Fehlermeldung für leeren Text.
        var card = page.Locator("section.evaluation article.result-card").First;
        await card.Locator(".feedback > button").ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Senden", Exact = true }).ClickAsync();
        await Expect(card.Locator("textarea")).ToHaveAttributeAsync("aria-invalid", "true");
        await CheckAsync(page, view, "Meldeformular mit Fehlermeldung");

        // Die Meldung gespeichert und nicht gespeichert (Task 3.1): Die Antworten des Servers spielt der Test im Browser ein,
        // keine Meldung erreicht die Datenbank.
        await page.RouteAsync("**/api/feedback", route => route.FulfillAsync(new() { Status = 204 }));
        await card.Locator("textarea").FillAsync("Prüfung der Barrierefreiheit");
        await card.GetByRole(AriaRole.Button, new() { Name = "Senden", Exact = true }).ClickAsync();
        await Expect(card.Locator(".feedback-status .status-message")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Meldung gespeichert");
        await page.UnrouteAsync("**/api/feedback");

        await page.RouteAsync("**/api/feedback", route => route.FulfillAsync(new() { Status = 500 }));
        var missing = page.Locator("section.feedback-missing");
        await missing.Locator(".feedback > button").ClickAsync();
        await missing.Locator("textarea").FillAsync("Prüfung der Barrierefreiheit");
        await missing.GetByRole(AriaRole.Button, new() { Name = "Senden", Exact = true }).ClickAsync();
        await Expect(missing.Locator(".feedback-failure")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Meldung nicht gespeichert");
        await page.UnrouteAsync("**/api/feedback");

        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.Locator("section.print-checklist")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Checkliste");

        // Gedruckt ist die Checkliste immer hell, auch in den dunklen Ansichten (Spec 002, Task 2.7).
        await page.EmulateMediaAsync(new() { Media = Media.Print });
        await CheckAsync(page, view, "Checkliste im Druck", keyboard: false);
        await page.EmulateMediaAsync(new() { Media = Media.Screen });

        // Vor dem Ende des Fragebogens (Spec 002, AK-4.4): oben der Hinweis zu den offenen Fragen, in den offenen Karten
        // «Noch nicht beantwortet» mit «Beantworten», darunter «Deine Antworten» mit offenen Fragen; die Checkliste mit
        // dem Hinweis ohne Knopf.
        await OpenEarlyEvaluationAsync(page);
        await OpenAllCardsAsync(page);
        await Expect(page.Locator(".open-answer button").First).ToBeVisibleAsync();
        await CheckAsync(page, view, "Auswertung mit offenen Fragen, Karten offen");

        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.Locator("section.print-checklist .notice-open")).ToHaveTextAsync(OpenQuestionsNotice);
        await CheckAsync(page, view, "Checkliste mit offenen Fragen");

        AssertNoBlockingFindings(view);
    }

    /// <summary>Neuer Kontext in der Grösse und Darstellung der Ansicht; <paramref name="testArea"/> benennt die Bilder.</summary>
    private async Task<(IBrowserContext Context, IPage Page)> OpenAsync(string name, string testArea)
    {
        area = testArea;
        var view = View.Named(name);
        var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = view.Width, Height = View.Height },
            ColorScheme = view.Scheme,
        });
        return (context, await context.NewPageAsync());
    }

    private static Task OpenAllDetailsAsync(IPage page) =>
        page.EvaluateAsync("() => document.querySelectorAll('details').forEach(details => details.open = true)");

    /// <summary>
    /// Klappt jede Karte der Auswertung mit einem Klick auf ihren Titel auf, eine nach der anderen, damit kein Klick auf eine
    /// Stelle trifft, die sich gerade verschiebt.
    /// </summary>
    private static async Task OpenAllCardsAsync(IPage page)
    {
        var toggles = page.Locator(".result-card-toggle");
        var count = await toggles.CountAsync();
        Assert.NotEqual(0, count);
        for (var index = 0; index < count; index++)
        {
            var toggle = toggles.Nth(index);
            await toggle.ClickAsync();
            await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        }
    }

    /// <summary>
    /// axe, ein Bild der ganzen Seite und in den hellen Ansichten die Prüfung auf waagrechtes Scrollen und der Rundgang mit
    /// Tab; diesen ohne <paramref name="keyboard"/> nicht, etwa im Druck. Zuerst laufen die Übergänge der Farben zu Ende
    /// (150 ms, app.css), etwa nach dem Wechsel in den Druck oder nach einem Kreuz; sonst misst axe Zwischenfarben.
    /// </summary>
    private async Task CheckAsync(IPage page, string viewName, string state, bool keyboard = true)
    {
        await page.WaitForFunctionAsync("() => document.getAnimations().every(animation => !(animation instanceof CSSTransition))");
        var view = View.Named(viewName);
        var test = TestContext.Current.Test?.TestDisplayName ?? string.Empty;
        var result = await page.RunAxe(Options);

        int number;
        lock (Checks)
        {
            number = Checks.Count(check => check.Test == test && check.View == viewName) + 1;
        }

        await SaveImageAsync(page, $"{area}-{number:00}-{Slug(state)}", view);
        var (overflow, walks) = await LayoutAndKeyboardAsync(page, view, keyboard);

        var check = new Check(test, viewName, state, result.Violations, result.Incomplete, overflow, walks);
        lock (Checks)
        {
            Checks.Add(check);
            WriteReport();
        }

        foreach (var violation in check.Violations)
        {
            output.WriteLine($"{viewName} · {state}: {violation.Impact} {violation.Id} ({violation.Nodes.Length}) {violation.Help}");
        }

        foreach (var finding in overflow)
        {
            output.WriteLine($"{viewName} · {state}: {finding}");
        }

        foreach (var walk in walks)
        {
            foreach (var finding in walk.Findings)
            {
                output.WriteLine($"{viewName} · {state} · {walk.Condition}: {finding}");
            }
        }
    }

    /// <summary>
    /// Ein Bild der ganzen Seite, je Zustand ein Ordner mit einem Bild je Ansicht. Die Bilder des letzten Laufs löscht der
    /// erste Aufruf, damit keine alten Zustände stehen bleiben.
    /// </summary>
    private static async Task SaveImageAsync(IPage page, string folder, View view)
    {
        var root = RepositoryLayout.PathOf(ImagesPath);
        lock (Checks)
        {
            if (!imagesCleared && Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }

            imagesCleared = true;
        }

        await page.ScreenshotAsync(new()
        {
            Path = Path.Combine(root, folder, $"{Slug(view.Name)}.png"),
            FullPage = true,
            Animations = ScreenshotAnimations.Disabled,
        });
    }

    /// <summary>
    /// Nur in den hellen Ansichten; die Farben ändern das Layout nicht. Waagrechtes Scrollen (AK-3.4) mit Schrift auf 200 %
    /// (WCAG 1.4.4) und auf 390 px auch bei 400 % Zoom, also 320 × 256 px (WCAG 1.4.10). Die Schrift wächst über einen Stil
    /// auf <c>html</c>; die Media Queries bleiben dabei, wie sie sind, das ist strenger als die Einstellung im Browser. Mit
    /// <paramref name="keyboard"/> danach der Rundgang mit Tab in der Grösse der Ansicht und auf 390 px auch bei 400 % Zoom.
    /// </summary>
    private static async Task<(string[] Overflow, Walk[] Walks)> LayoutAndKeyboardAsync(IPage page, View view, bool keyboard)
    {
        if (view.Scheme != ColorScheme.Light)
        {
            return ([], []);
        }

        await page.EvaluateAsync("() => document.documentElement.style.fontSize = '200%'");
        var overflow = await WiderThanViewportAsync(page, "200 % Schrift");
        await page.EvaluateAsync("() => document.documentElement.style.removeProperty('font-size')");

        List<Walk> walks = keyboard ? [await WalkAsync(page, $"{view.Width} px")] : [];
        if (view.Width == 390)
        {
            await page.SetViewportSizeAsync(ZoomWidth, ZoomHeight);
            overflow = [.. overflow, .. await WiderThanViewportAsync(page, Zoom)];
            if (keyboard)
            {
                walks.Add(await WalkAsync(page, Zoom));
            }

            await page.SetViewportSizeAsync(view.Width, View.Height);
        }

        return (overflow, [.. walks]);
    }

    /// <summary>Leer, wenn die Seite nicht breiter ist als das Fenster; sonst die Breite und die Elemente, die hinausragen.</summary>
    private static async Task<string[]> WiderThanViewportAsync(IPage page, string condition)
    {
        var found = await page.EvaluateAsync<string[]>("""
            () => {
                const root = document.documentElement;
                if (root.scrollWidth <= root.clientWidth) {
                    return [];
                }

                const outside = element => element.getBoundingClientRect().right > root.clientWidth + 0.5;
                const names = [...document.body.querySelectorAll('*')]
                    .filter(element => outside(element) && ![...element.children].some(outside))
                    .slice(0, 5)
                    .map(element => element.tagName.toLowerCase() + [...element.classList].map(name => '.' + name).join(''));
                return [`${root.scrollWidth} px breit statt ${root.clientWidth} px: ${names.join(', ')}`];
            }
            """);
        return [.. found.Select(finding => $"{condition}: {finding}")];
    }

    /// <summary>
    /// Rundgang mit Tab (Task 3.1; Entscheidungsprotokoll vom 2026-12-20): von oben einmal durch die ganze Seite, bis der
    /// Fokus sie verlässt. Je Halt prüft <see cref="StopScript"/> den Fokusring, ob das Element ganz im Fenster und in seiner
    /// Mitte nicht verdeckt ist und die Trefferfläche (AK-3.5). Kommt der Fokus zu einem Element zurück, ohne die Seite zu
    /// verlassen, ist das eine Falle (WCAG 2.1.2).
    /// </summary>
    private static async Task<Walk> WalkAsync(IPage page, string condition)
    {
        await page.EvaluateAsync(StartScript);
        List<string> findings = [];
        var stops = 0;
        var ended = false;
        while (!ended && stops < MaxStops)
        {
            await page.Keyboard.PressAsync("Tab");
            var stop = await page.EvaluateAsync<string[]>(StopScript);
            switch (stop[0])
            {
                case "ende":
                    ended = true;
                    break;
                case "wieder":
                    findings.Add($"{stop[1]}: Der Fokus kommt zurück, ohne die Seite zu verlassen");
                    ended = true;
                    break;
                default:
                    stops++;
                    findings.AddRange(stop.Skip(2).Select(problem => $"{stop[1]}: {problem}"));
                    break;
            }
        }

        if (!ended)
        {
            findings.Add($"Nach {MaxStops} Halten hat der Fokus die Seite nicht verlassen");
        }

        await page.EvaluateAsync("() => document.getElementById('rundgang-start')?.remove()");
        return new Walk(condition, stops, [.. findings]);
    }

    /// <summary>
    /// Scheitert mit allen Befunden «critical» und «serious», allem waagrechten Scrollen und allen Befunden des Rundgangs mit
    /// Tab in dieser Ansicht.
    /// </summary>
    private void AssertNoBlockingFindings(string view)
    {
        var test = TestContext.Current.Test?.TestDisplayName ?? string.Empty;
        List<string> blocking;
        lock (Checks)
        {
            var checks = Checks.Where(check => check.Test == test && check.View == view).ToList();
            blocking = [
                .. from check in checks
                   from violation in check.Violations
                   where Blocking.Contains(violation.Impact)
                   from node in violation.Nodes
                   select $"{check.State}: {violation.Impact} {violation.Id} – {violation.Help}{Environment.NewLine}  {node.Target} {node.Html}",
                .. from check in checks
                   from finding in check.Overflow
                   select $"{check.State}: waagrechtes Scrollen bei {finding}",
                .. from check in checks
                   from walk in check.Walks
                   from finding in walk.Findings
                   select $"{check.State}: Tab bei {walk.Condition}: {finding}",
            ];
        }

        Assert.True(blocking.Count == 0, string.Join(Environment.NewLine, blocking));
    }

    /// <summary>Schreibt alle Prüfungen bisher: je Ansicht und Zustand die Befunde nach Schweregrad und die offenen Prüfungen.</summary>
    private static void WriteReport()
    {
        var report = new StringBuilder()
            .AppendLine("## Barrierefreiheit (axe)")
            .AppendLine()
            .AppendLine("Regeln: WCAG 2.0 und 2.1, A und AA, und Best Practices. Befunde «critical» und «serious» lassen die E2E-Tests scheitern, ebenso waagrechtes Scrollen und Befunde beim Rundgang mit Tab. Die Bilder je Zustand und Ansicht stehen im Artefakt «bilder».")
            .AppendLine()
            .AppendLine("| Ansicht | Zustand | critical | serious | moderate | minor | offen | Halte mit Tab |")
            .AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var check in Checks)
        {
            var stops = check.Walks.Length == 0
                ? "–"
                : string.Join(" · ", check.Walks.Select(walk => walk.Condition == Zoom ? $"{Zoom}: {walk.Stops}" : $"{walk.Stops}"));
            report.AppendLine(
                $"| {check.View} | {check.State} | {check.Count("critical")} | {check.Count("serious")} | {check.Count("moderate")} | {check.Count("minor")} | {check.Incomplete.Length} | {stops} |");
        }

        var findings = (
            from check in Checks
            from violation in check.Violations
            group (check, violation) by (violation.Id, violation.Impact, violation.Help) into rule
            orderby Array.IndexOf(Impacts, rule.Key.Impact), rule.Key.Id
            select rule).ToList();
        report.AppendLine().AppendLine("### Befunde").AppendLine();
        if (findings.Count == 0)
        {
            report.AppendLine("Keine.");
        }

        foreach (var rule in findings)
        {
            var first = rule.First();
            report.AppendLine(
                $"- {rule.Key.Impact} `{rule.Key.Id}`: {rule.Key.Help} ({rule.Count()} Zustände, zuerst {first.check.View} · {first.check.State}: `{first.violation.Nodes[0].Target}`)");
        }

        var incomplete = (
            from check in Checks
            from item in check.Incomplete
            group item by item.Id into rule
            orderby rule.Key
            select $"- `{rule.Key}`: {rule.First().Help} ({rule.Sum(item => item.Nodes.Length)} Stellen)").ToList();
        report.AppendLine().AppendLine("### Offene Prüfungen (axe konnte nicht entscheiden)").AppendLine();
        report.AppendLine(incomplete.Count == 0 ? "Keine." : string.Join(Environment.NewLine, incomplete));

        var overflow = (
            from check in Checks
            from finding in check.Overflow
            select $"- {check.View} · {check.State}: {finding}").ToList();
        report.AppendLine().AppendLine($"### Waagrechtes Scrollen (200 % Schrift, {Zoom})").AppendLine();
        report.AppendLine(overflow.Count == 0 ? "Keines." : string.Join(Environment.NewLine, overflow));

        var keyboard = (
            from check in Checks
            from walk in check.Walks
            from finding in walk.Findings
            select $"- {check.View} · {check.State} · {walk.Condition}: {finding}").ToList();
        report.AppendLine().AppendLine("### Rundgang mit Tab").AppendLine();
        report.AppendLine($"In den hellen Ansichten und bei {Zoom} ({ZoomWidth} × {ZoomHeight} px) einmal mit Tab durch die ganze Seite: Fokusring, ganz im Fenster und nicht verdeckt, Trefferfläche von Knöpfen, Feldern und Links in Navigationen mindestens 44 × 44 px, und der Fokus verlässt am Ende die Seite.");
        report.AppendLine();
        report.AppendLine(keyboard.Count == 0 ? "Keine Befunde." : string.Join(Environment.NewLine, keyboard));

        var path = RepositoryLayout.PathOf(ReportPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, report.ToString());
    }

    /// <summary>Kleinbuchstaben, Ziffern und Bindestriche, Umlaute ausgeschrieben: «Rückfrage «Daten löschen»» → «rueckfrage-daten-loeschen».</summary>
    private static string Slug(string text)
    {
        var slug = new StringBuilder();
        foreach (var character in text.ToLowerInvariant().Replace("ä", "ae", StringComparison.Ordinal).Replace("ö", "oe", StringComparison.Ordinal).Replace("ü", "ue", StringComparison.Ordinal))
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                slug.Append(character);
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        return slug.ToString().TrimEnd('-');
    }

    private sealed record Check(
        string Test, string View, string State, AxeResultItem[] Violations, AxeResultItem[] Incomplete, string[] Overflow, Walk[] Walks)
    {
        public int Count(string impact) => Violations.Count(violation => violation.Impact == impact);
    }

    /// <summary>Ein Rundgang mit Tab: in welcher Grösse, wie viele Halte und die Befunde.</summary>
    private sealed record Walk(string Condition, int Stops, string[] Findings);

    private sealed record View(string Name, int Width, ColorScheme Scheme)
    {
        public const int Height = 900;

        public static readonly View[] All =
        [
            new("390 px hell", 390, ColorScheme.Light),
            new("390 px dunkel", 390, ColorScheme.Dark),
            new("768 px hell", 768, ColorScheme.Light),
            new("768 px dunkel", 768, ColorScheme.Dark),
            new("1280 px hell", 1280, ColorScheme.Light),
            new("1280 px dunkel", 1280, ColorScheme.Dark),
        ];

        public static View Named(string name) => All.Single(view => view.Name == name);
    }
}
