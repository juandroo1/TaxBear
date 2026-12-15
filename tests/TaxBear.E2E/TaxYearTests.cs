using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Die Wahl des Steuerjahrs im Browser (Task 4.3; AK-2.8; Entscheidungsprotokoll vom 2026-12-14): Bietet der Stack mehrere
/// Steuerjahre an, wählt die Person zuerst das Steuerjahr und kann es später ändern; ihre Antworten bleiben. Kein Request
/// verrät die Wahl: Der Browser lädt Index und Kataloge aller angebotenen Steuerjahre je einmal, danach nur die
/// Nachrichten für die Nutzungszahlen, die das Steuerjahr nicht enthalten (Task 5.3; Entscheidungsprotokoll vom 2026-12-15).
/// </summary>
public sealed class TaxYearTests(StackFixture stack)
{
    [Fact]
    public async Task Tax_year_comes_first_can_be_changed_and_no_request_reveals_it()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/fragebogen");

        if (stack.OfferedTaxYears.Count == 1)
        {
            // Nur ein Steuerjahr: keine Karte zum Steuerjahr, oben das Jahr ohne «Steuerjahr ändern».
            await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
            await Expect(Card(page, "Steuerjahr")).ToHaveCountAsync(0);
            await Expect(TaxYearHead(page)).ToHaveTextAsync($"Steuerjahr {stack.OfferedTaxYears[0]}");
            await Expect(Button(page, "Steuerjahr ändern")).ToHaveCountAsync(0);
            Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
            return;
        }

        // Zuerst die Wahl; jedes angebotene Steuerjahr ist eine Option, noch keine gewählt.
        await Expect(Card(page, "Steuerjahr")).ToBeVisibleAsync();
        foreach (var year in stack.OfferedTaxYears)
        {
            await Expect(page.Locator($"#steuerjahr-{year}")).Not.ToBeCheckedAsync();
        }

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var loaded = observer.RequestUrls.Count;
        await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(TaxYearHead(page)).ToContainTextAsync($"Steuerjahr {TaxYear}");
        await AnswerSteuerpflichtAsync(page);

        // Zu einem anderen Steuerjahr wechseln: oben steht es, die Karte zum Steuerjahr kennt die Wahl.
        var other = stack.OfferedTaxYears.First(year => year != TaxYear);
        await Button(page, "Steuerjahr ändern").ClickAsync();
        await Expect(Card(page, "Steuerjahr")).ToBeVisibleAsync();
        await Expect(page.Locator($"#steuerjahr-{TaxYear}")).ToBeCheckedAsync();
        await page.Locator($"#steuerjahr-{other}").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(TaxYearHead(page)).ToContainTextAsync($"Steuerjahr {other}");

        // Solange das andere Steuerjahr keine Fragen hat, führt «Weiter» direkt zu seiner Auswertung, und das zählt als
        // «completed» (Entscheidungsprotokoll vom 2026-12-15, Task 5.3).
        var reachedEvaluation = await ScriptPlayer.EvaluationHeading(page).IsVisibleAsync();

        // Zurück zu 2026: Die Antworten auf der Karte «Steuerpflicht» sind noch da.
        await Button(page, "Steuerjahr ändern").ClickAsync();
        await Expect(page.Locator($"#steuerjahr-{other}")).ToBeCheckedAsync();
        await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
        await Expect(TaxYearHead(page)).ToContainTextAsync($"Steuerjahr {TaxYear}");
        await Expect(page.Locator("#q-wohnsitz-household-true")).ToBeCheckedAsync();
        await Expect(page.Locator("#q-ganzes-jahr-household-true")).ToBeCheckedAsync();
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();

        // Nach der Wahl nur die Nachrichten für die Nutzungszahlen: «started» nach dem ersten «Weiter» und «completed», wenn
        // der Wechsel direkt zur Auswertung führte; beide gleich für jedes Steuerjahr.
        string[] usage = reachedEvaluation ? [Started, Completed] : [Started];
        await observer.WaitForUsageEventsAsync(usage.Length);
        Assert.Equal(usage, observer.UsageEvents);
        Assert.True(
            observer.RequestUrls.Skip(loaded).All(PageObserver.IsUsage),
            $"Nach der Wahl hat der Browser Requests geschickt: {string.Join(", ", observer.RequestUrls.Skip(loaded))}");
        Assert.Equal([.. CatalogRequests(stack), .. usage.Select(_ => StackFixture.UsagePath)], observer.ApiPaths);
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>Oben im Fragebogen: «Steuerjahr 2026» und, wenn es mehrere gibt, «Steuerjahr ändern».</summary>
    private static ILocator TaxYearHead(IPage page) => page.Locator(".tax-year > span");
}
