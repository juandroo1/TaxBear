using System.Text;

using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// axe-Prüfung aller Seiten (Task 001/5.4; Spec 002, Task 2.2): die vier Inhaltsseiten, die beiden Fehlerseiten und die
/// Meldung bei unerwarteten Fehlern (Task 2.4), die Zustände des Fragebogens und die Auswertung mit Meldeformular und
/// Checkliste, diese auch im Druck (Task 2.7), je auf 390, 768 und 1280 px, hell und dunkel. Geprüft werden die Regeln für
/// WCAG 2.0 und 2.1, A und AA, und die Best Practices. Befunde «critical» und «serious» lassen den Test scheitern; alle
/// Befunde stehen im Bericht TestResults/e2e/barrierefreiheit.md.
/// <para>
/// In jedem Zustand legt der Test ein Bild der ganzen Seite in TestResults/e2e/bilder/ ab (Spec 002, plan.md, Abschnitt 5)
/// und prüft in den hellen Ansichten, dass nichts waagrecht scrollt: mit Schrift auf 200 % und auf 390 px auch bei 320 px
/// Breite (AK-3.4).
/// </para>
/// </summary>
public sealed class AccessibilityTests(StackFixture stack, ITestOutputHelper output)
{
    public const string ReportPath = "TestResults/e2e/barrierefreiheit.md";

    public const string ImagesPath = "TestResults/e2e/bilder";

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

