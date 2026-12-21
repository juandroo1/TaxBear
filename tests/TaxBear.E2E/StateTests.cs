using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Zustand des Fragebogens: übersteht statische Seiten und Reloads und gilt pro Tab
/// (AK-2.6; plan.md, Abschnitt 1, «Render-Modi, Zustand und Requests»).
/// </summary>
public sealed class StateTests(StackFixture stack)
{
    /// <summary>Ein Stand von vor US-4 mitten in der Karte «Haushalt»: Zivilstand beantwortet, Wohnsituation offen.</summary>
    private const string OldHousehold = """{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"marital_status":"single","persons":[{}]}}""";

    /// <summary>Der vollständige Referenzfall, wie ihn TaxBear vor US-4 gespeichert hat; TaxBear.Web.Tests prüft ihn auch.</summary>
    private const string OldReferenceStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026-vor-us4.json";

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
        await ExpectStepAsync(page, "Haushalt, Frage 1 von 4");

        await page.ReloadAsync();
        await ExpectStepAsync(page, "Haushalt, Frage 1 von 4");
        await Zurueck(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();
        await Zurueck(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 2 von 3");
        await Zurueck(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 1 von 3");
        await Expect(page.Locator("#q-wohnsitz-household-true")).ToBeCheckedAsync();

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

        // Ein anderer gültiger Eintrag im sessionStorage: Steht der Fragebogen danach weiter bei «Haushalt», kam der
        // Zustand aus dem Arbeitsspeicher der weiterlaufenden WebAssembly-Laufzeit.
        await page.EvaluateAsync(
            "() => sessionStorage.setItem('taxbear.fragebogen', JSON.stringify({ version: 1, taxYear: 2026, "
            + "position: 'steuerpflicht@household#wohnsitz', visited: [], answers: { persons: [{}] } }))");
        await Link(page, "Zum Fragebogen").ClickAsync();

        await ExpectStepAsync(page, "Haushalt, Frage 1 von 4");
        Assert.Equal("gleiches Dokument", await page.EvaluateAsync<string>("() => window.taxbearProbe"));
    }

    /// <summary>
    /// AK-2.6: Mit dem Kästchen übersteht der Fortschritt das Schliessen des Tabs; ein neuer Tab macht dort weiter. Ohne
    /// Kreuz ist der Eintrag im localStorage weg, und ein weiterer Tab beginnt neu.
    /// </summary>
    [Fact]
    public async Task Progress_saved_on_the_device_continues_in_a_new_tab_until_the_box_is_unticked()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await Expect(SaveBox(page)).Not.ToBeCheckedAsync();
        await SaveBox(page).CheckAsync();
        await AnswerSteuerpflichtAsync(page);
        Assert.Contains("\"position\":\"haushalt@household#zivilstand\"", await StoredAsync(page, "localStorage"), StringComparison.Ordinal);
        await page.CloseAsync();

        var newTab = await context.NewPageAsync();
        await newTab.GotoAsync("/fragebogen");
        await ExpectStepAsync(newTab, "Haushalt, Frage 1 von 4");
        await Expect(SaveBox(newTab)).ToBeCheckedAsync();
        await SaveBox(newTab).UncheckAsync();
        await Expect(SaveBox(newTab)).Not.ToBeCheckedAsync();
        Assert.Null(await StoredAsync(newTab, "localStorage"));
        Assert.NotNull(await StoredAsync(newTab, "sessionStorage"));

        var thirdTab = await context.NewPageAsync();
        await thirdTab.GotoAsync("/fragebogen");
        await StartAsync(thirdTab, stack);
        await Expect(thirdTab.Locator("#q-wohnsitz-household-true")).Not.ToBeCheckedAsync();
    }

    /// <summary>AK-2.6: «Daten löschen» leert nach der Rückfrage beide Speicher; auch ein Reload bringt nichts zurück.</summary>
    [Fact]
    public async Task Delete_data_clears_both_storages()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await SaveBox(page).CheckAsync();
        await AnswerSteuerpflichtAsync(page);

        await Button(page, "Daten löschen").ClickAsync();
        await Expect(page.GetByText("Alle deine Antworten löschen, in diesem Tab und auf diesem Gerät? Das lässt sich nicht rückgängig machen.")).ToBeFocusedAsync();
        await Button(page, "Ja, löschen").ClickAsync();

        await Expect(page.Locator("main").GetByRole(AriaRole.Status)).ToHaveTextAsync("Deine Antworten sind gelöscht.");
        await ExpectStepAsync(page, FirstStep(stack.OfferedTaxYears));
        await Expect(Question(page)).ToBeFocusedAsync();
        await Expect(SaveBox(page)).Not.ToBeCheckedAsync();
        Assert.Null(await StoredAsync(page, "sessionStorage"));
        Assert.Null(await StoredAsync(page, "localStorage"));

        await page.ReloadAsync();
        await StartAsync(page, stack);
        await Expect(page.Locator("#q-wohnsitz-household-true")).Not.ToBeCheckedAsync();
        await Expect(SaveBox(page)).Not.ToBeCheckedAsync();
    }

    /// <summary>Blockiert der Browser die Website-Daten, werfen sessionStorage und localStorage; der Fragebogen läuft trotzdem.</summary>
    [Fact]
    public async Task Without_storage_the_questionnaire_runs_in_memory()
    {
        await using var context = await stack.NewContextAsync();
        await context.AddInitScriptAsync(NoStorageScript);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");

        await Expect(page.GetByText("Dein Browser lässt TaxBear keine Daten speichern. Deine Antworten gehen verloren, wenn du die Seite neu lädst oder schliesst.")).ToBeVisibleAsync();
        await StartAsync(page, stack);
        await AnswerSteuerpflichtAsync(page);
        await Expect(SaveBox(page)).ToHaveCountAsync(0);
        await Zurueck(page).ClickAsync();
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();
    }

    /// <summary>
    /// Spec 002, AK-4.6: Ein Stand von vor US-4 bleibt gültig, im localStorage wie im sessionStorage. Mitten in einer Karte
    /// öffnet der Fragebogen deren erste Frage ohne Antwort, ohne Antworten zu verlieren; der vollständige Referenzfall
    /// öffnet die Auswertung wie vorher (Plan 002, Entscheidungsprotokoll vom 2026-12-21).
    /// </summary>
    [Fact]
    public async Task A_state_from_before_one_question_per_step_stays_valid()
    {
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await page.EvaluateAsync("state => localStorage.setItem('taxbear.fragebogen', state)", OldHousehold);

        await Link(page, "Zum Fragebogen").ClickAsync();

        await ExpectStepAsync(page, "Haushalt, Frage 2 von 4");
        await Expect(SaveBox(page)).ToBeCheckedAsync();
        await Zurueck(page).ClickAsync();
        await ExpectStepAsync(page, "Haushalt, Frage 1 von 4");
        await Expect(page.Locator("#q-zivilstand-household-single")).ToBeCheckedAsync();

        RequireDrafts(stack);
        await using var other = await stack.NewContextAsync();
        var reference = await other.NewPageAsync();
        await reference.GotoAsync("/");
        await reference.EvaluateAsync(
            "state => sessionStorage.setItem('taxbear.fragebogen', state)",
            await File.ReadAllTextAsync(RepositoryLayout.PathOf(OldReferenceStatePath), TestContext.Current.CancellationToken));

        await Link(reference, "Zum Fragebogen").ClickAsync();

        await Expect(Card(reference, "Deine Auswertung")).ToBeVisibleAsync();
    }

}
