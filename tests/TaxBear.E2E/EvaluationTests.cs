using System.Text;
using System.Text.Json;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Die Auswertung im Browser (Task 4.1; AK-3.1 bis AK-3.5): aus dem gespeicherten Stand des Referenzfalls, auf 390 px ohne
/// horizontales Scrollen, die Angaben mit der Tastatur aufklappbar, mit dem Ort in der Steuererklärung und in TaxMe-Online
/// (Task 7.6 und 7.6b), ohne CSP-Verstösse und ohne weitere Requests an die API; dazu die Tipps fürs nächste Jahr mit ihren Quellen
/// (Task 4.1b) und die Checkliste zum Drucken (Task 4.2). Den ganzen Fragebogen mit Personas bis zur Auswertung gehen die
/// Tests aus Task 4.3 durch.
/// <para>
/// Seit Spec 002 (Task 2.6; Plan 002, Abschnitt 3) sind die Karten zu Beginn zugeklappt und klappen mit Maus und Tastatur
/// auf; die Übersicht der Gruppen führt zum Titel jeder Gruppe, ohne die Adresse zu ändern. Die Checkliste druckt nach den
/// Regeln des Entwurfs (Task 2.7).
/// </para>
/// </summary>
public sealed class EvaluationTests(StackFixture stack)
{
    /// <summary>Ergebniskarten und Tippkarten des Referenzfalls: vier wahrscheinlich möglich, zwei automatisch, zwei Tipps.</summary>
    private const int ReferenceCards = 8;

    private static readonly Dictionary<string, (string Light, string Dark)> Colors =
        Palette.Colors(File.ReadAllText(RepositoryLayout.PathOf(Palette.AppCss)));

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

        // Die erste Karte mit Enter aufklappen, dann ihre Angaben; die Links der Quellen öffnen einen neuen Tab.
        var card = page.Locator("section.evaluation article.result-card").First;
        await TabToAsync(page, await TitleAsync(card));
        await page.Keyboard.PressAsync("Enter");
        await ExpectOpenAsync(card, true);
        await TabToAsync(page, "Bedingungen, Belege und Quellen");
        await page.Keyboard.PressAsync("Enter");
        var details = page.Locator("details.result-details[open]");
        await Expect(details).ToHaveCountAsync(1);
        var link = details.Locator(".source-list a").First;
        await Expect(link).ToHaveAttributeAsync("target", "_blank");
        await Expect(link).ToHaveAttributeAsync("rel", "noopener noreferrer");

        // Der Ort in der Steuererklärung und der in TaxMe-Online stehen getrennt (AK-3.2). Beide folgen der Vorlage des
        // Steuerjahrs, der Wegleitung 2026 (Task 7.1) und TaxMe-Online 2026 (Task 7.6b); ein Vermerk zum Jahr fehlt deshalb.
        await Expect(details.Locator("h5")).ToContainTextAsync(["Ort in der Steuererklärung", "Ort in TaxMe-Online", "Ziffer in der Veranlagungsverfügung"]);
        await Expect(details.Locator(".location")).ToHaveCountAsync(2);
        await Expect(details.Locator(".location").First.Locator("li").First).Not.ToBeEmptyAsync();
        await Expect(details.Locator(".location").Nth(1).Locator("li").First).Not.ToBeEmptyAsync();
        await Expect(details.Locator(".location .statement-note")).ToHaveCountAsync(0);
        await Expect(details.Locator(".source-list a", new() { HasText = "TaxMe-Online 2026, Demoversion" }))
            .ToHaveAttributeAsync("href", "https://www.belogin.directories.be.ch/taxme-npo/tmo2026/login/demo.jsf");
        await AssertNoHorizontalScrollingAsync(page);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>
    /// Spec 002, AK-4.4: die Auswertung vor dem Ende des Fragebogens, aus dem Stand nach «Zur Auswertung» beim Nettolohn.
    /// «Beantworten» führt zur offenen Frage und «Zur Auswertung» von dort zurück; «Zurück» führt zum letzten besuchten
    /// Schritt, «Fragebogen fortsetzen» zur ersten offenen Frage. Nichts davon fragt den Server.
    /// </summary>
    [Fact]
    public async Task The_evaluation_before_the_end_leads_to_the_open_questions()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenEarlyEvaluationAsync(page);
        await Expect(page.Locator(".overview-card .answer-open").First).ToHaveTextAsync("Noch nicht beantwortet");
        await AssertNoHorizontalScrollingAsync(page);