        // Die Ladeanzeige aus dem Prerendering (AK-3.6): Ohne blazor.web.js bleibt sie stehen.
        await page.RouteAsync("**/_framework/blazor.web.*", route => route.AbortAsync());
        await page.GotoAsync("/fragebogen");
        await Expect(page.Locator(".skeleton .loading-text")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Ladeanzeige");
        await page.UnrouteAsync("**/_framework/blazor.web.*");

        // Mit zwei Steuerjahren, damit auch die Karte zum Steuerjahr geprüft wird; bis Task 001/1.11 eingespielt.
        var years = await SecondTaxYear.RouteAsync(page, stack);
        await page.GotoAsync("/fragebogen");
        await Expect(Card(page, "Steuerjahr")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Karte zum Steuerjahr");

        await StartAsync(page, years);
        await CheckAsync(page, view, "Erste Fragekarte");

        await Weiter(page).ClickAsync();
        await Expect(page.Locator(".error-summary")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Karte mit Fehlermeldungen");

        // Die Blase deckt einen Teil der Karte zu; dort kann axe die Kontraste nicht prüfen, die Farben der Blase prüfen die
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

        // Ohne Wohnsitz im Kanton Bern endet der Fragebogen (plan.md, Abschnitt 3, Ausstiege).
        await page.Locator("#q-wohnsitz-household-false").CheckAsync();
        await page.Locator("#q-ganzes-jahr-household-true").CheckAsync();
        await page.Locator("#q-quellensteuer-household-false").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(Card(page, "Hier endet der Fragebogen")).ToBeVisibleAsync();
        await CheckAsync(page, view, "«Hier endet der Fragebogen»");

        // Eine Karte mit Beträgen und Zahlen und die Themenwahl mit Folgefragen und offener Hilfe im Feld eines Themas
        // (Spec 002, Task 2.5), je aus dem Referenzfall.
        RequireDrafts(stack);
        await OpenReferenceCardAsync(page, "erwerb@person:1", "Erwerb und Pensionskasse");
        await CheckAsync(page, view, "Karte mit Beträgen");

        await OpenReferenceCardAsync(page, "themen@person:1", "Persönliche Themen");
        await page.Locator("#q-saeule-3a-person-1").CheckAsync();
        await page.Locator("button.help-toggle[aria-controls='q-saeule-3a-person-1-hilfe']").ClickAsync();
        await Expect(page.Locator("#q-saeule-3a-person-1-hilfe")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Themenwahl mit Hilfe offen");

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

        // Das Meldeformular mit der Fehlermeldung für leeren Text; abgeschickt wird nichts.
        var card = page.Locator("section.evaluation article.result-card").First;
        await card.Locator(".feedback > button").ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Senden", Exact = true }).ClickAsync();
        await Expect(card.Locator("textarea")).ToHaveAttributeAsync("aria-invalid", "true");
        await CheckAsync(page, view, "Meldeformular mit Fehlermeldung");

        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.Locator("section.print-checklist")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Checkliste");

        // Gedruckt ist die Checkliste immer hell, auch in den dunklen Ansichten (Spec 002, Task 2.7).
        await page.EmulateMediaAsync(new() { Media = Media.Print });
        await CheckAsync(page, view, "Checkliste im Druck");
        await page.EmulateMediaAsync(new() { Media = Media.Screen });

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

    /// <summary>axe, ein Bild der ganzen Seite und in den hellen Ansichten die Prüfung auf waagrechtes Scrollen.</summary>
    private async Task CheckAsync(IPage page, string viewName, string state)
    {
        var view = View.Named(viewName);
        var test = TestContext.Current.Test?.TestDisplayName ?? string.Empty;
        var result = await page.RunAxe(Options);

        int number;
        lock (Checks)
        {
            number = Checks.Count(check => check.Test == test && check.View == viewName) + 1;
        }

        await SaveImageAsync(page, $"{area}-{number:00}-{Slug(state)}", view);
        var overflow = await OverflowAsync(page, view);

        var check = new Check(test, viewName, state, result.Violations, result.Incomplete, overflow);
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
    /// Waagrechtes Scrollen (AK-3.4): mit Schrift auf 200 % (WCAG 1.4.4) und auf 390 px auch bei 320 px Breite, was 400 %
    /// Zoom auf 1280 px entspricht (WCAG 1.4.10). Die Schrift wächst über einen Stil auf <c>html</c>; die Media Queries
    /// bleiben dabei, wie sie sind, das ist strenger als die Einstellung im Browser. Die Farben ändern das Layout nicht,
    /// deshalb genügen die hellen Ansichten.
    /// </summary>
    private static async Task<string[]> OverflowAsync(IPage page, View view)
    {
        if (view.Scheme != ColorScheme.Light)
        {
            return [];
        }

        await page.EvaluateAsync("() => document.documentElement.style.fontSize = '200%'");
        var found = await WiderThanViewportAsync(page, "200 % Schrift");
        await page.EvaluateAsync("() => document.documentElement.style.removeProperty('font-size')");

        if (view.Width == 390)
        {
            await page.SetViewportSizeAsync(320, View.Height);
            found = [.. found, .. await WiderThanViewportAsync(page, "320 px")];
            await page.SetViewportSizeAsync(view.Width, View.Height);
        }

        return found;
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

    /// <summary>Scheitert mit allen Befunden «critical» und «serious» und allem waagrechten Scrollen dieser Ansicht.</summary>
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
            .AppendLine("Regeln: WCAG 2.0 und 2.1, A und AA, und Best Practices. Befunde «critical» und «serious» lassen die E2E-Tests scheitern, ebenso waagrechtes Scrollen. Die Bilder je Zustand und Ansicht stehen im Artefakt «bilder».")
            .AppendLine()
            .AppendLine("| Ansicht | Zustand | critical | serious | moderate | minor | offen |")
            .AppendLine("|---|---|---|---|---|---|---|");
        foreach (var check in Checks)
        {
            report.AppendLine(
                $"| {check.View} | {check.State} | {check.Count("critical")} | {check.Count("serious")} | {check.Count("moderate")} | {check.Count("minor")} | {check.Incomplete.Length} |");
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
        report.AppendLine().AppendLine("### Waagrechtes Scrollen (200 % Schrift, 320 px)").AppendLine();
        report.AppendLine(overflow.Count == 0 ? "Keines." : string.Join(Environment.NewLine, overflow));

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

    private sealed record Check(string Test, string View, string State, AxeResultItem[] Violations, AxeResultItem[] Incomplete, string[] Overflow)
    {
        public int Count(string impact) => Violations.Count(violation => violation.Impact == impact);
    }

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
