using System.Text;

using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// axe-Prüfung aller Seiten (Task 5.4; spec.md, Abschnitt 6; Entscheidungsprotokoll vom 2026-12-15): die vier
/// Inhaltsseiten und die beiden Fehlerseiten, die Zustände des Fragebogens und die Auswertung mit Meldeformular und
/// Checkliste, je auf 390 px hell, 390 px dunkel und 1280 px hell. Geprüft werden die Regeln für WCAG 2.0 und 2.1, A und
/// AA, und die Best Practices. Befunde «critical» und «serious» lassen den Test scheitern; alle Befunde stehen im Bericht
/// TestResults/e2e/barrierefreiheit.md.
/// </summary>
public sealed class AccessibilityTests(StackFixture stack, ITestOutputHelper output)
{
    public const string ReportPath = "TestResults/e2e/barrierefreiheit.md";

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

    public static TheoryData<string> Views => [.. View.All.Select(view => view.Name)];

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Content_and_error_pages_have_no_serious_findings(string view)
    {
        var (context, page) = await OpenAsync(view);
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

        AssertNoBlockingFindings(view);
    }

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Questionnaire_has_no_serious_findings(string view)
    {
        var (context, page) = await OpenAsync(view);
        await using var _ = context;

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

        var help = page.Locator("details.help").First;
        await help.Locator("summary").ClickAsync();
        await Expect(help).ToHaveAttributeAsync("open", string.Empty);
        await CheckAsync(page, view, "Hilfetext offen");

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

        AssertNoBlockingFindings(view);
    }

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Evaluation_feedback_form_and_checklist_have_no_serious_findings(string view)
    {
        RequireDrafts(stack);
        var (context, page) = await OpenAsync(view);
        await using var _ = context;

        await OpenReferenceEvaluationAsync(page);
        await OpenAllDetailsAsync(page);
        await CheckAsync(page, view, "Auswertung, alle Details offen");

        // Das Meldeformular mit der Fehlermeldung für leeren Text; abgeschickt wird nichts.
        var card = page.Locator("section.evaluation article.result-card").First;
        await card.Locator(".feedback > button").ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Senden", Exact = true }).ClickAsync();
        await Expect(card.Locator("textarea")).ToHaveAttributeAsync("aria-invalid", "true");
        await CheckAsync(page, view, "Meldeformular mit Fehlermeldung");

        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.Locator("section.print-checklist")).ToBeVisibleAsync();
        await CheckAsync(page, view, "Checkliste");

        AssertNoBlockingFindings(view);
    }

    private async Task<(IBrowserContext Context, IPage Page)> OpenAsync(string name)
    {
        var view = View.All.Single(candidate => candidate.Name == name);
        var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = view.Width, Height = 900 },
            ColorScheme = view.Scheme,
        });
        return (context, await context.NewPageAsync());
    }

    private static Task OpenAllDetailsAsync(IPage page) =>
        page.EvaluateAsync("() => document.querySelectorAll('details').forEach(details => details.open = true)");

    private async Task CheckAsync(IPage page, string view, string state)
    {
        var result = await page.RunAxe(Options);
        var check = new Check(TestContext.Current.Test?.TestDisplayName ?? string.Empty, view, state, result.Violations, result.Incomplete);
        lock (Checks)
        {
            Checks.Add(check);
            WriteReport();
        }

        foreach (var violation in check.Violations)
        {
            output.WriteLine($"{view} · {state}: {violation.Impact} {violation.Id} ({violation.Nodes.Length}) {violation.Help}");
        }
    }

    /// <summary>Scheitert mit allen Befunden «critical» und «serious» dieser Ansicht, mit Regel, Stelle und Markup.</summary>
    private void AssertNoBlockingFindings(string view)
    {
        var test = TestContext.Current.Test?.TestDisplayName ?? string.Empty;
        List<string> blocking;
        lock (Checks)
        {
            blocking = [.. (
                from check in Checks
                where check.Test == test && check.View == view
                from violation in check.Violations
                where Blocking.Contains(violation.Impact)
                from node in violation.Nodes
                select $"{check.State}: {violation.Impact} {violation.Id} – {violation.Help}{Environment.NewLine}  {node.Target} {node.Html}")];
        }

        Assert.True(blocking.Count == 0, string.Join(Environment.NewLine, blocking));
    }

    /// <summary>Schreibt alle Prüfungen bisher: je Ansicht und Zustand die Befunde nach Schweregrad und die offenen Prüfungen.</summary>
    private static void WriteReport()
    {
        var report = new StringBuilder()
            .AppendLine("## Barrierefreiheit (axe)")
            .AppendLine()
            .AppendLine("Regeln: WCAG 2.0 und 2.1, A und AA, und Best Practices. Befunde «critical» und «serious» lassen die E2E-Tests scheitern.")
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

        var path = RepositoryLayout.PathOf(ReportPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, report.ToString());
    }

    private sealed record Check(string Test, string View, string State, AxeResultItem[] Violations, AxeResultItem[] Incomplete)
    {
        public int Count(string impact) => Violations.Count(violation => violation.Impact == impact);
    }

    private sealed record View(string Name, int Width, ColorScheme Scheme)
    {
        public static readonly View[] All =
        [
            new("390 px hell", 390, ColorScheme.Light),
            new("390 px dunkel", 390, ColorScheme.Dark),
            new("1280 px hell", 1280, ColorScheme.Light),
        ];
    }
}
