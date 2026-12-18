using System.Text;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Die Auswertung im Browser (Task 4.1; AK-3.1 bis AK-3.5): aus dem gespeicherten Stand des Referenzfalls, auf 390 px ohne
/// horizontales Scrollen, die Angaben mit der Tastatur aufklappbar, mit dem Ort in der Steuererklärung und in TaxMe-Online
/// (Task 7.6 und 7.6b), ohne CSP-Verstösse und ohne weitere Requests an die API; dazu die Tipps fürs nächste Jahr mit ihren Quellen
/// (Task 4.1b) und die Checkliste zum Drucken (Task 4.2). Den ganzen Fragebogen mit Personas bis zur Auswertung gehen die
/// Tests aus Task 4.3 durch.
/// </summary>
public sealed class EvaluationTests(StackFixture stack)
{
    [Fact]
    public async Task Evaluation_opens_from_the_stored_state_and_works_with_the_keyboard_at_390_px()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenReferenceEvaluationAsync(page);

        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Wahrscheinlich möglich", Exact = true, Level = 3 })).ToBeVisibleAsync();
        await Expect(Card(page, "Deine Antworten")).ToBeVisibleAsync();
        await AssertNoHorizontalScrollingAsync(page);

        // Die Angaben zum ersten Abzug mit Enter aufklappen; die Links der Quellen öffnen einen neuen Tab.
        await TabToAsync(page, "Bedingungen, Belege und Quellen");
        await page.Keyboard.PressAsync("Enter");
        var details = page.Locator("details.result-details[open]");
        await Expect(details).ToHaveCountAsync(1);
        var link = details.Locator(".source-list a").First;
        await Expect(link).ToHaveAttributeAsync("target", "_blank");
        await Expect(link).ToHaveAttributeAsync("rel", "noopener noreferrer");

        // Der Ort in der Steuererklärung und der in TaxMe-Online stehen getrennt (AK-3.2). Nur der Ort in der Steuererklärung
        // nennt das Jahr seiner Vorlage, solange die Wegleitung 2026 fehlt; TaxMe-Online ist schon das von 2026 (Task 7.6b).
        await Expect(details.Locator("h5")).ToContainTextAsync(["Ort in der Steuererklärung", "Ort in TaxMe-Online", "Ziffer in der Veranlagungsverfügung"]);
        await Expect(details.Locator(".location")).ToHaveCountAsync(2);
        await Expect(details.Locator(".location").Nth(1).Locator("li").First).Not.ToBeEmptyAsync();
        await Expect(details.Locator(".location .statement-note")).ToHaveTextAsync(["gemäss Wegleitung 2025"]);
        await Expect(details.Locator(".source-list a", new() { HasText = "TaxMe-Online 2026, Demoversion" }))
            .ToHaveAttributeAsync("href", "https://www.belogin.directories.be.ch/taxme-npo/tmo2026/login/demo.jsf");
        await AssertNoHorizontalScrollingAsync(page);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>
    /// Person 1 im Referenzfall ist angestellt und zahlt nichts in die Säule 3a ein: je ein Tipp zu den Beiträgen und zum
    /// Einkauf. Die Quellen einer Tippkarte lassen sich mit der Tastatur aufklappen.
    /// </summary>
    [Fact]
    public async Task Tips_for_next_year_show_their_sources_with_the_keyboard()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenReferenceEvaluationAsync(page);

        var tips = page.Locator("section.result-group", new() { Has = page.GetByRole(AriaRole.Heading, new() { Name = "Tipp fürs nächste Jahr", Exact = true, Level = 3 }) });
        await Expect(tips.GetByRole(AriaRole.Heading, new() { Level = 4 })).ToHaveTextAsync(["Beiträge an die Säule 3a", "Einkauf in die Säule 3a (Nachzahlung)"]);
        await Expect(tips.Locator(".tip-list li")).ToHaveCountAsync(2);
        await Expect(tips.Locator("details.result-details")).ToHaveCountAsync(2);

