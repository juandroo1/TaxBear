using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using AngleSharp.Dom;

using Bunit;

using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Pages;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Spec 002, AK-4.4: «Zur Auswertung» vor dem Ende des Fragebogens, im Referenzfall beim Nettolohn wie im Entwurf. Oben in
/// Auswertung und Checkliste steht ein Hinweis zu den offenen Fragen, in der Auswertung mit «Fragebogen fortsetzen»; offene
/// Fragen heissen «Noch nicht beantwortet», mit «Beantworten» statt «Ändern» (Plan 002, Abschnitt 8 und
/// Entscheidungsprotokoll vom 2026-12-21).
/// </summary>
public sealed class EarlyEvaluationPageTests : QuestionnaireTestContext
{
    private const string Notice = "Noch nicht alle Fragen beantwortet. Abzüge, die von offenen Fragen abhängen, stehen unter «Bitte prüfen».";
    private const string Resume = "Fragebogen fortsetzen";
    private const string NetSalary = "erwerb@person:1#nettolohn";
    private const string BrowserStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026-nettolohn.json";

    private static TaxYearCatalog Year2026 => RepositoryCatalogs.Of(2026);

    [Fact]
    public void The_evaluation_before_the_end_names_the_open_questions()
    {
        var page = OpenEarlyEvaluation();

        Assert.Equal("Deine Auswertung", Heading(page));
        var notice = page.Find(".result-intro .notice-open");
        Assert.Equal("evaluation-title", notice.PreviousElementSibling?.Id);
        Assert.Equal(Notice, notice.QuerySelector("p")!.TextContent);
        Assert.Equal(Resume, notice.QuerySelector("button.button-secondary")!.TextContent);
        Assert.Equal("frage", notice.QuerySelector(".icon use")!.GetAttribute("href")?.Split('-')[^1]);

        var open = OpenAnswer(page, "Verkehrsmittel für den Arbeitsweg");
        var answer = open.QuerySelector("button")!;
        Assert.Equal("Beantworten", answer.TextContent);
        Assert.Equal("Beantworten: Verkehrsmittel für den Arbeitsweg", answer.GetAttribute("aria-label"));
        Assert.Equal(
            ["Bitte prüfen"],
            page.FindAll(".result-group").Where(group => group.QuerySelector(".open-answer") is not null)
                .Select(group => group.QuerySelector("h3")!.TextContent.Trim()));
        Assert.All(page.FindAll(".open-answer"), element => Assert.StartsWith("Noch nicht beantwortet: ", element.TextContent.Trim(), StringComparison.Ordinal));
        Assert.DoesNotContain(page.FindAll(".open-answer button"), button => button.TextContent == "Ändern");
    }

    /// <summary>Die Nutzungszahl «abgeschlossen» zählt beim ersten Erreichen der Auswertung, auch vor dem Ende (Plan 002, Abschnitt 8).</summary>
    [Fact]
    public void The_early_evaluation_counts_as_completed_once()
    {
        var page = OpenEarlyEvaluation();

        Assert.Equal(["""{"event":"started"}""", """{"event":"completed"}"""], Server.UsagePosts.Select(post => post.Body));
        Button(page, "Zurück").Click();
        Assert.Equal(NetSalary, State.Position);
        Button(page, "Zur Auswertung").Click();
        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal(2, Server.UsagePosts.Count);
    }

    /// <summary>«Fragebogen fortsetzen» öffnet die erste offene Frage.</summary>
    [Fact]
    public void Resume_opens_the_first_open_question()
    {
        var page = OpenEarlyEvaluation();

        Button(page, Resume).Click();

        Assert.Equal("erwerb@person:1#teilzeit", State.Position);
        Assert.StartsWith("Erwerb und Pensionskasse, Frage 3 von ", Position(page), StringComparison.Ordinal);
    }

    /// <summary>«Beantworten» öffnet die Frage; von dort führt «Zur Auswertung» wieder zurück.</summary>
    [Fact]
    public void Answer_opens_the_question()
    {
        var page = OpenEarlyEvaluation();

        OpenAnswer(page, "Verkehrsmittel für den Arbeitsweg").QuerySelector("button")!.Click();

        Assert.Equal("arbeitsweg@person:1#verkehrsmittel", State.Position);
        Assert.Equal("Arbeitsweg", Position(page));
        Assert.Equal("Verkehrsmittel für den Arbeitsweg", Heading(page));
        Assert.Contains("Zur Auswertung", page.FindAll("button").Select(button => button.TextContent.Trim()));
    }

    /// <summary>
    /// Zeigt der Fragebogen die Frage noch nicht, wie den Hörverlust vor der Themenwahl, öffnet «Beantworten» die erste
    /// offene Frage.
    /// </summary>
    [Fact]
    public void Answer_opens_the_first_open_question_if_the_questionnaire_does_not_show_it_yet()
    {
        var page = OpenEarlyEvaluation();

        OpenAnswer(page, "Hörverlust in Dezibel").QuerySelector("button")!.Click();

        Assert.Equal("erwerb@person:1#teilzeit", State.Position);
    }

