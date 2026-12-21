using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;

using TaxBear.Domain.Catalog;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Tests.Questionnaire;

namespace TaxBear.Web.Tests;

/// <summary>
/// Markup des Fragebogens im neuen Design (Spec 002, Task 2.5; plan.md, Abschnitt 3 und Entscheidungsprotokoll vom
/// 2026-12-18): die Hülle für das Layout, die Ladeanzeige mit Beary (AK-4.1), die Hilfe als Symbol mit Blase, die
/// Symbole in Fehlern und Meldungen und die Knöpfe (AK-4.5). Wie sich die Blase öffnet und schliesst, wo die Knöpfe
/// stehen und ob Beary wippt, prüfen die E2E-Tests im Browser (HelpTests, PageDesignTests, ThemeTests).
/// </summary>
public sealed class FragebogenDesignTests : QuestionnaireTestContext
{
    private const string HelpName = "Warum fragen wir das?";
    private const string Unavailable = "Dein Browser lässt TaxBear keine Daten speichern. Deine Antworten gehen verloren, wenn du die Seite neu lädst oder schliesst.";

    private static TaxYearCatalog Year2026 => RepositoryCatalogs.Of(2026);

    /// <summary>Der Text einer Blase ohne ihren Titel; den Titel lesen Screenreader nicht, er wiederholt den Knopf.</summary>
    internal static string HelpText(IElement bubble) =>
        string.Concat(bubble.ChildNodes
            .Where(node => node is not IElement { ClassName: "help-bubble-title" })
            .Select(node => node.TextContent));

    /// <summary>
    /// Spec 002, AK-4.1: Das Prerendering zeigt die Ladeanzeige mit Beary; der Server schickt sie mit der Seite.
    /// </summary>
    [Fact]
    public void Prerendering_shows_beary_on_his_disc_above_the_loading_text()
    {
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        Server.Serve(includesUnverified: true, Year2026);

        var page = Render<Fragebogen>();

        AssertLoadingScreen(page);
    }

