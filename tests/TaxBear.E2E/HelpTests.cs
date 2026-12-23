using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// «Warum fragen wir das?» als Symbol mit Blase (Spec 002, Task 2.5; plan.md, Abschnitt 3 und Entscheidungsprotokoll vom
/// 2026-12-18), wie help.js sie im Browser öffnet und schliesst: Mit der Maus erscheint sie nach einer kurzen Pause und
/// bleibt, solange die Maus auf Symbol oder Blase steht. Klick, Tipp, Enter oder Leertaste heften sie an; ein zweiter Klick,
/// ein Tipp auf die Blase, ein Klick daneben oder Escape schliesst sie. Offen ist höchstens eine. Sie liegt über dem Inhalt
/// und schiebt nichts weg; die Fläche zum Klicken misst 44 × 44 px (AK-3.5) und liegt über dem Feld darunter, wo sie in
/// es ragt. In der Themenwahl steht sie direkt unter dem Feld des Themas, auch wenn seine Folgefragen offen sind. Damit
/// auch WebKit einen Tipp auf die Blase meldet, hört die offene Blase selbst auf click, und ein Tipp mit Finger oder Stift
/// daneben schliesst sie schon mit pointerup (Task 3.3).
/// </summary>
public sealed class HelpTests(StackFixture stack)
{
    private const string Wohnsitz = "q-wohnsitz-household";
    private const string Saeule3a = "q-saeule-3a-person-1";
    private const string Computer = "q-computer-person-1";
    private const string Nettolohn = "q-nettolohn-person-1";

    /// <summary>
    /// Mittelpunkt und Ränder einer Fläche von 42 × 42 px um die Mitte des Symbols, 1 px innerhalb von 44 × 44 px: Trifft
    /// dort ein Klick den Knopf? Zuerst rückt das Symbol in die Mitte des Fensters. Ausserhalb des Fensters findet der
    /// Browser kein Element, etwa wenn eine breitere Schrift die Frage an den unteren Rand schiebt.
    /// </summary>
    private const string HitArea = """
        toggle => {
            toggle.scrollIntoView({ block: 'center', inline: 'center' });
            const r = toggle.getBoundingClientRect();
            const x = r.left + r.width / 2;
            const y = r.top + r.height / 2;
            return [[0, 0], [-21, 0], [21, 0], [0, -21], [0, 21], [-21, -21], [21, -21], [-21, 21], [21, 21]]
                .map(([dx, dy]) => toggle.contains(document.elementFromPoint(x + dx, y + dy)));
        }
        """;