        // Die offene Frage steht im Inhalt der Karte, der zugeklappt verborgen ist; die Karte findet der Test deshalb über
        // den Text, den Knopf erst in der offenen Karte.
        const string OpenQuestion = "Noch nicht beantwortet: Verkehrsmittel für den Arbeitsweg";
        var card = page.Locator("section.evaluation article.result-card", new() { Has = page.Locator(".open-answer", new() { HasText = OpenQuestion }) });
        await card.Locator(".result-card-toggle").ClickAsync();
        await ExpectOpenAsync(card, true);
        var answer = Button(page, "Beantworten: Verkehrsmittel für den Arbeitsweg");
        await Expect(card.Locator(".open-answer", new() { Has = answer })).ToContainTextAsync(OpenQuestion);
        await answer.ClickAsync();
        await ExpectStepAsync(page, "Arbeitsweg");
        await Expect(Question(page)).ToHaveTextAsync("Verkehrsmittel für den Arbeitsweg");

        await page.Locator("#q-verkehrsmittel-person-1-public_transport").CheckAsync();
        await Button(page, "Zur Auswertung").ClickAsync();
        await Expect(ScriptPlayer.EvaluationHeading(page)).ToBeVisibleAsync();
        await Expect(page.Locator(".result-intro .notice-open p")).ToHaveTextAsync(OpenQuestionsNotice);

        await Zurueck(page).ClickAsync();
        await ExpectStepAsync(page, "Arbeitsweg, Frage 1 von 5");
        await Button(page, "Zur Auswertung").ClickAsync();
        await Expect(ScriptPlayer.EvaluationHeading(page)).ToBeVisibleAsync();

        await Button(page, "Fragebogen fortsetzen").ClickAsync();
        await ExpectStepAsync(page, "Erwerb und Pensionskasse, Frage 3 von 8");

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>
    /// Person 1 im Referenzfall ist angestellt und zahlt nichts in die Säule 3a ein: je ein Tipp zu den Beiträgen und zum
    /// Einkauf. Eine Tippkarte und ihre Quellen lassen sich mit der Tastatur aufklappen; zugeklappt zeigt sie keine
    /// Kurzfassung.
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
        await Expect(tips.Locator(".result-glance")).ToHaveCountAsync(0);
        await Expect(tips.Locator(".tip-list li:visible")).ToHaveCountAsync(0);

        var card = tips.Locator("article.result-card").First;
        await TabToAsync(page, await TitleAsync(card), maxTabs: 60);
        await page.Keyboard.PressAsync("Enter");
        await Expect(card.Locator(".result-card-toggle")).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(card.Locator(".tip-list li")).ToBeVisibleAsync();
        await TabToAsync(page, "Quellen");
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
    /// wieder auf dem Knopf; die Haken bleiben, und eine offene Karte ist noch offen (Plan 002, Entscheidungsprotokoll vom
    /// 2026-12-20). Gedruckt wird nur die Checkliste; Chromium macht daraus ein PDF im Format A4.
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
        var card = page.Locator("section.evaluation article.result-card").First;
        await TabToAsync(page, await TitleAsync(card));
        await page.Keyboard.PressAsync("Enter");
        await ExpectOpenAsync(card, true);

        await TabToAsync(page, "Checkliste zum Drucken", backwards: true);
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
        await ExpectOpenAsync(card, true);
        await Expect(page.Locator(".result-card-toggle[aria-expanded='true']")).ToHaveCountAsync(1);

