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

        // Mit zwei Steuerjahren, damit auch die Karte zum Steuerjahr dabei ist; bis Task 001/1.11 eingespielt.
        await SecondTaxYear.RouteAsync(page, stack);
        await page.GotoAsync("/");
        await AssertNoHorizontalScrollingAsync(page);

        await TabToAsync(page, "Zum Fragebogen");
        await page.Keyboard.PressAsync("Enter");
        await Expect(Card(page, "Steuerjahr")).ToBeVisibleAsync();
        await AssertNoHorizontalScrollingAsync(page);
        await TabToAsync(page, $"steuerjahr-{TaxYear}");
        await page.Keyboard.PressAsync("Space");
        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");

        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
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
        await TabToAsync(page, "q-ganzes-jahr-household-true");
        await page.Keyboard.PressAsync("Space");
        await TabToAsync(page, "q-quellensteuer-household-true");
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(page.Locator("#q-quellensteuer-household-false")).ToBeCheckedAsync();

        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");
        await Expect(Card(page, "Haushalt")).ToBeFocusedAsync();
        await AssertNoHorizontalScrollingAsync(page);

        await TabToAsync(page, "Zurück");
        await page.Keyboard.PressAsync("Enter");
        await Expect(Card(page, "Steuerpflicht")).ToBeVisibleAsync();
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
        await Expect(page.Locator(".card-step h2")).ToBeFocusedAsync();
        await Expect(page.Locator("#fortschritt-speichern")).Not.ToBeCheckedAsync();

        await TabToAsync(page, "Zur Startseite");
        await page.Keyboard.PressAsync("Enter");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Spec 002, AK-4.5: Tab folgt der Anzeige der Knöpfe. Von der letzten Frage der Karte geht es zu «Zur Auswertung»,
    /// «Zurück» und «Weiter», danach zu «Deine Daten»; Umschalt+Tab geht denselben Weg zurück. Die Eingabetaste in
    /// einem Feld löst «Weiter» aus, nicht «Zur Auswertung» oder «Zurück», obwohl «Weiter» zuletzt steht. Geprüft auf
    /// der Karte «Erwerb und Pensionskasse» des Referenzfalls, die alle drei Knöpfe hat.
    /// </summary>
    [Fact]
    public async Task Tab_follows_the_buttons_and_enter_in_a_field_continues()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        await OpenReferenceCardAsync(page, "erwerb@person:1", "Erwerb und Pensionskasse");

        var toEvaluation = Button(page, "Zur Auswertung");
        await toEvaluation.FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        Assert.True(
            await page.EvaluateAsync<bool>("() => document.activeElement.closest('form.card-step .question') !== null"),
            "Vor «Zur Auswertung» steht nicht die letzte Frage der Karte.");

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
        await Expect(Card(page, "Arbeitsweg")).ToBeFocusedAsync();
    }
}
