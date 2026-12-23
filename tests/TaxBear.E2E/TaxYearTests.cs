using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Die Wahl des Steuerjahrs im Browser (Task 4.3; AK-2.8; Entscheidungsprotokoll vom 2026-12-14): Bietet der Stack mehrere
/// Steuerjahre an, wählt die Person zuerst das Steuerjahr und kann es später ändern; ihre Antworten bleiben. Kein Request
/// verrät die Wahl: Der Browser lädt Index und Kataloge aller angebotenen Steuerjahre je einmal, danach nur die
/// Nachrichten für die Nutzungszahlen, die das Steuerjahr nicht enthalten (Task 5.3; Entscheidungsprotokoll vom 2026-12-15).
/// Seit Task 001/1.11b bietet der Stack im Demo-Modus 2026 und 2027 an; bietet er nur eines an, spielt SecondTaxYear das
/// zweite im Browser ein (Spec 002, Task 1.1).
/// </summary>
public sealed class TaxYearTests(StackFixture stack)
{
    /// <summary>Ein Steuerjahr, wie der Stack es heute anbietet: kein Schritt zum Steuerjahr, oben das Jahr ohne «Steuerjahr ändern».</summary>
    [Fact]
    public async Task With_one_tax_year_the_questionnaire_starts_without_the_choice()
    {
        Assert.SkipWhen(stack.OfferedTaxYears.Count > 1, "Der Stack bietet mehrere Steuerjahre an.");
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/fragebogen");

        await ExpectStepAsync(page, "Steuerpflicht, Frage 1 von 3");
        await Expect(page.Locator("[id^='steuerjahr-']")).ToHaveCountAsync(0);
        await Expect(TaxYearHead(page)).ToHaveTextAsync($"Steuerjahr {stack.OfferedTaxYears[0]}");
        await Expect(Button(page, "Steuerjahr ändern")).ToHaveCountAsync(0);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    [Fact]
    public async Task Tax_year_comes_first_can_be_changed_and_no_request_reveals_it()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        var years = await SecondTaxYear.RouteAsync(page, stack);
        await page.GotoAsync("/fragebogen");

        // Zuerst die Wahl; jedes angebotene Steuerjahr ist eine Option, noch keine gewählt.
        await ExpectStepAsync(page, "Steuerjahr");
        foreach (var year in years)
        {
            await Expect(page.Locator($"#steuerjahr-{year}")).Not.ToBeCheckedAsync();
        }

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var loaded = observer.RequestUrls.Count;
        await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(TaxYearHead(page)).ToContainTextAsync($"Steuerjahr {TaxYear}");
        await AnswerSteuerpflichtAsync(page);

        // Zu einem anderen Steuerjahr wechseln: oben steht es, der Schritt zum Steuerjahr kennt die Wahl. Jedes angebotene
        // Steuerjahr hat Fragekarten (Spec 002, AK-1.3), «Weiter» führt also zu einer Frage.
        var other = years.First(year => year != TaxYear);
        await Button(page, "Steuerjahr ändern").ClickAsync();
        await ExpectStepAsync(page, "Steuerjahr");
        await Expect(page.Locator($"#steuerjahr-{TaxYear}")).ToBeCheckedAsync();
        await page.Locator($"#steuerjahr-{other}").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(TaxYearHead(page)).ToContainTextAsync($"Steuerjahr {other}");
        await Expect(StepPosition(page)).Not.ToHaveTextAsync("Steuerjahr");
        await Expect(ScriptPlayer.EvaluationHeading(page)).ToHaveCountAsync(0);

        // Zurück zu 2026: «Weiter» führt zur ersten Frage, die Antworten zur Steuerpflicht sind noch da.
        await Button(page, "Steuerjahr ändern").ClickAsync();
        await Expect(page.Locator($"#steuerjahr-{other}")).ToBeCheckedAsync();
        await page.Locator($"#steuerjahr-{TaxYear}").CheckAsync();
        await Weiter(page).ClickAsync();
        await Expect(TaxYearHead(page)).ToContainTextAsync($"Steuerjahr {TaxYear}");
        await ExpectStepAsync(page, "Steuerpflicht, Frage 1 von 3");
        await Expect(page.Locator("#q-wohnsitz-household-true")).ToBeCheckedAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 2 von 3");
        await Expect(page.Locator("#q-ganzes-jahr-household-true")).ToBeCheckedAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();

        // Nach der Wahl nur die Nachricht «started» nach dem ersten «Weiter», gleich für jedes Steuerjahr.
        await observer.WaitForUsageEventsAsync(1);
        Assert.Equal([Started], observer.UsageEvents);
        Assert.True(
            observer.RequestUrls.Skip(loaded).All(PageObserver.IsUsage),
            $"Nach der Wahl hat der Browser Requests geschickt: {string.Join(", ", observer.RequestUrls.Skip(loaded))}");
        Assert.Equal([.. CatalogRequests(years), StackFixture.UsagePath], observer.ApiPaths);
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>Oben im Fragebogen: «Steuerjahr 2026» und, wenn es mehrere gibt, «Steuerjahr ändern».</summary>
    private static ILocator TaxYearHead(IPage page) => page.Locator(".tax-year > span");
}