        await page.Keyboard.PressAsync("Enter");
        await Expect(checklist.Locator(".document-checks input").First).ToBeCheckedAsync();

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>
    /// AK-3.8 und AK-2.6 (Spec 002, Task 2.7): Mit «Dunkel» im Umschalter zeigt die Checkliste am Bildschirm die dunklen
    /// Farben, auch wenn das Gerät hell ist; ihre Karten haben Fläche und Schatten, und die Adressen der Quellen fehlen.
    /// Gedruckt ist sie hell, nach den Regeln .is-print des Entwurfs: Hinweise und Karten mit Rahmen statt Flächen und ohne
    /// Schatten, Zellen, Status und Vermerke ohne Fläche, Karten nicht über Seiten getrennt, Grundschrift 15 px. Gedruckt
    /// stehen die Adressen der Quellen, ohne Symbol für den neuen Tab (Plan 002, Entscheidungsprotokoll vom 2026-12-20).
    /// </summary>
    [Fact]
    public async Task Checklist_prints_light_with_frames_and_the_addresses_of_the_sources()
    {
        await using var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 768, Height = 900 },
            ColorScheme = ColorScheme.Light,
        });
        var page = await context.NewPageAsync();
        await OpenReferenceEvaluationAsync(page);
        await page.GetByRole(AriaRole.Group, new() { Name = "Darstellung", Exact = true }).Locator("label").Filter(new() { HasText = "Dunkel" }).ClickAsync();
        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-theme", "dark");
        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.Locator("section.print-checklist")).ToBeVisibleAsync();

        var screen = await page.EvaluateAsync<JsonElement>(ChecklistLook);
        Assert.Equal(Palette.Rgb(Colors["--surface"].Dark), Value(screen, "card", "background"));
        Assert.NotEqual("none", Value(screen, "card", "shadow"));
        Assert.Equal(Palette.Rgb(Colors["--notice"].Dark), Value(screen, "notice", "background"));
        Assert.Equal(Palette.Rgb(Colors["--demo"].Dark), Value(screen, "demo", "background"));
        var sources = screen.GetProperty("urls").GetInt32();
        Assert.True(sources > 0, "Die Checkliste nennt keine Quellen.");
        Assert.Equal(0, screen.GetProperty("visibleUrls").GetInt32());
        Assert.Equal(sources, screen.GetProperty("visibleIcons").GetInt32());

        // Farben wechseln in app.css mit einem Übergang von 150 ms; der Test wartet, bis die Links die Farbe des Drucks haben.
        await page.EmulateMediaAsync(new() { Media = Media.Print });
        await Expect(page.Locator("section.print-checklist .source-list a").First).ToHaveCSSAsync("color", Palette.Rgb(Colors["--text"].Light));
        var print = await page.EvaluateAsync<JsonElement>(ChecklistLook);
        Assert.Equal(Palette.Rgb(Colors["--surface"].Light), Value(print, "body", "background"));
        Assert.Equal(Palette.Rgb(Colors["--text"].Light), Value(print, "body", "color"));
        Assert.Equal("15px", Value(print, "body", "fontSize"));
        foreach (var notice in new[] { "notice", "demo" })
        {
            Assert.Equal("rgba(0, 0, 0, 0)", Value(print, notice, "background"));
            Assert.Equal($"1px solid {Palette.Rgb(Colors["--border"].Light)}", Value(print, notice, "border"));
            Assert.Equal("4px", Value(print, notice, "start"));
        }

        Assert.Equal($"1px solid {Palette.Rgb(Colors["--border"].Light)}", Value(print, "card", "border"));
        Assert.Equal("none", Value(print, "card", "shadow"));
        Assert.Equal("avoid", Value(print, "card", "breakInside"));
        foreach (var part in new[] { "cell", "status", "note" })
        {
            Assert.Equal("rgba(0, 0, 0, 0)", Value(print, part, "background"));
            Assert.Equal($"1px solid {Palette.Rgb(Colors["--line"].Light)}", Value(print, part, "border"));
        }

        Assert.Equal(Palette.Rgb(Colors["--text"].Light), Value(print, "link", "color"));
        Assert.Equal("none", Value(print, "link", "decoration"));
        Assert.Equal(sources, print.GetProperty("visibleUrls").GetInt32());
        Assert.True(print.GetProperty("addresses").GetBoolean(), "Eine gedruckte Adresse ist nicht die Adresse ihres Links.");
        Assert.Equal(0, print.GetProperty("visibleIcons").GetInt32());
        await page.EmulateMediaAsync(new() { Media = Media.Screen });
    }

    /// <summary>
    /// Karten mit der Maus (Spec 002, Task 2.6; Plan 002, Abschnitt 3): Zu Beginn sind alle zu und zeigen Titel, Vermerke und
    /// Kurzfassung. Der Titel klappt auf und wieder zu. Ein Klick sonst auf eine zugeklappte Karte klappt sie auf, ausser er
    /// markiert Text; in einer offenen Karte schliesst nur der Titel. Die Adresse bleibt, und es gibt keinen Request.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task A_click_on_the_title_or_on_a_closed_card_opens_it_but_marking_text_does_not(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenReferenceEvaluationAsync(page);
        var address = page.Url;

        await Expect(page.Locator(".result-card-toggle[aria-expanded='false']")).ToHaveCountAsync(ReferenceCards);
        await Expect(page.Locator(".result-card-body:visible")).ToHaveCountAsync(0);
        var card = page.Locator("section.evaluation article.result-card").First;
        var toggle = card.Locator("h4 > .result-card-toggle");
        await ExpectOpenAsync(card, false);

        await toggle.ClickAsync();
        await ExpectOpenAsync(card, true);
        await toggle.ClickAsync();
        await ExpectOpenAsync(card, false);

        // Text in der Kurzfassung markieren klappt die Karte nicht auf: Danach klappt der Titel sie auf; hätte das Markieren
        // sie aufgeklappt, klappte er sie zu. Maus hinunter und hinauf im selben Element, damit der Browser «click» auslöst.
        var head = card.Locator(".result-glance-head").First;
        await head.ScrollIntoViewIfNeededAsync();
        var box = await head.BoundingBoxAsync();
        Assert.NotNull(box);
        await page.Mouse.MoveAsync(box.X + 1, box.Y + (box.Height / 2));
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(box.X + box.Width - 1, box.Y + (box.Height / 2), new() { Steps = 5 });
        await page.Mouse.UpAsync();
        Assert.NotEmpty(await page.EvaluateAsync<string>("() => String(getSelection())"));
        await toggle.ClickAsync();
        await ExpectOpenAsync(card, true);
        await toggle.ClickAsync();
        await ExpectOpenAsync(card, false);

        // Ein Klick in die Kurzfassung klappt auf. Ein Klick in die offene Karte schliesst sie nicht: Danach klappt der Titel
        // sie zu. Ein Klick auf den Rand der zugeklappten Karte klappt sie wieder auf.
        await page.EvaluateAsync("() => getSelection().removeAllRanges()");
        await card.Locator(".result-glance-row").First.ClickAsync();
        await ExpectOpenAsync(card, true);
        await card.Locator(".result-summary").ClickAsync();
        await toggle.ClickAsync();
        await ExpectOpenAsync(card, false);
        var size = await card.BoundingBoxAsync();
        Assert.NotNull(size);
        await card.ClickAsync(new() { Position = new() { X = size.Width - 6, Y = size.Height / 2 } });
        await ExpectOpenAsync(card, true);
        await Expect(page.Locator(".result-card-toggle[aria-expanded='true']")).ToHaveCountAsync(1);

        await AssertNoHorizontalScrollingAsync(page);
        Assert.Equal(address, page.Url);
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>
    /// Karten mit der Tastatur (Spec 002, Task 2.6; AK-3.2): Der Titel ist ein Knopf in der Überschrift. Enter und Leertaste
    /// klappen auf und zu, der Fokus bleibt auf dem Titel. Zugeklappt trägt die ganze Karte den Fokusrahmen, aufgeklappt der
    /// Titel. Tab führt von Titel zu Titel, ohne den verborgenen Inhalt. Nach dem Neuladen sind alle Karten wieder zu (Plan
    /// 002, Entscheidungsprotokoll vom 2026-12-20).
    /// </summary>
    [Fact]
    public async Task Cards_open_and_close_with_enter_and_space_and_reloading_closes_them()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenReferenceEvaluationAsync(page);

        var cards = page.Locator("section.evaluation article.result-card");
        var card = cards.First;
        var toggle = card.Locator("h4 > .result-card-toggle");
        await TabToAsync(page, await TitleAsync(card));
        await Expect(toggle).ToBeFocusedAsync();
        Assert.Equal(["solid", "none"], await OutlinesAsync(card));

        await page.Keyboard.PressAsync("Enter");
        await ExpectOpenAsync(card, true);
        await Expect(toggle).ToBeFocusedAsync();
        Assert.Equal(["none", "solid"], await OutlinesAsync(card));

        await page.Keyboard.PressAsync("Space");
        await ExpectOpenAsync(card, false);
        await Expect(toggle).ToBeFocusedAsync();
        Assert.Equal(["solid", "none"], await OutlinesAsync(card));

        await page.Keyboard.PressAsync("Tab");
        await Expect(cards.Nth(1).Locator("h4 > .result-card-toggle")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Space");
        await ExpectOpenAsync(cards.Nth(1), true);
        await cards.Last.Locator("h4 > .result-card-toggle").ClickAsync();
        await Expect(page.Locator(".result-card-toggle[aria-expanded='true']")).ToHaveCountAsync(2);

        await page.ReloadAsync();
        await Expect(Card(page, "Deine Auswertung")).ToBeVisibleAsync();
        await Expect(page.Locator(".result-card-toggle")).ToHaveCountAsync(ReferenceCards);
        await Expect(page.Locator(".result-card-toggle[aria-expanded='true']")).ToHaveCountAsync(0);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths.Distinct());
    }

    /// <summary>
    /// Übersicht der Gruppen (Spec 002, AK-3.3; Plan 002, Abschnitt 3): Jeder Knopf nennt Gruppe und Zahl der Einträge und
    /// führt mit Maus und Tastatur zum Titel seiner Gruppe. Der Titel steht 5rem unter dem Rand des Fensters und hat den
    /// Fokus; Tab führt von dort zur ersten Karte der Gruppe. Die Adresse bleibt, und es gibt keinen Request.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task The_overview_leads_to_the_title_of_each_group_and_keeps_the_address(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await OpenReferenceEvaluationAsync(page);
        var address = page.Url;

        var links = page.Locator(".group-overview .group-link");
        await Expect(links.Locator(".group-link-name")).ToHaveTextAsync(["Wahrscheinlich möglich", "Erhältst du automatisch", "Tipp fürs nächste Jahr"]);
        await Expect(links.Locator(".group-link-count")).ToHaveTextAsync(["4 Einträge", "2 Einträge", "2 Einträge"]);
        for (var index = 0; index < 3; index++)
        {
            var link = links.Nth(index);
            var heading = page.Locator($"[id='{await link.GetAttributeAsync("data-target")}']");
            await link.ClickAsync();
            await ExpectAtTopAsync(heading);
            await Expect(heading).ToHaveTextAsync((await link.Locator(".group-link-name").TextContentAsync())!);
        }

        // Mit der Tastatur zum Knopf der zweiten Gruppe; von ihrem Titel führt Tab zu ihrer ersten Karte.
        await page.EvaluateAsync("() => window.scrollTo(0, 0)");
        await page.Locator("#evaluation-title").FocusAsync();
        await TabToAsync(page, links.Nth(1));
        await page.Keyboard.PressAsync("Enter");
        var group = page.Locator("section.result-group").Nth(1);
        await ExpectAtTopAsync(group.Locator("h3"));
        await page.Keyboard.PressAsync("Tab");
        await Expect(group.Locator(".result-card-toggle").First).ToBeFocusedAsync();

        Assert.Equal(address, page.Url);
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }

    /// <summary>Der Titel einer Karte, wie TabToAsync ihn am Knopf liest.</summary>
    private static async Task<string> TitleAsync(ILocator card) =>
        (await card.Locator("h4 > .result-card-toggle").TextContentAsync() ?? string.Empty).Trim();

    /// <summary>Offen: Titel mit <c>aria-expanded="true"</c>, Inhalt sichtbar, Kurzfassung verborgen; zu umgekehrt.</summary>
    private static async Task ExpectOpenAsync(ILocator card, bool open)
    {
        await Expect(card.Locator("h4 > .result-card-toggle")).ToHaveAttributeAsync("aria-expanded", open ? "true" : "false");
        var body = card.Locator(".result-card-body");
        var glance = card.Locator(".result-glance");
        if (open)
        {
            await Expect(body).ToBeVisibleAsync();
            await Expect(glance).ToBeHiddenAsync();
        }
        else
        {
            await Expect(body).ToBeHiddenAsync();
            await Expect(glance).ToBeVisibleAsync();
        }
    }

    /// <summary>Stil des Fokusrahmens um die Karte und um ihren Titel.</summary>
    private static Task<string[]> OutlinesAsync(ILocator card) =>
        card.EvaluateAsync<string[]>(
            "card => [card, card.querySelector('h4 > .result-card-toggle')].map(element => getComputedStyle(element).outlineStyle)");

    /// <summary>
    /// Der Titel hat den Fokus und steht 5rem unter dem Rand des Fensters (app.css, <c>scroll-margin-top</c>), auf 1 px
    /// genau; gemessen sind es 79,8 bis 79,9 px.
    /// </summary>
    private static async Task ExpectAtTopAsync(ILocator heading)
    {
        await Expect(heading).ToBeFocusedAsync();
        Assert.Equal(5 * 16, await heading.EvaluateAsync<double>("element => element.getBoundingClientRect().top"), 1.0);
    }

    private static string? Value(JsonElement look, string part, string property) =>
        look.GetProperty(part).GetProperty(property).GetString();

    /// <summary>
    /// Berechneter Stil der Teile der Checkliste: Seite, Hinweis, Demo-Hinweis, erste Karte, Zelle, Status und Vermerk mit
    /// Rahmen; Link einer Quelle; wie viele Adressen und Symbole für den neuen Tab es gibt und sichtbar sind, und ob jede
    /// Adresse die ihres Links ist. Die erste Zelle, die einen Status zeigt; der Vermerk «Demo» steht auf jeder Karte.
    /// </summary>
    private const string ChecklistLook = """
        () => {
            const checklist = document.querySelector('section.print-checklist');
            const look = element => {
                const style = getComputedStyle(element);
                return {
                    background: style.backgroundColor,
                    color: style.color,
                    fontSize: style.fontSize,
                    border: `${style.borderTopWidth} ${style.borderTopStyle} ${style.borderTopColor}`,
                    start: style.borderLeftWidth,
                    shadow: style.boxShadow,
                    breakInside: style.breakInside,
                    decoration: style.textDecorationLine,
                };
            };
            const urls = [...checklist.querySelectorAll('.source-list li')];
            const icons = [...checklist.querySelectorAll('.source-list a > svg.icon')];
            return {
                body: look(document.body),
                notice: look(checklist.querySelector(':scope > p.notice:not(.notice-box-demo)')),
                demo: look(checklist.querySelector(':scope > p.notice-box-demo')),
                card: look(checklist.querySelector('.print-card')),
                cell: look(checklist.querySelector('.result-cell')),
                status: look(checklist.querySelector('.result-cell .result-status')),
                note: look(checklist.querySelector('.result-notes .result-note')),
                link: look(checklist.querySelector('.source-list a')),
                urls: urls.length,
                visibleUrls: urls.filter(item => item.querySelector('.source-url').checkVisibility()).length,
                addresses: urls.every(item => item.querySelector('.source-url').textContent === item.querySelector('a').getAttribute('href')),
                visibleIcons: icons.filter(icon => icon.checkVisibility()).length,
            };
        }
        """;
}
