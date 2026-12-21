using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>Bedienung nur mit der Tastatur auf Smartphone-Breite (CLAUDE.md, Barrierefreiheit; spec.md, Abschnitt 6).</summary>
public sealed class KeyboardTests(StackFixture stack)
{
    [Fact]
    public async Task Start_page_and_questionnaire_work_with_the_keyboard_at_390_px()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();

        // Mit zwei Steuerjahren, damit auch der Schritt zum Steuerjahr dabei ist; bis Task 001/1.11 eingespielt.
        var years = await SecondTaxYear.RouteAsync(page, stack);
        await page.GotoAsync("/");
        await AssertNoHorizontalScrollingAsync(page);

        await TabToAsync(page, "Zum Fragebogen");
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, "Steuerjahr");
        await AssertNoHorizontalScrollingAsync(page);
        await TabToAsync(page, $"steuerjahr-{TaxYear}");
        await page.Keyboard.PressAsync("Space");
        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");

        // Nach jedem Schritt hat die neue Frage den Fokus (Spec 002, AK-4.2).
        await ExpectStepAsync(page, "Steuerpflicht, Frage 1 von 3");
        await Expect(Question(page)).ToBeFocusedAsync();
        await AssertNoHorizontalScrollingAsync(page);

        // Ohne Antworten: Die Zusammenfassung der Hinweise bekommt den Fokus.
        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.Locator(".error-summary")).ToBeFocusedAsync();

        // Ja/Nein mit Leertaste und Pfeiltasten, die Hilfe mit Enter und Escape; der Fokus bleibt auf dem Knopf.
        await TabToAsync(page, "q-wohnsitz-household-true");
        await page.Keyboard.PressAsync("Space");
        await TabToAsync(page, "Warum fragen wir das?");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.Locator(".help-toggle[aria-expanded='true']")).ToBeFocusedAsync();
        await Expect(page.Locator(".help-bubble:visible")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Escape");
        await Expect(page.Locator(".help-bubble:visible")).ToHaveCountAsync(0);
        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, "Steuerpflicht, Frage 2 von 3");
        await Expect(Question(page)).ToBeFocusedAsync();
        await TabToAsync(page, "q-ganzes-jahr-household-true");
        await page.Keyboard.PressAsync("Space");
        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await TabToAsync(page, "q-quellensteuer-household-true");
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();

        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, "Haushalt, Frage 1 von 4");
        await Expect(Question(page)).ToBeFocusedAsync();
        await Expect(Question(page)).ToHaveTextAsync("Wie ist dein bzw. euer Zivilstand Ende 2026?");
        await AssertNoHorizontalScrollingAsync(page);

        await TabToAsync(page, "Zurück");
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, "Steuerpflicht, Frage 3 von 3");
        await Expect(Question(page)).ToBeFocusedAsync();
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();

        // «Deine Daten»: das Kästchen mit der Leertaste, «Daten löschen» mit Enter; «Abbrechen» gibt den Fokus zurück.
        await TabToAsync(page, "fortschritt-speichern");
        await page.Keyboard.PressAsync("Space");
        await Expect(page.Locator("#fortschritt-speichern")).ToBeCheckedAsync();
        await TabToAsync(page, "Daten löschen");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.Locator(".delete-question")).ToBeFocusedAsync();
        await AssertNoHorizontalScrollingAsync(page);
        await TabToAsync(page, "Abbrechen");
        await page.Keyboard.PressAsync("Enter");
        await Expect(Button(page, "Daten löschen")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await TabToAsync(page, "Ja, löschen");
        await page.Keyboard.PressAsync("Enter");

        // Von vorn, mit zwei Steuerjahren also beim Steuerjahr; die Frage hat den Fokus.
        await ExpectStepAsync(page, FirstStep(years));
        await Expect(Question(page)).ToBeFocusedAsync();
        await Expect(page.Locator("#fortschritt-speichern")).Not.ToBeCheckedAsync();

        await TabToAsync(page, "Zur Startseite");
        await page.Keyboard.PressAsync("Enter");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Spec 002, AK-4.5: Tab folgt der Anzeige der Knöpfe. Von der Frage des Schritts geht es zu «Zur Auswertung», «Zurück»
    /// und «Weiter», danach zu «Deine Daten»; Umschalt+Tab geht denselben Weg zurück. Die Eingabetaste in einem Feld löst
    /// «Weiter» aus, nicht «Zur Auswertung» oder «Zurück», obwohl «Weiter» zuletzt steht; die nächste Frage bekommt den
    /// Fokus (AK-4.2). Geprüft beim Nettolohn des Referenzfalls, wo alle drei Knöpfe stehen.
    /// </summary>
    [Fact]
    public async Task Tab_follows_the_buttons_and_enter_in_a_field_continues()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        await OpenReferenceStepAsync(page, "erwerb@person:1#nettolohn", "Erwerb und Pensionskasse, Frage 2 von 8");

        var toEvaluation = Button(page, "Zur Auswertung");
        await toEvaluation.FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        Assert.True(
            await page.EvaluateAsync<bool>("() => document.activeElement.closest('form.card-step .question') !== null"),
            "Vor «Zur Auswertung» steht nicht die Frage des Schritts.");

        ILocator[] forward = [toEvaluation, Zurueck(page), Weiter(page), SaveBox(page)];
        foreach (var target in forward)
        {
            await page.Keyboard.PressAsync("Tab");
            await Expect(target).ToBeFocusedAsync();
        }

        foreach (var target in Enumerable.Reverse(forward).Skip(1))
        {
            await page.Keyboard.PressAsync("Shift+Tab");
            await Expect(target).ToBeFocusedAsync();
        }

        await page.Locator("#q-nettolohn-person-1").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, "Erwerb und Pensionskasse, Frage 3 von 8");
        await Expect(Question(page)).ToBeFocusedAsync();
    }
}