        await TabToAsync(page, "Quellen", maxTabs: 100);
        await page.Keyboard.PressAsync("Enter");
        var details = tips.Locator("details.result-details[open]");
        await Expect(details).ToHaveCountAsync(1);
        var link = details.Locator(".source-list a").First;
        await Expect(link).ToHaveAttributeAsync("target", "_blank");
        await Expect(link).ToHaveAttributeAsync("rel", "noopener noreferrer");
        await AssertNoHorizontalScrollingAsync(page);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>
    /// AK-4.1 und AK-4.2 (Task 4.2): Die Checkliste ersetzt mit der Tastatur die Auswertung, ohne Request. «Drucken oder als
    /// PDF speichern» öffnet das Druckfenster, ein Beleg lässt sich mit der Leertaste abhaken, und zurück liegt der Fokus
    /// wieder auf dem Knopf; die Haken bleiben. Gedruckt wird nur die Checkliste; Chromium macht daraus ein PDF im Format A4.
    /// </summary>
    [Fact]
    public async Task Checklist_opens_with_the_keyboard_and_prints_only_itself()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });

        // Das Druckfenster hielte den Test an; der Test zählt nur, wie oft die Checkliste es öffnet.
        await context.AddInitScriptAsync("window.print = () => { window.taxbearPrints = (window.taxbearPrints ?? 0) + 1; };");
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenReferenceEvaluationAsync(page);
        var titles = await page.Locator("section.evaluation h4").AllTextContentsAsync();
        Assert.NotEmpty(titles);

        await TabToAsync(page, "Checkliste zum Drucken");
        await page.Keyboard.PressAsync("Enter");

        var checklist = page.Locator("section.print-checklist");
        await Expect(checklist.GetByRole(AriaRole.Heading, new() { Name = "Checkliste für deine Steuererklärung", Exact = true, Level = 2 })).ToBeFocusedAsync();
        await Expect(page).ToHaveTitleAsync("Checkliste Steuerjahr 2026 – TaxBear");
        await Expect(checklist.Locator(".print-checklist-year")).ToHaveTextAsync("Steuerjahr 2026 (Steuererklärung 2027)");
        await Expect(checklist.Locator("h4")).ToHaveTextAsync(titles);
        await Expect(page.Locator("section.evaluation, section.overview")).ToHaveCountAsync(0);
        await AssertNoHorizontalScrollingAsync(page);

        await page.Keyboard.PressAsync("Tab");
        await Expect(Button(page, "Drucken oder als PDF speichern")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        Assert.Equal(1, await page.EvaluateAsync<int>("() => window.taxbearPrints ?? 0"));

        var box = checklist.Locator(".document-checks input").First;
        await TabToAsync(page, await box.GetAttributeAsync("id") ?? "?", maxTabs: 60);
        await page.Keyboard.PressAsync("Space");
        await Expect(box).ToBeCheckedAsync();

        // Gedruckt wird nur die Checkliste, mit dem Haken und im Demo-Modus mit ihrem Hinweis (Spec 002, AK-1.2), ohne Kopf,
        // Knöpfe, «Deine Daten», Fussleiste (Task 5.1) und Kopfzeile mit dem Hinweis auf die Demo (Task 5.4).
        var demo = checklist.Locator("p.notice-box-demo");
        await Expect(demo).ToHaveTextAsync("Demo: Diese Checkliste beruht auf Angaben, die noch nicht geprüft sind.");
        await Expect(page.Locator("footer.site-footer")).ToBeVisibleAsync();
        await Expect(page.Locator("header.site-header")).ToBeVisibleAsync();
        await page.EmulateMediaAsync(new() { Media = Media.Print });
        await Expect(page.Locator("footer.site-footer")).ToBeHiddenAsync();
        await Expect(page.Locator("header.site-header")).ToBeHiddenAsync();
        await Expect(page.Locator("h1")).ToBeHiddenAsync();
        await Expect(page.Locator(".questionnaire-head")).ToBeHiddenAsync();
        await Expect(page.Locator(".data-controls")).ToBeHiddenAsync();
        await Expect(checklist.Locator(".step-buttons")).ToBeHiddenAsync();
        await Expect(checklist.Locator("h2")).ToBeVisibleAsync();
        await Expect(demo).ToBeVisibleAsync();
        await Expect(page.Locator("header.site-header p.notice-demo")).ToBeHiddenAsync();
        await Expect(box).ToBeCheckedAsync();
        await AssertNoHorizontalScrollingAsync(page);
        var pdf = await page.PdfAsync(new() { Format = "A4" });
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        await page.EmulateMediaAsync(new() { Media = Media.Screen });

        await TabToAsync(page, "Zurück zur Auswertung", maxTabs: 60, backwards: true);
        await page.Keyboard.PressAsync("Enter");
        await Expect(Button(page, "Checkliste zum Drucken")).ToBeFocusedAsync();
        await Expect(page).ToHaveTitleAsync("Fragebogen – TaxBear");
        await Expect(Card(page, "Deine Antworten")).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("Enter");
        await Expect(checklist.Locator(".document-checks input").First).ToBeCheckedAsync();

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }
}