    [Fact]
    public async Task Mouse_shows_the_bubble_while_it_stays_and_a_click_pins_it()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);
        await Expect(bubble).ToBeHiddenAsync();

        await toggle.HoverAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");

        // Über den Abstand auf die Blase: Sie bleibt offen, man kann den Text mit der Maus erreichen (WCAG 1.4.13).
        var box = await bubble.BoundingBoxAsync();
        Assert.NotNull(box);
        await page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + (box.Height / 2), new() { Steps = 8 });
        await page.WaitForTimeoutAsync(600);
        await Expect(bubble).ToBeVisibleAsync();

        // Weg von Symbol und Blase: Sie schliesst.
        await page.Mouse.MoveAsync(1, 1);
        await Expect(bubble).ToBeHiddenAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");

        // Ein Klick heftet sie an: Sie bleibt, auch wenn die Maus geht; ein zweiter Klick schliesst sie.
        await toggle.ClickAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(600);
        await Expect(bubble).ToBeVisibleAsync();
        await toggle.ClickAsync();
        await Expect(bubble).ToBeHiddenAsync();
        await page.WaitForTimeoutAsync(600);
        await Expect(bubble).ToBeHiddenAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>Zwei Hilfen in einem Schritt gibt es in der Themenwahl, je eine bei einem Thema.</summary>
    [Fact]
    public async Task Only_one_bubble_is_open_and_escape_a_click_beside_it_or_on_it_closes_it()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceStepAsync(page, "themen@person:1#themenwahl", "Persönliche Themen, Frage 1 von 2");
        var (first, firstBubble) = Help(page, Saeule3a);
        var (second, secondBubble) = Help(page, Computer);

        await second.ClickAsync();
        await Expect(secondBubble).ToBeVisibleAsync();
        await first.ClickAsync();
        await Expect(firstBubble).ToBeVisibleAsync();
        await Expect(secondBubble).ToBeHiddenAsync();
        await Expect(second).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(page.Locator(".help-bubble:visible")).ToHaveCountAsync(1);

        // Escape schliesst sie, der Fokus bleibt auf dem Knopf.
        await page.Keyboard.PressAsync("Escape");
        await Expect(firstBubble).ToBeHiddenAsync();
        await Expect(first).ToBeFocusedAsync();

        // Ein Klick daneben schliesst sie.
        await first.ClickAsync();
        await Expect(firstBubble).ToBeVisibleAsync();
        await StepPosition(page).ClickAsync();
        await Expect(firstBubble).ToBeHiddenAsync();

        // Ein Klick auf die Blase schliesst sie.
        await first.ClickAsync();
        await Expect(firstBubble).ToBeVisibleAsync();
        await firstBubble.ClickAsync();
        await Expect(firstBubble).ToBeHiddenAsync();
        await Expect(first).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task Enter_and_space_toggle_the_bubble_and_escape_closes_it()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);
        await Expect(toggle).ToHaveAccessibleNameAsync("Warum fragen wir das?");

        await toggle.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(bubble).ToBeVisibleAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("Enter");
        await Expect(bubble).ToBeHiddenAsync();
        await page.Keyboard.PressAsync("Space");
        await Expect(bubble).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(bubble).ToBeHiddenAsync();
        await Expect(toggle).ToBeFocusedAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
    }

    /// <summary>
    /// Verlässt der Fokus die Hilfe, schliesst eine angeheftete Blase; sonst läge sie über der Antwort mit dem Fokus
    /// (WCAG 2.4.11; Spec 001, Task 6.4c). Zeigt nur die Maus die Blase, bleibt sie beim Wechsel des Fokus stehen.
    /// </summary>
    [Fact]
    public async Task A_pinned_bubble_closes_when_the_focus_leaves_the_help()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 800 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);

        await toggle.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(bubble).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Tab");
        await Expect(page.Locator("#q-wohnsitz-household-true")).ToBeFocusedAsync();
        await Expect(bubble).ToBeHiddenAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");

        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Enter");
        await Expect(bubble).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await Expect(toggle).Not.ToBeFocusedAsync();
        await Expect(bubble).ToBeHiddenAsync();

        await toggle.HoverAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await page.Locator("#q-wohnsitz-household-true").FocusAsync();
        await page.WaitForTimeoutAsync(400);
        await Expect(bubble).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_tap_pins_the_bubble_and_a_tap_on_it_closes_it()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 }, HasTouch = true });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);

        await toggle.TapAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(600);
        await Expect(bubble).ToBeVisibleAsync();

        await bubble.TapAsync();
        await Expect(bubble).ToBeHiddenAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
    }

    /// <summary>
    /// WebKit meldet einen Tipp auf Text nur mit Pointer- und Touch-Ereignissen, ohne click (Task 3.2). Ein pointerup von
    /// Finger oder Stift neben der Hilfe schliesst die Blase deshalb schon ohne click (Task 3.3). Einer der Maus schliesst
    /// sie nicht, die schliesst mit dem click; einer in der Blase auch nicht, den Tipp auf die Blase behandelt der click.
    /// </summary>
    [Fact]
    public async Task A_finger_or_pen_beside_the_bubble_closes_it_even_without_a_click()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 }, HasTouch = true });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);
        var text = page.Locator($"[id='{Wohnsitz}-frage']");

        await toggle.TapAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await PointerUpAsync(text, "mouse");
        await Expect(bubble).ToBeVisibleAsync();
        await PointerUpAsync(bubble, "touch");
        await Expect(bubble).ToBeVisibleAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");

        await PointerUpAsync(text, "touch");
        await Expect(bubble).ToBeHiddenAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");

        await toggle.TapAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await PointerUpAsync(StepPosition(page), "pen");
        await Expect(bubble).ToBeHiddenAsync();
    }

    /// <summary>
    /// Ohne eigenen Listener meldet WebKit einen Tipp auf die Blase nicht als click (Task 3.2). Die offene Blase hört deshalb
    /// selbst auf click, genau einmal, auch wenn sie wieder aufgeht (Task 3.3). Die Listener eines Elements zeigt Chromium
    /// über sein DevTools-Protokoll. WebKit selbst kommt nicht in die CI; geprüft wird es lokal und auf dem Server (Plan
    /// 002, Entscheidungsprotokoll vom 2026-12-20).
    /// </summary>
    [Fact]
    public async Task The_open_bubble_listens_for_clicks_itself_so_webkit_reports_a_tap_on_it()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 }, HasTouch = true });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);
        var cdp = await context.NewCDPSessionAsync(page);

        for (var round = 1; round <= 2; round++)
        {
            await toggle.TapAsync();
            await Expect(bubble).ToBeVisibleAsync();
            Assert.Equal(1, await ClickListenersAsync(cdp, $"{Wohnsitz}-hilfe"));

            await bubble.TapAsync();
            await Expect(bubble).ToBeHiddenAsync();
        }
    }

    /// <summary>
    /// Die Blase steht unter dem ganzen Text der Frage, so breit wie er, über dem Inhalt darunter: Karte und Antworten
    /// bleiben, wo sie sind. Ein Klick trifft den Knopf in einer Fläche von 44 × 44 px um das Symbol.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task The_bubble_lies_over_the_content_and_the_hit_area_is_44_px(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        var (toggle, bubble) = Help(page, Wohnsitz);
        var card = page.Locator("form.card-step");
        var next = page.Locator($"[id='{Wohnsitz}'] .option").First;

        Assert.All(await toggle.EvaluateAsync<bool[]>(HitArea), Assert.True);
        var cardBefore = await card.BoundingBoxAsync();
        var nextBefore = await next.BoundingBoxAsync();

        await toggle.ClickAsync();
        await Expect(bubble).ToBeVisibleAsync();

        var cardAfter = await card.BoundingBoxAsync();
        var nextAfter = await next.BoundingBoxAsync();
        Assert.NotNull(cardBefore);
        Assert.NotNull(cardAfter);
        Assert.NotNull(nextBefore);
        Assert.NotNull(nextAfter);
        Assert.Equal(cardBefore.Height, cardAfter.Height, 0.5);
        Assert.Equal(nextBefore.Y, nextAfter.Y, 0.5);

        var legend = await page.Locator($"[id='{Wohnsitz}'] > legend").BoundingBoxAsync();
        var box = await bubble.BoundingBoxAsync();
        Assert.NotNull(legend);
        Assert.NotNull(box);
        Assert.InRange(box.Y - (legend.Y + legend.Height), 0, 12);
        Assert.Equal(legend.X, box.X, 0.5);
        Assert.Equal(legend.Width, box.Width, 0.5);
        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// Bei einem Betrag steht das Symbol am Ende der Beschriftung, mit einer Fläche zum Klicken von 44 × 44 px. Die Blase
    /// steht unter der Beschriftung, so breit wie sie, über dem Eingabefeld; das Feld bleibt, wo es ist.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Help_of_an_amount_opens_under_its_label_over_the_field(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceStepAsync(page, "erwerb@person:1#nettolohn", "Erwerb und Pensionskasse, Frage 2 von 8");
        var (toggle, bubble) = Help(page, Nettolohn);
        var input = page.Locator($"input[id='{Nettolohn}']");
        var head = page.Locator(".question-head").Filter(new() { Has = toggle });

        Assert.All(await toggle.EvaluateAsync<bool[]>(HitArea), Assert.True);
        var inputBefore = await input.BoundingBoxAsync();
        await toggle.ClickAsync();
        await Expect(bubble).ToBeVisibleAsync();

        var inputAfter = await input.BoundingBoxAsync();
        var h = await head.BoundingBoxAsync();
        var b = await bubble.BoundingBoxAsync();
        Assert.NotNull(inputBefore);
        Assert.NotNull(inputAfter);
        Assert.NotNull(h);
        Assert.NotNull(b);
        Assert.Equal(inputBefore.Y, inputAfter.Y, 0.5);
        Assert.InRange(b.Y - (h.Y + h.Height), 0, 12);
        Assert.Equal(h.X, b.X, 0.5);
        Assert.Equal(h.Width, b.Width, 0.5);
    }

    /// <summary>
    /// Themenwahl: Das Symbol steht rechts im Feld des Themas, die Blase direkt unter dem Feld und so breit wie es, auch
    /// wenn das Thema angekreuzt ist, über dem nächsten Thema, das bleibt, wo es ist; das Feld bleibt mit Symbol 44 px hoch.
    /// Seine Folgefragen sind eigene Schritte (Spec 002, Task 4.4).
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task In_the_topics_the_bubble_stands_right_under_the_field_of_its_topic(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceStepAsync(page, "themen@person:1#themenwahl", "Persönliche Themen, Frage 1 von 2");
        await page.Locator($"[id='{Saeule3a}']").CheckAsync();
        var topic = page.Locator(".topic").Filter(new() { Has = page.Locator($"[id='{Saeule3a}']") });
        var field = topic.Locator("> .option");
        var nextTopic = page.Locator($".topic:has([id='{Saeule3a}']) + .topic");
        await Expect(topic.Locator(".question")).ToHaveCountAsync(0);
        var (toggle, bubble) = Help(page, Saeule3a);

        Assert.All(await toggle.EvaluateAsync<bool[]>(HitArea), Assert.True);
        var nextBefore = await nextTopic.BoundingBoxAsync();
        await toggle.ClickAsync();
        await Expect(bubble).ToBeVisibleAsync();

        var f = await field.BoundingBoxAsync();
        var t = await toggle.BoundingBoxAsync();
        var b = await bubble.BoundingBoxAsync();
        var nextAfter = await nextTopic.BoundingBoxAsync();
        Assert.NotNull(f);
        Assert.NotNull(t);
        Assert.NotNull(b);
        Assert.NotNull(nextBefore);
        Assert.NotNull(nextAfter);
        Assert.True(f.Height >= 44, $"Das Feld ist nur {f.Height} px hoch.");
        Assert.True(t.X > f.X + (f.Width / 2) && t.X + t.Width <= f.X + f.Width, "Das Symbol steht nicht rechts im Feld.");
        Assert.True(t.Y >= f.Y && t.Y + t.Height <= f.Y + f.Height, "Das Symbol steht nicht im Feld.");
        Assert.InRange(b.Y - (f.Y + f.Height), 0, 12);
        Assert.Equal(f.X, b.X, 0.5);
        Assert.Equal(f.Width, b.Width, 0.5);
        Assert.Equal(nextBefore.Y, nextAfter.Y, 0.5);
        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// help.js meldet sich am document an: Nach einem Seitenwechsel mit Enhanced Navigation, der keine Skripte ausführt,
    /// wirkt die Hilfe weiter, ohne Fehler und ohne Verstoss gegen die CSP.
    /// </summary>
    [Fact]
    public async Task Help_works_after_enhanced_navigation_from_the_start_page()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await page.EvaluateAsync("() => window.taxbearOhneNeuladen = true");

        await Link(page, "Zum Fragebogen").ClickAsync();
        await StartAsync(page, stack);
        Assert.True(await page.EvaluateAsync<bool>("() => window.taxbearOhneNeuladen === true"), "Der Seitenwechsel lud die Seite neu.");
        var (toggle, bubble) = Help(page, Wohnsitz);
        await toggle.ClickAsync();
        await Expect(bubble).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(bubble).ToBeHiddenAsync();

        Assert.Equal(1, await page.Locator("script[src*='help']").CountAsync());
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>Knopf und Blase der Hilfe zur Frage mit dieser ID.</summary>
    private static (ILocator Toggle, ILocator Bubble) Help(IPage page, string id) =>
        (page.Locator($"button.help-toggle[aria-controls='{id}-hilfe']"), page.Locator($"[id='{id}-hilfe']"));

    /// <summary>
    /// Ein pointerup dieser Art auf dem Element, ohne click danach, wie WebKit einen Tipp auf Text meldet. Playwright erzeugt
    /// ein PointerEvent, das wie ein echtes zum document aufsteigt.
    /// </summary>
    private static Task PointerUpAsync(ILocator target, string pointerType) =>
        target.DispatchEventAsync("pointerup", new { pointerType, isPrimary = true });

    /// <summary>Wie viele Listener für click das Element mit dieser ID selbst hat, ohne die seiner Vorfahren.</summary>
    private static async Task<int> ClickListenersAsync(ICDPSession cdp, string id)
    {
        var element = await cdp.SendAsync("Runtime.evaluate", new() { ["expression"] = $"document.getElementById('{id}')" });
        var objectId = element?.GetProperty("result").GetProperty("objectId").GetString();
        Assert.NotNull(objectId);
        var listeners = await cdp.SendAsync("DOMDebugger.getEventListeners", new() { ["objectId"] = objectId });
        return listeners?.GetProperty("listeners").EnumerateArray().Count(listener => listener.GetProperty("type").GetString() == "click") ?? 0;
    }
}