    /// <summary>
    /// Spec 002, AK-4.1: Auch im Browser zeigt der Fragebogen dieselbe Ladeanzeige, solange die Kataloge laden, danach
    /// die erste Frage. Wenn WebAssembly übernimmt, ersetzt Blazor die Anzeige aus dem Prerendering durch diese
    /// (Plan 002, Entscheidungsprotokoll vom 2026-12-21).
    /// </summary>
    [Fact]
    public void While_the_catalogs_load_the_browser_shows_the_same_loading_screen()
    {
        var catalogs = new TaskCompletionSource();
        Server.Serve(includesUnverified: true, Year2026);
        Server.CatalogDelay = catalogs.Task;
        Stored(null);

        var page = Render<Fragebogen>();
        AssertLoadingScreen(page);

        catalogs.SetResult();
        page.WaitForAssertion(() => Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page)));
        Assert.Empty(page.FindAll(".loading-step"));
    }

    /// <summary>
    /// Alle Schritte des Fragebogens stehen in der Hülle für das Layout, in der Reihenfolge Titel, Meldung, Kopf, Schritt,
    /// «Deine Daten» und Link zur Startseite. Auswertung und Checkliste haben je ihre eigene Hülle (Tasks 2.6 und 2.7); die
    /// Checkliste steht ohne die Fläche einer Karte direkt darin (Plan 002, Entscheidungsprotokoll vom 2026-12-20).
    /// </summary>
    [Fact]
    public void Steps_evaluation_and_checklist_stand_in_their_wrapper()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        var wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["questionnaire", "questionnaire-form"], wrapper.ClassList);
        Assert.Equal(["h1", "questionnaire-status", "questionnaire-head", "card-step", "data-controls", "home-link"], wrapper.Children.Select(Name));
        Assert.Equal("status", wrapper.Children[1].GetAttribute("role"));

        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        Assert.Equal(QuestionnaireStep.OverviewKey, State.Position);
        wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["questionnaire", "questionnaire-result"], wrapper.ClassList);
        Assert.Equal(["h1", "questionnaire-status", "questionnaire-head", "result-step", "data-controls", "home-link"], wrapper.Children.Select(Name));
        Assert.Equal(["evaluation", "overview", "step-buttons"], page.Find(".result-step").Children.Select(Name));

        Button(page, "Checkliste zum Drucken").Click();

        wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["questionnaire", "questionnaire-checklist"], wrapper.ClassList);
        Assert.Equal(["h1", "questionnaire-status", "questionnaire-head", "print-checklist", "data-controls", "home-link"], wrapper.Children.Select(Name));
        Assert.Empty(page.FindAll(".card-step"));

        Button(page, "Zurück zur Auswertung").Click();

        Assert.Equal(["questionnaire", "questionnaire-result"], page.Find("h1").ParentElement!.ClassList);
    }

    /// <summary>
    /// Spec 002, AK-4.5: Im Schritt zum Steuerjahr und in den Schritten mit einer Frage stehen die Knöpfe zuletzt in der
    /// Karte, im Markup in der Reihenfolge der Anzeige, damit Tab ihr folgt: «Zurück», dann «Weiter»; ohne Steuerjahr davor
    /// ist «Zurück» ausgegraut. «Weiter» ist der einzige submit-Knopf der Karte, damit die Eingabetaste in einem Feld ihn
    /// auslöst. Wo die Knöpfe stehen und was Tab und die Eingabetaste tun, prüfen die E2E-Tests im Browser
    /// (PageDesignTests, KeyboardTests).
    /// </summary>
    [Fact]
    public void Buttons_of_the_tax_year_step_and_a_question_step_follow_the_display_order()
    {
        Server.Serve(includesUnverified: true, Year2026, RepositoryCatalogs.Of(2027));
        Stored(null);
        var page = Open();
        Assert.Equal("Steuerjahr", Position(page));

        AssertStepButtons(page, withOverview: false);
        Assert.True(Button(page, "Zurück").HasAttribute("disabled"));

        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);

        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        AssertStepButtons(page, withOverview: false);
        Assert.False(Button(page, "Zurück").HasAttribute("disabled"));
    }

    /// <summary>
    /// Spec 002, AK-4.5: Gibt es «Zur Auswertung», steht der Knopf als ruhiger Knopf vor der Zeile mit «Zurück» und
    /// «Weiter» (Entwurf, «Knöpfe»), hier nach «Ändern» in «Deine Antworten». Bis Task 4.5 erscheint er nur, wo er
    /// schon in Spec 001 erschien.
    /// </summary>
    [Fact]
    public void Buttons_after_change_put_to_evaluation_before_back_and_next()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        page.FindAll(".overview-card button").Single(button => button.GetAttribute("aria-label") == "Ändern: Arbeitsweg").Click();

        Assert.StartsWith("Arbeitsweg, Frage 1 von ", Position(page), StringComparison.Ordinal);
        AssertStepButtons(page, withOverview: true);

        Button(page, "Zur Auswertung").Click();
        Assert.Equal("Deine Auswertung", Heading(page));
    }

    /// <summary>
    /// Die Knöpfe zuletzt in der Karte: <c>step-actions</c> mit «Zur Auswertung» als <c>link-button step-skip</c>,
    /// falls es ihn gibt, dann <c>step-nav</c> mit «Zurück» und «Weiter». Jeder Knopf der Karte hat einen Typ, und nur
    /// «Weiter» ist submit; ein Knopf ohne Typ wäre submit und vor «Weiter» der Knopf für die Eingabetaste.
    /// </summary>
    private static void AssertStepButtons(IRenderedComponent<Fragebogen> page, bool withOverview)
    {
        var card = page.Find("form.card-step");
        var actions = card.Children[^1];
        Assert.Equal(["step-actions"], actions.ClassList);
        Assert.Equal(withOverview ? ["step-skip", "step-nav"] : ["step-nav"], actions.Children.Select(child => child.ClassList[^1]));

        string[] expected = withOverview
            ? ["Zur Auswertung|button|link-button step-skip", "Zurück|button|button button-secondary", "Weiter|submit|button button-primary"]
            : ["Zurück|button|button button-secondary", "Weiter|submit|button button-primary"];
        Assert.Equal(
            expected,
            actions.QuerySelectorAll("button").Select(button => $"{button.TextContent}|{button.GetAttribute("type")}|{button.ClassName}"));
        Assert.Equal(["Zurück", "Weiter"], actions.Children[^1].Children.Select(button => button.TextContent));

        Assert.All(card.QuerySelectorAll("button"), button => Assert.NotNull(button.GetAttribute("type")));
        Assert.Equal(["Weiter"], card.QuerySelectorAll("button[type='submit']").Select(button => button.TextContent));
    }

    /// <summary>
    /// Hilfe bei einer Auswahl: die Frage als Überschrift im legend, dahinter das Symbol und die geschlossene Blase. Die
    /// Gruppe heisst nur wie der Text der Frage, ohne den Namen des Knopfs (Plan 002, Abschnitt 3). Jeder Schritt zeigt
    /// eine Frage (Spec 002, AK-4.2).
    /// </summary>
    [Fact]
    public void Help_of_a_choice_is_a_button_at_the_end_of_the_question()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        foreach (var (id, answer) in new[] { ("q-wohnsitz-household", "true"), ("q-ganzes-jahr-household", "true"), ("q-quellensteuer-household", "false") })
        {
            var fieldset = Assert.Single(page.FindAll("form.card-step > fieldset.question"));
            Assert.Equal(id, fieldset.Id);
            var question = Year2026.Questions.Single(candidate => id == $"q-{candidate.Id}-household");
            Assert.Equal($"{id}-frage", fieldset.GetAttribute("aria-labelledby"));
            var legend = fieldset.Children[0];
            Assert.Equal("legend", legend.LocalName);
            Assert.Equal(["h2", "span"], legend.Children.Select(child => child.LocalName));
            var title = legend.Children[0];
            Assert.Equal(
                [$"{id}-frage", "question-title", "-1", question.Text.De],
                [title.Id, title.ClassName, title.GetAttribute("tabindex"), title.TextContent]);
            AssertHelp(legend.Children[1], id, question.Help!.De.Trim());

            page.Find($"#{id}-{answer}").Change(true);
            Continue(page);
        }

        Assert.StartsWith("Haushalt, ", Position(page), StringComparison.Ordinal);
    }

    /// <summary>
    /// Bei Beträgen steht die Frage als Überschrift im Kopf der Frage mit «(optional)», danach das Symbol. Das Eingabefeld
    /// heisst wie die Frage, über aria-labelledby statt über ein Label.
    /// </summary>
    [Fact]
    public void Help_of_an_amount_follows_the_question()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);
        driver.AnswerUntil(RepositoryCatalogs.CaseProfile(2026, "referenzfall"), position => position == "erwerb@person:1#nettolohn");

        var title = page.Find("#q-nettolohn-person-1-frage");
        var head = title.ParentElement!;
        Assert.Equal(["question-head", "question"], [head.ClassName, head.ParentElement!.ClassName]);
        Assert.Equal(["h2", "span"], head.Children.Select(child => child.LocalName));
        Assert.Equal(["question-title", "-1"], [title.ClassName, title.GetAttribute("tabindex")]);
        Assert.EndsWith("(Lohnausweis, Ziffer 11) (optional)", title.TextContent.Trim(), StringComparison.Ordinal);
        Assert.Equal("q-nettolohn-person-1-frage", page.Find("#q-nettolohn-person-1").GetAttribute("aria-labelledby"));
        Assert.Empty(page.FindAll("label[for=q-nettolohn-person-1]"));
        AssertHelp(head.Children[1], "q-nettolohn-person-1", "Damit rechnet TaxBear die übrigen Berufskosten und den Zweiverdienerabzug.");
    }

    /// <summary>
    /// Themenwahl: alle Themen in einem Schritt, die Frage der Karte als Überschrift im legend. Symbol und Blase stehen im
    /// Feld des Themas direkt nach dem Label, auch wenn das Thema angekreuzt ist; seine Folgefragen kommen als eigene
    /// Schritte. Themen ohne Hilfe haben kein Symbol; «Weiss nicht» ist eingerückt wie im Entwurf.
    /// </summary>
    [Fact]
    public void Help_of_a_topic_stands_in_the_field_of_the_topic()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);
        driver.AnswerUntil(RepositoryCatalogs.CaseProfile(2026, "referenzfall"), position => position.StartsWith("themen@", StringComparison.Ordinal));
        Assert.StartsWith("Persönliche Themen, Frage 1 von ", Position(page), StringComparison.Ordinal);
        var fieldset = page.Find("form.card-step > fieldset.topics");
        Assert.Equal(["question", "topics"], fieldset.ClassList);
        Assert.Equal("themenwahl-themen-person-1", fieldset.GetAttribute("aria-labelledby"));
        var title = fieldset.QuerySelector("legend > h2")!;
        Assert.Equal(
            ["themenwahl-themen-person-1", "question-title", "-1", "Was trifft 2026 zu?"],
            [title.Id, title.ClassName, title.GetAttribute("tabindex"), title.TextContent]);

        var topics = page.FindAll(".topics > .topic");
        Assert.Contains(topics, topic => topic.QuerySelector(".help") is not null);
        Assert.Contains(topics, topic => topic.QuerySelector(".help") is null);
        Assert.All(topics, AssertTopic);

        page.Find("#q-saeule-3a-person-1").Change(true);

        var pillar = page.Find("#q-saeule-3a-person-1").ParentElement!.ParentElement!;
        Assert.Equal(["option"], pillar.Children.Select(child => child.ClassName));
        Assert.Single(page.FindAll(".question-step .question"));
        AssertTopic(pillar);
    }

    /// <summary>Fehler haben das Symbol Fehler wie im Entwurf: die Zusammenfassung und die Meldung an der Frage.</summary>
    [Fact]
    public void Errors_have_the_error_symbol()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        Continue(page);

        var summary = page.Find(".card-step > .error-summary");
        Assert.Equal(["alert", "-1"], [summary.GetAttribute("role"), summary.GetAttribute("tabindex")]);
        AssertIconAndText(summary, "fehler", "Bitte prüfe die markierten Angaben.");
        var error = Assert.Single(page.FindAll(".field-error"));
        AssertIconAndText(error, "fehler", "Bitte wähle eine Antwort.");
    }

    /// <summary>
    /// «Daten löschen»: Rückfrage und Knöpfe stehen direkt im Bereich wie im Entwurf; danach meldet der Fragebogen das
    /// Löschen mit dem Symbol Häkchen.
    /// </summary>
    [Fact]
    public void Delete_data_asks_in_the_section_and_reports_with_a_check_mark()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        Button(page, "Daten löschen").Click();

        var section = page.Find("section.data-controls");
        Assert.Equal(["h2", "option", "hint", "delete-question", "step-buttons"], section.Children.Select(Name));

        Button(page, "Ja, löschen").Click();

        var status = page.Find(".questionnaire-status > .status-message");
        Assert.Equal("-1", status.GetAttribute("tabindex"));
        AssertIconAndText(status, "haekchen", "Deine Antworten sind gelöscht.");
    }

    /// <summary>
    /// Fehler beim Laden (Entscheidungsprotokoll vom 2026-12-18): eine Zusammenfassung mit Symbol, darunter «Erneut
    /// versuchen»; beides steht, wo sonst die Karte steht.
    /// </summary>
    [Fact]
    public void A_failed_load_stands_where_the_card_would_be()
    {
        Server.Serve(includesUnverified: true, Year2026).Fail("/api/catalog/2026");
        Stored(null);
        var page = Open();

        var wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["h1", "questionnaire-status", "questionnaire-problem", "data-controls", "home-link"], wrapper.Children.Select(Name));
        var problem = wrapper.Children[2];
        Assert.Equal(["questionnaire-problem", "load-failed"], problem.ClassList);
        Assert.Equal(["error-summary", "step-buttons"], problem.Children.Select(child => child.ClassName));
        Assert.Equal("alert", problem.Children[0].GetAttribute("role"));
        AssertIconAndText(problem.Children[0], "fehler", "Die Fragen konnten nicht geladen werden. Prüfe die Verbindung und versuche es noch einmal.");
        Assert.Equal(["Erneut versuchen"], problem.Children[1].Children.Select(button => button.TextContent));
    }

    /// <summary>Ohne angebotenes Steuerjahr steht ein Hinweis mit dem Symbol Info, wo sonst die Karte steht.</summary>
    [Fact]
    public void Without_an_offered_tax_year_a_notice_stands_where_the_card_would_be()
    {
        Server.Serve(includesUnverified: false);
        Stored(null);
        var page = Open();

        var wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["h1", "questionnaire-status", "questionnaire-problem", "data-controls", "home-link"], wrapper.Children.Select(Name));
        var notice = wrapper.Children[2];
        Assert.Equal(["notice", "questionnaire-problem"], notice.ClassList);
        AssertIconAndText(notice, "info", "Zurzeit sind die Angaben für kein Steuerjahr geprüft. Der Fragebogen ist deshalb noch nicht verfügbar.");
    }

    /// <summary>Kann der Browser nichts speichern, steht der Hinweis mit dem Symbol Warnung nach der Meldung, vor dem Kopf.</summary>
    [Fact]
    public void Without_storage_the_notice_stands_before_the_head()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Storage.Blocked = true;
        var page = Open();

        var wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["h1", "questionnaire-status", "questionnaire-notice", "questionnaire-head", "card-step", "data-controls", "home-link"], wrapper.Children.Select(Name));
        var notice = wrapper.Children[2];
        Assert.Equal(["notice", "questionnaire-notice", "no-print"], notice.ClassList);
        AssertIconAndText(notice, "warnung", Unavailable);
    }

    /// <summary>
    /// Ein Thema: zuerst das Feld mit Kästchen, Label und, falls es Hilfe hat, direkt danach dem Symbol mit Blase; bei «Weiss
    /// nicht» danach dessen eingerücktes Feld.
    /// </summary>
    private static void AssertTopic(IElement topic)
    {
        var field = topic.Children[0];
        Assert.Equal("option", field.ClassName);
        var input = field.Children[0];
        var question = Year2026.Questions.Single(candidate => input.Id == $"q-{candidate.Id}-person-1");
        if (question.Help is { } help)
        {
            Assert.Equal(["input", "label", "span"], field.Children.Select(child => child.LocalName));
            AssertHelp(field.Children[2], input.Id!, help.De.Trim());
        }
        else
        {
            Assert.Equal(["input", "label"], field.Children.Select(child => child.LocalName));
        }

        Assert.DoesNotContain(topic.Children.Skip(1), child => child.ClassName == "help");
        if (question.AllowUnknown == true)
        {
            Assert.Equal(["option", "option-unknown", "follow-ups"], topic.Children[1].ClassList);
        }
    }

    /// <summary>Eine Hilfe: Knopf mit Symbol und Namen, dahinter die geschlossene Blase mit Titel und Text.</summary>
    private static void AssertHelp(IElement help, string id, string text)
    {
        Assert.Equal(["span", "help"], [help.LocalName, help.ClassName]);
        Assert.Equal(["button", "span"], help.Children.Select(child => child.LocalName));

        var toggle = help.Children[0];
        Assert.Equal(
            ["help-toggle", "button", "false", $"{id}-hilfe"],
            [toggle.ClassName, toggle.GetAttribute("type"), toggle.GetAttribute("aria-expanded"), toggle.GetAttribute("aria-controls")]);
        Assert.Equal("#i-info", toggle.QuerySelector("svg.icon > use")!.GetAttribute("href"));
        Assert.Equal(HelpName, toggle.QuerySelector(".visually-hidden")!.TextContent);
        Assert.Equal(HelpName, toggle.TextContent);

        var bubble = help.Children[1];
        Assert.Equal(["help-bubble", $"{id}-hilfe"], [bubble.ClassName, bubble.Id]);
        Assert.True(bubble.HasAttribute("hidden"));
        var title = bubble.Children[0];
        Assert.Equal(["help-bubble-title", "true", HelpName], [title.ClassName, title.GetAttribute("aria-hidden"), title.TextContent]);
        Assert.Equal(text, HelpText(bubble));
    }

    /// <summary>Ein Element mit Symbol am Anfang, danach der Text in einem eigenen span (Entwurf).</summary>
    private static void AssertIconAndText(IElement element, string icon, string text)
    {
        Assert.Equal(["svg", "span"], element.Children.Select(child => child.LocalName));
        var svg = element.Children[0];
        Assert.Equal(["icon", "true", $"#i-{icon}"], [svg.GetAttribute("class"), svg.GetAttribute("aria-hidden"), svg.QuerySelector("use")!.GetAttribute("href")]);
        Assert.Equal(text, element.Children[1].TextContent);
    }

    /// <summary>
    /// Die Ladeanzeige (AK-4.1; Entwurf, «Ladeanzeige», Variante A): in der Hülle zwischen Titel und Link zur
    /// Startseite die Fläche der Fragekarte, darin Beary auf seiner runden Fläche als dekoratives Bild (<c>alt=""</c>)
    /// und darunter der Text als Statusmeldung für Screenreader. Die grauen Balken von Version 0.1 sind weg. Die
    /// Adresse des Bilds kommt aus <c>Assets</c>; hier ohne Fingerprint, im Browser mit (PreloadTests).
    /// </summary>
    private static void AssertLoadingScreen(IRenderedComponent<Fragebogen> page)
    {
        var wrapper = page.Find("h1").ParentElement!;
        Assert.Equal(["questionnaire", "questionnaire-form"], wrapper.ClassList);
        Assert.Equal(["h1", "card-step", "home-link"], wrapper.Children.Select(Name));

        var card = wrapper.Children[1];
        Assert.Equal(["card-step", "loading-step"], card.ClassList);
        Assert.Equal(["loading-beary", "loading-text"], card.Children.Select(child => child.ClassName));

        var disc = card.Children[0];
        Assert.Equal("div", disc.LocalName);
        var beary = Assert.Single(disc.Children);
        Assert.Equal(
            ["img", "beary.svg", string.Empty, "200", "150"],
            [beary.LocalName, beary.GetAttribute("src"), beary.GetAttribute("alt"), beary.GetAttribute("width"), beary.GetAttribute("height")]);
        Assert.Equal(string.Empty, disc.TextContent.Trim());

        var text = card.Children[1];
        Assert.Equal(["p", "status", Loading], [text.LocalName, text.GetAttribute("role"), text.TextContent]);
        Assert.Empty(page.FindAll("[class*='skeleton']"));
    }

    /// <summary>Kurzname eines Elements: die Klasse des Fragebogens, sonst die erste Klasse ausser «no-print», sonst der Tag.</summary>
    private static string Name(IElement element) =>
        element.ClassList.FirstOrDefault(name => name.StartsWith("questionnaire-", StringComparison.Ordinal))
        ?? element.ClassList.FirstOrDefault(name => name != "no-print")
        ?? element.LocalName;
}
