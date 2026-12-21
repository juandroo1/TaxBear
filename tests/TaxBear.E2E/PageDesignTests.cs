using System.Text.Json;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Kopfzeile, Fussleiste, Startseite, Inhalts- und Fehlerseiten wie im freigegebenen Entwurf (Spec 002, Task 2.4; AK-3.1
/// bis AK-3.5): Beary steht in der gewählten Darstellung auf seiner runden Fläche, auch wenn sie vom Gerät abweicht. Name
/// und Umschalter in der Kopfzeile, Inhalt, Demo-Band und Fussleiste schliessen bündig mit dem Rahmen ab. Die Startseite
/// zeigt Beary ab Desktop neben dem Text, darunter über ihm; Inhaltsseiten und Fehlerseiten stehen in einer Spalte in der
/// Mitte, der Fragebogen ab Desktop in zwei Spalten (Task 2.5), die Auswertung ab Desktop mit Checkliste und Übersicht
/// links neben den Gruppen (Task 2.6), die Checkliste auf allen Breiten in einer Spalte (Task 2.7). Links und Knöpfe sind
/// mindestens 44 px hoch. Die Knöpfe eines Schritts stehen mit «Weiter» unten rechts (Task 4.2), und die Ladeanzeige
/// zeigt Beary in der Mitte der Karte über dem Text (Task 4.3). Die Werte kommen aus app.css und dem Entwurf.
/// </summary>
public sealed class PageDesignTests(StackFixture stack)
{
    /// <summary>Breiten von Smartphone, Tablet, Desktop und einem breiten Bildschirm, auf dem der Rahmen in der Mitte steht.</summary>
    public static TheoryData<int> Widths => [390, 768, 1280, 1600];

    private static readonly Dictionary<string, (string Light, string Dark)> Colors =
        Palette.Colors(File.ReadAllText(RepositoryLayout.PathOf(Palette.AppCss)));

    /// <summary>Höchstens so breit stehen Lesespalte und Fehlerseiten in der Mitte (Entwurf, «Inhaltsseiten und Fehler»).</summary>
    private static readonly (string Path, string Selector, double MaxRem)[] Columns =
    [
        ("/so-funktioniert-taxbear", ".reading", 46),
        ("/datenschutz", ".reading", 46),
        ("/impressum", ".reading", 46),
        ("/gibt-es-nicht", ".error-page", 40),
        ("/Error", ".error-page", 40),
    ];

    /// <summary>
    /// Bearys Fläche trägt die Farbe der gewählten Darstellung: Ein Bild in <c>img</c> folgt nur dem Gerät, die Fläche dem
    /// Umschalter (plan.md, Abschnitt 3). Geprüft in der Kopfzeile, auf der Startseite, auf der Seite «nicht gefunden»
    /// und auf der Ladeanzeige des Fragebogens (Spec 002, AK-4.1), je mit dem Gerät in der anderen Darstellung.
    /// </summary>
    [Theory]
    [InlineData("light", "dunkel", "dark")]
    [InlineData("dark", "hell", "light")]
    public async Task Beary_stands_on_his_disc_in_the_chosen_theme(string device, string stored, string theme)
    {
        await using var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1280, Height = 800 },
            ColorScheme = device == "dark" ? ColorScheme.Dark : ColorScheme.Light,
        });
        await context.AddInitScriptAsync($"localStorage.setItem('taxbear.darstellung', '{stored}');");
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);

        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-theme", theme);
        await ExpectOnDiscAsync(page.Locator("header.site-header .site-name > .beary-disc"), theme, 2.75);
        await ExpectOnDiscAsync(page.Locator("main .hero > .hero-beary"), theme, 17);

        await page.GotoAsync("/gibt-es-nicht");
        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-theme", theme);
        await ExpectOnDiscAsync(page.Locator("main .error-page > .beary-disc"), theme, 5);

        // Ohne blazor.web.js bleibt die Ladeanzeige aus dem Prerendering stehen.
        await page.RouteAsync("**/_framework/blazor.web.*", route => route.AbortAsync());
        await page.GotoAsync("/fragebogen");
        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-theme", theme);
        await ExpectOnDiscAsync(page.Locator("main .loading-step > .loading-beary"), theme, 9);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>
    /// Auf der Startseite beginnen Name, Inhalt, Demo-Band und Fussleiste an derselben Stelle, und der Umschalter endet, wo der
    /// Inhalt endet. Ab Desktop (64rem) steht Beary rechts neben dem Text, darunter über ihm, und die Fussleiste nennt ihre
    /// Links links und den Hinweis rechts in einer Zeile.
    /// </summary>
    [Theory]
    [MemberData(nameof(Widths))]
    public async Task Start_page_is_flush_with_the_frame_and_puts_Beary_beside_the_text_from_desktop(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await Expect(page.Locator("header .theme-switch, header .theme-cycle").Filter(new() { Visible = true })).ToHaveCountAsync(1);

        var layout = await page.EvaluateAsync<JsonElement>(Layout);
        var viewport = layout.GetProperty("viewport").GetDouble();
        var gutter = layout.GetProperty("gutter").GetDouble();
        var content = layout.GetProperty("content");
        var left = content.GetProperty("left").GetDouble();
        var right = content.GetProperty("right").GetDouble();
        Assert.Equal(viewport, width, 0.5);
        Assert.Equal(Math.Min(viewport, 72 * 16) - (2 * gutter), right - left, 0.5);
        Assert.Equal(viewport - right, left, 0.5);

        Assert.Equal(left, Edge(layout, "name", "left"), 0.5);
        Assert.Equal(right, Edge(layout, "switch", "right"), 0.5);
        Assert.Equal(left, Edge(layout, "footerList", "left"), 0.5);
        Assert.Equal(right, Edge(layout, "footerNote", "right"), 0.5);
        if (stack.IncludesUnverified)
        {
            Assert.Equal(left, Edge(layout, "demoIcon", "left"), 0.5);
            Assert.Equal(0, Edge(layout, "demo", "left"), 0.5);
            Assert.Equal(viewport, Edge(layout, "demo", "right"), 0.5);
        }

        var beary = layout.GetProperty("beary");
        var text = layout.GetProperty("text");
        if (width >= 1024)
        {
            Assert.True(beary.GetProperty("left").GetDouble() >= text.GetProperty("right").GetDouble(), "Beary steht nicht rechts neben dem Text.");
            Assert.Equal(right, beary.GetProperty("right").GetDouble(), 0.5);
            Assert.True(Overlap(beary, text) > 0, "Beary und Text stehen nicht nebeneinander.");
            Assert.Equal(
                Edge(layout, "footerList", "top") + (Edge(layout, "footerList", "height") / 2),
                Edge(layout, "footerNote", "top") + (Edge(layout, "footerNote", "height") / 2),
                1);
        }
        else
        {
            Assert.True(beary.GetProperty("bottom").GetDouble() <= text.GetProperty("top").GetDouble(), "Beary steht nicht über dem Text.");
            Assert.Equal(left, beary.GetProperty("left").GetDouble(), 0.5);
            Assert.True(Edge(layout, "footerNote", "top") >= Edge(layout, "footerList", "bottom"), "Der Hinweis steht nicht unter den Links.");
        }

        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// Inhaltsseiten stehen in einer Lesespalte von höchstens 46rem, Fehlerseiten in einer Spalte von höchstens 40rem, je in
    /// der Mitte des Rahmens; schmaler füllen sie ihn ganz. Auf dem Desktop beginnt die Spalte deshalb weiter rechts als der
    /// Name in der Kopfzeile, wie im Entwurf.
    /// </summary>
    [Theory]
    [MemberData(nameof(Widths))]
    public async Task Content_and_error_pages_stand_in_a_centered_column(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();

        foreach (var (path, selector, maxRem) in Columns)
        {
            var response = await page.GotoAsync(path);
            Assert.NotNull(response);
            var column = await page.EvaluateAsync<JsonElement>(Column, selector);
            var main = column.GetProperty("main");
            var box = column.GetProperty("column");
            var available = main.GetProperty("right").GetDouble() - main.GetProperty("left").GetDouble();
            var expected = Math.Min(maxRem * 16, available);

            // main ist der Rahmen selbst: so breit wie das Fenster, höchstens 72rem, ohne den Rand auf beiden Seiten.
            var viewport = column.GetProperty("viewport").GetDouble();
            Assert.Equal(Math.Min(viewport, 72 * 16) - (2 * column.GetProperty("gutter").GetDouble()), available, 0.5);
            Assert.Equal(expected, box.GetProperty("width").GetDouble(), 0.5);
            Assert.Equal(
                box.GetProperty("left").GetDouble() - main.GetProperty("left").GetDouble(),
                main.GetProperty("right").GetDouble() - box.GetProperty("right").GetDouble(),
                0.5);
            Assert.True(column.GetProperty("only").GetBoolean(), $"{selector} ist auf {path} nicht das einzige Element in main.");
            await AssertNoHorizontalScrollingAsync(page);
        }
    }

    /// <summary>
    /// Fragebogen (Task 2.5): Auf Smartphone und Tablet steht er in einer Spalte von höchstens 46rem in der Mitte, Titel,
    /// Kopf, Karte, «Deine Daten» und Link zur Startseite untereinander. Ab Desktop (64rem) füllt er den Rahmen: links in
    /// einer Spalte von 16rem Titel, Kopf, «Deine Daten» und Link, bündig mit dem Namen in der Kopfzeile, rechts nach 3rem
    /// Abstand die Karte, oben auf der Höhe des Titels.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(768)]
    [InlineData(960)]
    [InlineData(1280)]
    [InlineData(1600)]
    public async Task Questionnaire_stands_in_one_column_and_from_desktop_in_two(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);

        var layout = await page.EvaluateAsync<JsonElement>(QuestionnaireLayout);
        var mainLeft = Edge(layout, "main", "left");
        var mainRight = Edge(layout, "main", "right");
        var formLeft = Edge(layout, "form", "left");
        var formRight = Edge(layout, "form", "right");
        if (width >= 1024)
        {
            Assert.Equal(mainLeft, formLeft, 0.5);
            Assert.Equal(mainRight, formRight, 0.5);
            Assert.Equal(Edge(layout, "name", "left"), Edge(layout, "title", "left"), 0.5);
            foreach (var part in new[] { "title", "head", "data", "home" })
            {
                Assert.Equal(formLeft, Edge(layout, part, "left"), 0.5);
            }

            Assert.Equal(16 * 16, Edge(layout, "head", "width"), 0.5);
            Assert.Equal(16 * 16, Edge(layout, "data", "width"), 0.5);
            Assert.Equal(formLeft + ((16 + 3) * 16), Edge(layout, "card", "left"), 0.5);
            Assert.Equal(formRight, Edge(layout, "card", "right"), 0.5);
            Assert.Equal(Edge(layout, "title", "top"), Edge(layout, "card", "top"), 0.5);
            Assert.True(Edge(layout, "head", "top") >= Edge(layout, "title", "bottom"), "Der Kopf steht nicht unter dem Titel.");
            Assert.True(Edge(layout, "data", "top") >= Edge(layout, "head", "bottom"), "«Deine Daten» steht nicht unter dem Kopf.");
            Assert.True(Edge(layout, "home", "top") >= Edge(layout, "data", "bottom"), "Der Link steht nicht unter «Deine Daten».");
        }
        else
        {
            Assert.Equal(Math.Min(46 * 16, mainRight - mainLeft), formRight - formLeft, 0.5);
            Assert.Equal(formLeft - mainLeft, mainRight - formRight, 0.5);
            foreach (var part in new[] { "title", "head", "card", "data", "home" })
            {
                Assert.Equal(formLeft, Edge(layout, part, "left"), 0.5);
            }

            Assert.Equal(formRight - formLeft, Edge(layout, "card", "width"), 0.5);
            Assert.Equal(formRight - formLeft, Edge(layout, "data", "width"), 0.5);
            string[] order = ["title", "head", "card", "data", "home"];
            foreach (var (above, below) in order.Zip(order.Skip(1)))
            {
                Assert.True(Edge(layout, below, "top") >= Edge(layout, above, "bottom"), $"{below} steht nicht unter {above}.");
            }
        }

        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// Spec 002, AK-4.5 (Entwurf, «Knöpfe»): Auf jeder Breite stehen die Knöpfe zuletzt in der Karte, unter einer
    /// Linie: «Weiter» unten rechts, bündig mit dem Inhalt der Karte, «Zurück» links auf derselben Zeile und
    /// «Zur Auswertung» rechts darüber. Mit 200 % Schrift passen «Zurück» und «Weiter» auf 390 px nicht mehr in
    /// eine Zeile; dann steht «Weiter» rechts unter «Zurück». Geprüft beim Nettolohn des Referenzfalls, wo alle drei Knöpfe
    /// stehen.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(768)]
    [InlineData(1280)]
    public async Task Next_stands_bottom_right_in_the_card_with_back_to_its_left(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceStepAsync(page, "erwerb@person:1#nettolohn", "Erwerb und Pensionskasse, Frage 2 von 8");

        AssertStepButtons(await page.EvaluateAsync<JsonElement>(StepButtonsLayout), oneLine: true);
        await AssertNoHorizontalScrollingAsync(page);

        if (width == 390)
        {
            // Über das CSSOM gesetzt, das lässt die CSP zu.
            await page.EvaluateAsync("() => { document.documentElement.style.fontSize = '200%'; }");
            AssertStepButtons(await page.EvaluateAsync<JsonElement>(StepButtonsLayout), oneLine: false);
            await AssertNoHorizontalScrollingAsync(page);
        }
    }

    /// <summary>
    /// Spec 002, AK-4.1 (Entwurf, «Ladeanzeige», Variante A): Auf jeder Breite steht Beary auf seiner runden Fläche in
    /// der Mitte der Karte, darunter der Text, beide zusammen senkrecht in der Mitte der mindestens 22rem hohen Karte.
    /// Mit «Bewegung reduzieren», damit das Wippen die Lage nicht verschiebt; dass er wippt, prüft ThemeTests. Ohne
    /// blazor.web.js bleibt die Ladeanzeige aus dem Prerendering stehen.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(768)]
    [InlineData(1280)]
    public async Task Loading_screen_puts_beary_in_the_middle_of_the_card_above_the_text(int width)
    {
        await using var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = width, Height = 900 },
            ReducedMotion = ReducedMotion.Reduce,
        });
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/_framework/blazor.web.*", route => route.AbortAsync());
        await page.GotoAsync("/fragebogen");
        await Expect(page.Locator("main .loading-step .loading-beary img")).ToHaveJSPropertyAsync("complete", true);

        var layout = await page.EvaluateAsync<JsonElement>(LoadingLayout);
        var middle = Middle(layout, "content");
        Assert.Equal(middle, Middle(layout, "disc"), 0.5);
        Assert.Equal(middle, Middle(layout, "text"), 0.5);
        Assert.True(Edge(layout, "text", "top") > Edge(layout, "disc", "bottom"), "Der Text steht nicht unter Beary.");
        Assert.True(Edge(layout, "card", "height") >= (22 * 16) - 0.5, $"Die Karte ist nur {Edge(layout, "card", "height")} px hoch.");
        Assert.Equal(
            Edge(layout, "disc", "top") - Edge(layout, "content", "top"),
            Edge(layout, "content", "bottom") - Edge(layout, "text", "bottom"),
            1);
        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// Auswertung (Task 2.6; Entwurf): Auf Smartphone und Tablet steht sie wie der Fragebogen in einer Spalte von höchstens
    /// 46rem in der Mitte: Titel, Kopf, Hinweise der Auswertung, Checkliste und Übersicht, Gruppen, «Deine Antworten»,
    /// «Zurück», «Deine Daten» und Link zur Startseite untereinander. Ab Desktop (64rem) füllt sie den Rahmen: oben über die
    /// ganze Breite Titel, Kopf und Hinweise, darunter links in einer Spalte von 17rem Checkliste und Übersicht, die beim
    /// Scrollen 1rem unter dem Rand des Fensters stehen bleiben, rechts nach 3rem Abstand die Gruppen und darunter der Rest
    /// (Entscheidungsprotokoll von Plan 002 vom 2026-12-20).
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(768)]
    [InlineData(960)]
    [InlineData(1280)]
    [InlineData(1600)]
    public async Task Evaluation_stands_in_one_column_and_from_desktop_beside_the_overview(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceEvaluationAsync(page);

        var layout = await page.EvaluateAsync<JsonElement>(EvaluationLayout);
        var mainLeft = Edge(layout, "main", "left");
        var mainRight = Edge(layout, "main", "right");
        var left = Edge(layout, "result", "left");
        var right = Edge(layout, "result", "right");
        string[] rest = ["answers", "buttons", "data", "home"];
        string[] order;
        if (width >= 1024)
        {
            Assert.Equal(mainLeft, left, 0.5);
            Assert.Equal(mainRight, right, 0.5);
            Assert.Equal(Edge(layout, "name", "left"), Edge(layout, "title", "left"), 0.5);
            foreach (var part in new[] { "title", "head", "intro", "aside" })
            {
                Assert.Equal(left, Edge(layout, part, "left"), 0.5);
            }

            Assert.Equal(right, Edge(layout, "intro", "right"), 0.5);
            Assert.Equal(17 * 16, Edge(layout, "aside", "width"), 0.5);
            var column = left + ((17 + 3) * 16);
            foreach (var part in rest.Prepend("groups"))
            {
                Assert.Equal(column, Edge(layout, part, "left"), 0.5);
            }

            Assert.Equal(right, Edge(layout, "groups", "right"), 0.5);
            Assert.Equal(Edge(layout, "aside", "top"), Edge(layout, "groups", "top"), 0.5);
            Assert.True(Edge(layout, "aside", "top") >= Edge(layout, "intro", "bottom"), "Die Übersicht steht nicht unter den Hinweisen.");
            Assert.Equal("sticky", layout.GetProperty("asidePosition").GetString());
            order = ["title", "head", "intro", "groups", .. rest];
        }
        else
        {
            Assert.Equal(Math.Min(46 * 16, mainRight - mainLeft), right - left, 0.5);
            Assert.Equal(left - mainLeft, mainRight - right, 0.5);
            foreach (var part in new[] { "title", "head", "intro", "aside", "groups" }.Concat(rest))
            {
                Assert.Equal(left, Edge(layout, part, "left"), 0.5);
            }

            foreach (var part in new[] { "intro", "aside", "groups" })
            {
                Assert.Equal(right - left, Edge(layout, part, "width"), 0.5);
            }

            Assert.Equal("static", layout.GetProperty("asidePosition").GetString());
            order = ["title", "head", "intro", "aside", "groups", .. rest];
        }

        foreach (var (above, below) in order.Zip(order.Skip(1)))
        {
            Assert.True(Edge(layout, below, "top") >= Edge(layout, above, "bottom"), $"{below} steht nicht unter {above}.");
        }

        await AssertNoHorizontalScrollingAsync(page);
        if (width >= 1024)
        {
            // Die Seite so weit scrollen, dass die linke Spalte ohne «sticky» 300 px über dem Fenster stünde.
            var aside = page.Locator(".result-aside");
            await aside.EvaluateAsync("element => window.scrollBy(0, element.getBoundingClientRect().top + 300)");
            Assert.True(await page.EvaluateAsync<double>("() => window.scrollY") > 300, "Die Seite scrollt nicht.");
            Assert.Equal(16, await aside.EvaluateAsync<double>("element => element.getBoundingClientRect().top"), 0.5);
        }
    }

    /// <summary>
    /// In der Auswertung sind «Checkliste zum Drucken», die Knöpfe der Übersicht, die Titel der acht Karten, «Bedingungen,
    /// Belege und Quellen», «Fehler melden», «Abzug fehlt», «Ändern» und «Zurück» mindestens 44 px hoch (AK-3.5; Task 2.6).
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Evaluation_targets_are_at_least_44_px_high(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceEvaluationAsync(page);

        await ExpectTargetsAsync(page, ".checklist-open .button", 1);
        await ExpectTargetsAsync(page, ".group-overview .group-link", 3);
        await ExpectTargetsAsync(page, ".result-card-toggle", 8);
        await ExpectTargetsAsync(page, ".feedback-missing .feedback > .button", 1);
        await ExpectTargetsAsync(page, ".overview-head .link-button", await page.Locator(".overview-card").CountAsync());
        await ExpectTargetsAsync(page, ".result-step > .step-buttons .button", 1);

        var toggle = page.Locator(".result-card-toggle").First;
        await toggle.ClickAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await ExpectTargetsAsync(page, ".result-card .result-details > summary", 1);
        await ExpectTargetsAsync(page, ".result-card .feedback > .link-button", 1);
    }

    /// <summary>
    /// «Ändern» in «Deine Antworten» bleibt bei 320 px Breite (400 % Zoom) neben einem langen Titel mindestens 44 × 44 px
    /// gross und auf einer Zeile; der Titel bricht um, nicht der Knopf (AK-3.5; Entscheidungsprotokoll von Plan 002 vom
    /// 2026-12-20). Den langen Titel setzt der Test selbst, damit das Ergebnis nicht von der Schrift abhängt.
    /// </summary>
    [Fact]
    public async Task Change_buttons_keep_their_width_beside_a_long_title()
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 320, Height = 256 } });
        var page = await context.NewPageAsync();
        await OpenReferenceEvaluationAsync(page);

        var sizes = await page.EvaluateAsync<double[][]>(
            """
            () => [...document.querySelectorAll('.overview-head')].map(head => {
                head.querySelector('h3').textContent = 'Erwerb, Pensionskasse, Versicherungen und Zinsen der unterstützten Personen';
                const box = head.querySelector('.link-button').getBoundingClientRect();
                return [box.width, box.height];
            })
            """);
        Assert.Equal(await page.Locator(".overview-card").CountAsync(), sizes.Length);
        Assert.All(sizes, size =>
        {
            Assert.True(size[0] >= 44, $"«Ändern» ist nur {size[0]} px breit.");
            Assert.True(size[1] < 45, $"«Ändern» ist {size[1]} px hoch, steht also auf mehr als einer Zeile.");
        });
    }

    /// <summary>
    /// Checkliste (Task 2.7; Entscheidungsprotokoll von Plan 002 vom 2026-12-20): Auf allen Breiten steht sie in einer
    /// Spalte von höchstens 46rem in der Mitte, Titel, Kopf, Checkliste, «Deine Daten» und Link zur Startseite untereinander;
    /// die Karten sind so breit wie die Checkliste, ihre Absätze höchstens 66 Zeichen. Kanton und Bund stehen ab Tablet
    /// (40rem) nebeneinander, darunter untereinander. Die Adressen der Quellen fehlen am Bildschirm, der Link führt hin.
    /// Die Knöpfe und die Zeilen der Belege sind mindestens 44 px hoch (AK-3.5).
    /// </summary>
    [Theory]
    [MemberData(nameof(Widths))]
    public async Task Checklist_stands_in_one_column_on_every_width(int width)
    {
        RequireDrafts(stack);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await OpenReferenceEvaluationAsync(page);
        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.Locator("section.print-checklist")).ToBeVisibleAsync();

        var layout = await page.EvaluateAsync<JsonElement>(ChecklistLayout);
        var mainLeft = Edge(layout, "main", "left");
        var mainRight = Edge(layout, "main", "right");
        var left = Edge(layout, "wrapper", "left");
        var right = Edge(layout, "wrapper", "right");
        Assert.Equal(Math.Min(46 * 16, mainRight - mainLeft), right - left, 0.5);
        Assert.Equal(left - mainLeft, mainRight - right, 0.5);

        string[] order = ["title", "head", "checklist", "data", "home"];
        foreach (var part in order)
        {
            Assert.Equal(left, Edge(layout, part, "left"), 0.5);
        }

        foreach (var (above, below) in order.Zip(order.Skip(1)))
        {
            Assert.True(Edge(layout, below, "top") >= Edge(layout, above, "bottom"), $"{below} steht nicht unter {above}.");
        }

        Assert.Equal(right - left, Edge(layout, "checklist", "width"), 0.5);
        var cards = layout.GetProperty("cards").EnumerateArray().Select(card => card.GetDouble()).ToList();
        Assert.Equal(8, cards.Count);
        Assert.All(cards, card => Assert.Equal(right - left, card, 0.5));
        var paragraphs = layout.GetProperty("paragraphs").EnumerateArray()
            .Select(paragraph => (Width: paragraph.GetProperty("width").GetDouble(), Measure: paragraph.GetProperty("measure").GetDouble()))
            .ToList();
        Assert.NotEmpty(paragraphs);
        Assert.All(paragraphs, paragraph => Assert.True(
            paragraph.Width <= paragraph.Measure + 0.5,
            $"Ein Absatz ist {paragraph.Width} px breit, 66 Zeichen in seiner Schrift sind {paragraph.Measure} px."));

        var canton = layout.GetProperty("canton");
        var federal = layout.GetProperty("federal");
        if (width >= 640)
        {
            Assert.Equal(canton.GetProperty("top").GetDouble(), federal.GetProperty("top").GetDouble(), 0.5);
            Assert.True(federal.GetProperty("left").GetDouble() >= canton.GetProperty("right").GetDouble(), "Bund steht nicht neben Kanton.");
        }
        else
        {
            Assert.Equal(canton.GetProperty("left").GetDouble(), federal.GetProperty("left").GetDouble(), 0.5);
            Assert.True(federal.GetProperty("top").GetDouble() >= canton.GetProperty("bottom").GetDouble(), "Bund steht nicht unter Kanton.");
        }

        Assert.True(layout.GetProperty("urls").GetInt32() > 0, "Die Checkliste nennt keine Quellen.");
        Assert.Equal(0, layout.GetProperty("visibleUrls").GetInt32());

        await ExpectTargetsAsync(page, ".print-checklist > .step-buttons .button", 2);
        var boxes = await page.Locator(".document-checks label").CountAsync();
        Assert.True(boxes > 0, "Die Checkliste hat keine Belege zum Abhaken.");
        await ExpectTargetsAsync(page, ".document-checks label", boxes);

        // Die Belege des Referenzfalls sind mindestens zwei Zeilen lang. Auch eine Zeile mit einem Wort ist 44 px hoch:
        // gemessen an einer Kopie der ersten Zeile, die der Test im selben Schritt wieder entfernt.
        var shortRow = await page.EvaluateAsync<double>(ShortDocumentRow);
        Assert.True(shortRow >= 44, $"Eine Zeile mit einem Beleg aus einem Wort ist nur {shortRow} px hoch.");
        await AssertNoHorizontalScrollingAsync(page);
    }

    /// <summary>
    /// Im Fragebogen sind die Felder der Antworten, die Knöpfe, das Kästchen von «Deine Daten» und der Link zur Startseite
    /// mindestens 44 px hoch (AK-3.5); die Fläche zum Klicken der Hilfe prüft HelpTests. Geprüft bei der ersten Frage, Ja
    /// oder Nein.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Questionnaire_targets_are_at_least_44_px_high(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);

        await ExpectTargetsAsync(page, ".card-step .option label", 2);
        await ExpectTargetsAsync(page, ".card-step .button", 2);
        await ExpectTargetsAsync(page, ".data-controls .option label", 1);
        await ExpectTargetsAsync(page, ".data-controls .button", 1);
        await ExpectTargetsAsync(page, ".home-link a", 1);
    }

    /// <summary>
    /// Der Name in der Kopfzeile, die Knöpfe, die Links der Fussleiste, «Quellen» und der Knopf zum Schliessen der
    /// Fehlermeldung sind mindestens 44 px hoch, der Knopf zum Schliessen auch 44 px breit (Spec 002, AK-3.5; Entwurf,
    /// <c>--target</c>). Die Fehlermeldung zeigt der Test, wie blazor.web.js es tut: mit <c>display: block</c>.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Links_and_buttons_are_at_least_44_px_high(int width)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await ExpectTargetsAsync(page, "header .site-name", 1);
        await ExpectTargetsAsync(page, "main .button", stack.OfferedTaxYears.Count > 0 ? 1 : 0);
        await ExpectTargetsAsync(page, "footer.site-footer a", 4);

        await page.EvaluateAsync("() => document.getElementById('blazor-error-ui').style.display = 'block'");
        var banner = page.Locator("#blazor-error-ui > .app-error");
        await Expect(banner).ToBeVisibleAsync();
        await Expect(banner).ToBeInViewportAsync();
        var dismiss = banner.Locator("button.dismiss");
        await ExpectTargetsAsync(page, "#blazor-error-ui .dismiss", 1);
        var box = await dismiss.BoundingBoxAsync();
        Assert.NotNull(box);
        Assert.True(box.Width >= 44, $"Der Knopf zum Schliessen ist nur {box.Width} px breit.");
        var bannerBox = await banner.BoundingBoxAsync();
        Assert.NotNull(bannerBox);
        Assert.Equal(width, bannerBox.Width, 0.5);
        Assert.Equal(900, bannerBox.Y + bannerBox.Height, 0.5);

        await page.GotoAsync("/so-funktioniert-taxbear");
        await ExpectTargetsAsync(page, "details.year-sources > summary", stack.OfferedTaxYears.Count);

        await page.GotoAsync("/gibt-es-nicht");
        await ExpectTargetsAsync(page, "main .button", 1);
    }

    /// <summary>Fläche in der Farbe der Darstellung, rund, so breit wie im Entwurf; Bild geladen, in der Mitte, ganz darin.</summary>
    private static async Task ExpectOnDiscAsync(ILocator disc, string theme, double widthRem)
    {
        await Expect(disc).ToBeVisibleAsync();
        await Expect(disc.Locator("img")).ToHaveJSPropertyAsync("complete", true);
        var state = await disc.EvaluateAsync<JsonElement>(Disc);

        var expected = Palette.Rgb(theme == "dark" ? Colors["--beary-disc"].Dark : Colors["--beary-disc"].Light);
        Assert.Equal(expected, state.GetProperty("background").GetString());
        Assert.Equal("50%", state.GetProperty("radius").GetString());
        Assert.Equal(widthRem * 16, state.GetProperty("width").GetDouble(), 0.5);
        Assert.Equal(state.GetProperty("width").GetDouble(), state.GetProperty("height").GetDouble(), 0.5);
        Assert.True(state.GetProperty("natural").GetDouble() > 0, "Beary lädt nicht.");
        Assert.True(state.GetProperty("inside").GetBoolean(), "Beary ragt über seine Fläche hinaus.");
        Assert.Equal(0, state.GetProperty("dx").GetDouble(), 0.5);
        Assert.Equal(0, state.GetProperty("dy").GetDouble(), 0.5);
    }

    /// <summary>Jedes sichtbare Element des Selektors ist mindestens 44 px hoch; es sind so viele, wie erwartet.</summary>
    private static async Task ExpectTargetsAsync(IPage page, string selector, int count)
    {
        var heights = await page.EvaluateAsync<double[]>(
            "selector => [...document.querySelectorAll(selector)].filter(e => e.checkVisibility()).map(e => e.getBoundingClientRect().height)",
            selector);
        Assert.Equal(count, heights.Length);
        Assert.All(heights, height => Assert.True(height >= 44, $"{selector}: nur {height} px hoch."));
    }

    /// <summary>
    /// Die Knöpfe eines Schritts (AK-4.5): «Weiter» unten rechts im Inhalt der Karte, «Zurück» links bündig, auf einer
    /// Zeile mit «Weiter» oder, wenn sie nicht hineinpassen, darüber; «Zur Auswertung» rechts bündig über beiden;
    /// darüber eine Linie. Jeder der drei Knöpfe ist mindestens 44 px hoch (AK-3.5).
    /// </summary>
    private static void AssertStepButtons(JsonElement layout, bool oneLine)
    {
        Assert.True(layout.GetProperty("last").GetBoolean(), "Die Knöpfe stehen nicht zuletzt in der Karte.");
        Assert.Equal("solid", layout.GetProperty("line").GetString());

        var contentLeft = Edge(layout, "content", "left");
        var contentRight = Edge(layout, "content", "right");
        Assert.Equal(contentRight, Edge(layout, "next", "right"), 0.5);
        Assert.Equal(Edge(layout, "content", "bottom"), Edge(layout, "next", "bottom"), 0.5);
        Assert.Equal(contentLeft, Edge(layout, "back", "left"), 0.5);
        Assert.Equal(contentRight, Edge(layout, "skip", "right"), 0.5);
        Assert.True(Edge(layout, "skip", "bottom") <= Edge(layout, "back", "top"), "«Zur Auswertung» steht nicht über «Zurück».");
        foreach (var name in new[] { "skip", "back", "next" })
        {
            Assert.True(Edge(layout, name, "height") >= 44, $"{name}: nur {Edge(layout, name, "height")} px hoch.");
        }

        if (oneLine)
        {
            Assert.True(Edge(layout, "skip", "left") > Edge(layout, "back", "right"), "«Zur Auswertung» reicht nach links über «Zurück».");
            Assert.Equal(Edge(layout, "back", "top"), Edge(layout, "next", "top"), 0.5);
            Assert.True(Edge(layout, "back", "right") < Edge(layout, "next", "left"), "«Zurück» steht nicht links von «Weiter».");
        }
        else
        {
            Assert.True(Edge(layout, "next", "top") >= Edge(layout, "back", "bottom"), "«Weiter» steht nicht unter «Zurück».");
        }
    }

    private static double Edge(JsonElement layout, string name, string edge) =>
        layout.GetProperty(name).GetProperty(edge).GetDouble();

    /// <summary>Die waagrechte Mitte einer Box.</summary>
    private static double Middle(JsonElement layout, string name) =>
        (Edge(layout, name, "left") + Edge(layout, name, "right")) / 2;

    private static double Overlap(JsonElement a, JsonElement b) =>
        Math.Min(a.GetProperty("bottom").GetDouble(), b.GetProperty("bottom").GetDouble())
        - Math.Max(a.GetProperty("top").GetDouble(), b.GetProperty("top").GetDouble());

    /// <summary>
    /// Kanten der Teile der Startseite; <c>content</c> ist die Inhaltsbox von main, <c>gutter</c> der seitliche Rand in px,
    /// <c>switch</c> der sichtbare Teil des Umschalters.
    /// </summary>
    private const string Layout = """
        () => {
            const box = element => {
                const r = element.getBoundingClientRect();
                return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, height: r.height };
            };
            const main = document.querySelector('main');
            const style = getComputedStyle(main);
            const r = main.getBoundingClientRect();
            const bar = document.querySelector('.site-header-bar');
            const demo = document.querySelector('header .notice-demo');
            const footer = document.querySelector('footer.site-footer');
            const probe = document.createElement('div');
            probe.style.width = 'var(--gutter)';
            main.append(probe);
            const gutter = probe.getBoundingClientRect().width;
            probe.remove();
            return {
                viewport: document.documentElement.clientWidth,
                content: { left: r.left + parseFloat(style.paddingLeft), right: r.right - parseFloat(style.paddingRight) },
                gutter,
                name: box(document.querySelector('.site-name')),
                switch: box([...bar.querySelectorAll('.theme-switch, .theme-cycle')].find(e => e.checkVisibility())),
                demo: demo ? box(demo) : null,
                demoIcon: demo ? box(demo.querySelector('.icon')) : null,
                footerList: box(footer.querySelector('ul')),
                footerNote: box(footer.querySelector('p')),
                beary: box(document.querySelector('.hero-beary')),
                text: box(document.querySelector('.hero-text')),
            };
        }
        """;

    /// <summary>Inhaltsbox von main, der Name in der Kopfzeile und die Teile des Fragebogens in seiner Hülle.</summary>
    private const string QuestionnaireLayout = """
        () => {
            const box = element => {
                const r = element.getBoundingClientRect();
                return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, width: r.width };
            };
            const main = document.querySelector('main');
            const style = getComputedStyle(main);
            const r = main.getBoundingClientRect();
            const form = document.querySelector('main > .questionnaire-form');
            const part = selector => box(form.querySelector(':scope > ' + selector));
            return {
                main: { left: r.left + parseFloat(style.paddingLeft), right: r.right - parseFloat(style.paddingRight) },
                name: box(document.querySelector('.site-name')),
                form: box(form),
                title: part('h1'),
                head: part('.questionnaire-head'),
                card: part('.card-step'),
                data: part('.data-controls'),
                home: part('.home-link'),
            };
        }
        """;

    /// <summary>
    /// Knöpfe der Fragekarte: die Inhaltsbox der Karte ohne Rand und Innenabstand, ob die Knöpfe zuletzt in ihr stehen,
    /// die Linie darüber und die drei Knöpfe.
    /// </summary>
    private const string StepButtonsLayout = """
        () => {
            const box = element => {
                const r = element.getBoundingClientRect();
                return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, height: r.height };
            };
            const card = document.querySelector('main form.card-step');
            const style = getComputedStyle(card);
            const r = card.getBoundingClientRect();
            const px = name => parseFloat(style[name]);
            const actions = card.querySelector(':scope > .step-actions');
            const button = text => box([...actions.querySelectorAll('button')].find(element => element.textContent === text));
            return {
                content: {
                    left: r.left + px('borderLeftWidth') + px('paddingLeft'),
                    right: r.right - px('borderRightWidth') - px('paddingRight'),
                    bottom: r.bottom - px('borderBottomWidth') - px('paddingBottom'),
                },
                last: card.lastElementChild === actions,
                line: getComputedStyle(actions).borderTopStyle,
                skip: button('Zur Auswertung'),
                back: button('Zurück'),
                next: button('Weiter'),
            };
        }
        """;

    /// <summary>Ladeanzeige: die Karte, ihre Inhaltsbox ohne Rand und Innenabstand, Fläche und Text.</summary>
    private const string LoadingLayout = """
        () => {
            const box = element => {
                const r = element.getBoundingClientRect();
                return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, height: r.height };
            };
            const card = document.querySelector('main .loading-step');
            const style = getComputedStyle(card);
            const r = card.getBoundingClientRect();
            const px = name => parseFloat(style[name]);
            return {
                card: box(card),
                content: {
                    left: r.left + px('borderLeftWidth') + px('paddingLeft'),
                    right: r.right - px('borderRightWidth') - px('paddingRight'),
                    top: r.top + px('borderTopWidth') + px('paddingTop'),
                    bottom: r.bottom - px('borderBottomWidth') - px('paddingBottom'),
                },
                disc: box(card.querySelector('.loading-beary')),
                text: box(card.querySelector('.loading-text')),
            };
        }
        """;

    /// <summary>
    /// Auswertung: Inhaltsbox von main, der Name in der Kopfzeile, die Hülle (<c>result</c>) und ihre Teile, dazu die
    /// Positionierung der linken Spalte.
    /// </summary>
    private const string EvaluationLayout = """
        () => {
            const box = element => {
                const r = element.getBoundingClientRect();
                return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, width: r.width };
            };
            const main = document.querySelector('main');
            const style = getComputedStyle(main);
            const r = main.getBoundingClientRect();
            const result = document.querySelector('main > .questionnaire-result');
            const part = selector => box(result.querySelector(selector));
            const aside = result.querySelector('.result-aside');
            return {
                main: { left: r.left + parseFloat(style.paddingLeft), right: r.right - parseFloat(style.paddingRight) },
                name: box(document.querySelector('.site-name')),
                result: box(result),
                title: part(':scope > h1'),
                head: part(':scope > .questionnaire-head'),
                intro: part('.result-intro'),
                aside: box(aside),
                asidePosition: getComputedStyle(aside).position,
                groups: part('.result-groups'),
                answers: part('.result-step > .overview'),
                buttons: part('.result-step > .step-buttons'),
                data: part(':scope > .data-controls'),
                home: part(':scope > .home-link'),
            };
        }
        """;

    /// <summary>
    /// Kanten der Checkliste, ihrer Hülle und der Teile darin; Breiten der Karten; Breite der Absätze im Kopf und von 66
    /// Zeichen in ihrer Schrift, gemessen an einem Element darin (die Zeile zum Steuerjahr ist fett und damit breiter);
    /// Kanton und Bund der ersten Karte mit zwei Spalten; Adressen der Quellen und wie viele davon sichtbar sind.
    /// </summary>
    private const string ChecklistLayout = """
        () => {
            const box = element => {
                const r = element.getBoundingClientRect();
                return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, width: r.width };
            };
            const measured = paragraph => {
                const width = paragraph.getBoundingClientRect().width;
                const probe = document.createElement('span');
                probe.style.display = 'inline-block';
                probe.style.width = 'var(--measure)';
                paragraph.append(probe);
                const measure = probe.getBoundingClientRect().width;
                probe.remove();
                return { width, measure };
            };
            const main = document.querySelector('main');
            const style = getComputedStyle(main);
            const r = main.getBoundingClientRect();
            const wrapper = document.querySelector('main > .questionnaire-checklist');
            const checklist = wrapper.querySelector(':scope > .print-checklist');
            const cells = checklist.querySelector('.result-cells-two').querySelectorAll(':scope > .result-cell');
            const urls = [...checklist.querySelectorAll('.source-url')];
            return {
                main: { left: r.left + parseFloat(style.paddingLeft), right: r.right - parseFloat(style.paddingRight) },
                wrapper: box(wrapper),
                title: box(wrapper.querySelector(':scope > h1')),
                head: box(wrapper.querySelector(':scope > .questionnaire-head')),
                checklist: box(checklist),
                data: box(wrapper.querySelector(':scope > .data-controls')),
                home: box(wrapper.querySelector(':scope > .home-link')),
                cards: [...checklist.querySelectorAll('.print-card')].map(card => card.getBoundingClientRect().width),
                paragraphs: [...checklist.querySelectorAll(':scope > p:not(.notice)')].map(measured),
                canton: box(cells[0]),
                federal: box(cells[1]),
                urls: urls.length,
                visibleUrls: urls.filter(url => url.checkVisibility()).length,
            };
        }
        """;

    /// <summary>Höhe einer Zeile der Belege mit dem Text «Lohnausweis», als Kopie der ersten Zeile neben ihr.</summary>
    private const string ShortDocumentRow = """
        () => {
            const row = document.querySelector('.document-checks li');
            const copy = row.cloneNode(true);
            copy.querySelector('label > span').textContent = 'Lohnausweis';
            row.after(copy);
            const height = copy.querySelector('label').getBoundingClientRect().height;
            copy.remove();
            return height;
        }
        """;

    /// <summary>Inhaltsbox von main und Box der Spalte; ob die Spalte das einzige Element in main ist; Rand in px.</summary>
    private const string Column = """
        selector => {
            const main = document.querySelector('main');
            const style = getComputedStyle(main);
            const r = main.getBoundingClientRect();
            const column = document.querySelector(selector);
            const c = column.getBoundingClientRect();
            const probe = document.createElement('div');
            probe.style.width = 'var(--gutter)';
            document.body.append(probe);
            const gutter = probe.getBoundingClientRect().width;
            probe.remove();
            return {
                viewport: document.documentElement.clientWidth,
                gutter,
                main: { left: r.left + parseFloat(style.paddingLeft), right: r.right - parseFloat(style.paddingRight) },
                column: { left: c.left, right: c.right, width: c.width },
                only: main.children.length === 1 && main.firstElementChild === column,
            };
        }
        """;

    /// <summary>Farbe, Rundung und Grösse der Fläche; Lage des Bilds darin.</summary>
    private const string Disc = """
        disc => {
            const image = disc.querySelector('img');
            const d = disc.getBoundingClientRect();
            const i = image.getBoundingClientRect();
            const style = getComputedStyle(disc);
            return {
                background: style.backgroundColor,
                radius: style.borderTopLeftRadius,
                width: d.width,
                height: d.height,
                natural: image.naturalWidth,
                inside: i.left >= d.left - 0.5 && i.right <= d.right + 0.5 && i.top >= d.top - 0.5 && i.bottom <= d.bottom + 0.5,
                dx: (i.left + i.width / 2) - (d.left + d.width / 2),
                dy: (i.top + i.height / 2) - (d.top + d.height / 2),
            };
        }
        """;
}