    /// <summary>
    /// In «Deine Antworten» heissen offene Fragen «Noch nicht beantwortet»; ein leerer Betrag in einem besuchten Schritt
    /// bleibt «keine Angabe». Eine Karte ohne Antworten zeigt nur «Noch nicht beantwortet», mit «Beantworten» zu ihrer ersten
    /// Frage.
    /// </summary>
    [Fact]
    public void Your_answers_name_open_questions_and_cards_without_answers()
    {
        var page = OpenEarlyEvaluation();

        var erwerb = OverviewCard(page, "Erwerb und Pensionskasse");
        Assert.Equal("Ändern", erwerb.QuerySelector(".overview-head button")!.TextContent);
        var answers = erwerb.QuerySelectorAll("dd").ToList();
        Assert.Equal(["angestellt (Haupterwerb)", "keine Angabe"], answers.Take(2).Select(dd => dd.TextContent));
        Assert.All(answers.Take(2), dd => Assert.False(dd.ClassList.Contains("answer-open")));
        Assert.All(answers.Skip(2), dd =>
        {
            Assert.Equal("Noch nicht beantwortet", dd.TextContent);
            Assert.True(dd.ClassList.Contains("answer-open"));
        });

        var arbeitsweg = OverviewCard(page, "Arbeitsweg");
        Assert.Null(arbeitsweg.QuerySelector("dl"));
        Assert.Equal("Noch nicht beantwortet", arbeitsweg.QuerySelector("p.answer-open")!.TextContent);
        var answer = arbeitsweg.QuerySelector(".overview-head button")!;
        Assert.Equal("Beantworten", answer.TextContent);
        Assert.Equal("Beantworten: Arbeitsweg", answer.GetAttribute("aria-label"));

        answer.Click();
        Assert.Equal("arbeitsweg@person:1#verkehrsmittel", State.Position);
    }

    /// <summary>Die Checkliste wiederholt den Hinweis direkt unter dem Titel, ohne «Fragebogen fortsetzen».</summary>
    [Fact]
    public void The_checklist_repeats_the_notice_without_a_button()
    {
        var page = OpenEarlyEvaluation();

        Button(page, "Checkliste zum Drucken").Click();

        var notice = page.Find("section.print-checklist .notice-open");
        Assert.Equal("checklist-title", notice.PreviousElementSibling?.Id);
        Assert.Equal(Notice, notice.TextContent.Trim());
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent.Trim() == Resume);
    }

    /// <summary>Mit allen Antworten keine offenen Fragen: kein Hinweis, nirgends «Noch nicht beantwortet».</summary>
    [Fact]
    public void Without_open_questions_there_is_no_notice()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Empty(page.FindAll(".notice-open, .answer-open"));
        Assert.DoesNotContain("Noch nicht beantwortet", page.Markup, StringComparison.Ordinal);
        Button(page, "Checkliste zum Drucken").Click();
        Assert.Empty(page.FindAll(".notice-open"));
    }

    /// <summary>
    /// Die Browser-Tests öffnen die Auswertung vor dem Ende des Fragebogens mit dem Stand, den der Client nach «Zur
    /// Auswertung» beim Nettolohn des Referenzfalls in den sessionStorage schreibt. Ändern sich Fragen oder Format,
    /// entsteht hier die neue Fassung.
    /// </summary>
    [Fact]
    public void Stored_state_for_the_browser_tests_is_up_to_date()
    {
        OpenEarlyEvaluation();

        var expected = JsonNode.Parse(LastWrite())!.ToJsonString(new JsonSerializerOptions { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n";
        var path = RepositoryLayout.PathOf(BrowserStatePath);
        var actual = File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n") : string.Empty;
        if (actual != expected)
        {
            var generated = Path.Combine(AppContext.BaseDirectory, Path.GetFileName(BrowserStatePath));
            File.WriteAllText(generated, expected);
            Assert.Fail($"{BrowserStatePath} passt nicht zum Fragebogen. Die neue Fassung liegt in {generated}; kopiere sie nach {BrowserStatePath}.");
        }
    }

    /// <summary>
    /// Der gespeicherte Stand öffnet die Auswertung mit dem Hinweis zu den offenen Fragen, wie die Browser-Tests sie
    /// erwarten; die offenen Fragen bleiben ungespeichert.
    /// </summary>
    [Fact]
    public void The_stored_state_opens_the_evaluation_with_open_questions()
    {
        Server.Serve(includesUnverified: true, Year2026);
        var stored = File.ReadAllText(RepositoryLayout.PathOf(BrowserStatePath));
        Stored(stored);
        var page = Open();

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal(Notice, page.Find(".result-intro .notice-open p").TextContent);
        Assert.NotEmpty(page.FindAll(".open-answer button"));
        Assert.DoesNotContain("\"unknown\"", stored, StringComparison.Ordinal);
    }

    /// <summary>Beantwortet den Referenzfall bis zum Nettolohn, lässt ihn leer und drückt «Zur Auswertung».</summary>
    private IRenderedComponent<Fragebogen> OpenEarlyEvaluation()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        new QuestionnaireDriver(page, State, Year2026).AnswerUntil(RepositoryCatalogs.CaseProfile(2026, "referenzfall"), position => position == NetSalary);
        Button(page, "Zur Auswertung").Click();
        Assert.Equal("uebersicht", State.Position);
        return page;
    }

    private static IElement OpenAnswer(IRenderedComponent<Fragebogen> page, string question) =>
        page.FindAll(".open-answer").Single(element => element.QuerySelector("span")!.TextContent == $"Noch nicht beantwortet: {question}");

    private static IElement OverviewCard(IRenderedComponent<Fragebogen> page, string title) =>
        page.FindAll(".overview-card").Single(card => card.QuerySelector("h3")!.TextContent == title);
}
