using System.Net;
using System.Text.Json;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;

using TaxBear.Domain;
using TaxBear.Domain.Evaluation;
using TaxBear.Web.Client.Evaluation;
using TaxBear.Web.Tests.Questionnaire;

using static TaxBear.Web.Tests.Evaluation.EvaluationModels;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>
/// «Fehler melden» und «Abzug fehlt» in der Auswertung (Task 5.2, AK-5.1; Entscheidungsprotokoll vom 2026-12-15): Knopf
/// auf jeder Karte und am Ende, Formular mit Hinweis, genau ein Request mit genau vier Feldern erst auf «Senden», Fokus und
/// Meldungen bei Fehlern.
/// </summary>
public sealed class FeedbackPanelTests : QuestionnaireTestContext
{
    private const string CardA = "article[aria-labelledby='abzug-a']";
    private const string TipE = "article[aria-labelledby='tipp-e']";
    private const string Missing = "section.feedback-missing";

    private const string Hint =
        "Bitte trag keine persönlichen Angaben ein, etwa deinen Namen, deine Adresse oder deine Beträge. Gespeichert werden " +
        "nur dein Text, die Art der Meldung, der Abzug, das Steuerjahr und der Zeitpunkt. Deine Antworten schickt TaxBear " +
        "nicht mit. Höchstens 1'000 Zeichen.";

    private const string MissingHint =
        "Bitte trag keine persönlichen Angaben ein, etwa deinen Namen, deine Adresse oder deine Beträge. Gespeichert werden " +
        "nur dein Text, die Art der Meldung, das Steuerjahr und der Zeitpunkt. Deine Antworten schickt TaxBear nicht mit. " +
        "Höchstens 1'000 Zeichen.";

    private const string Saved = "Danke! Deine Meldung ist gespeichert.";
    private const string TooMany = "Im Moment nimmt TaxBear keine weiteren Meldungen an. Bitte versuch es in ein paar Minuten noch einmal.";
    private const string Failed = "Die Meldung konnte nicht gespeichert werden. Bitte versuch es später noch einmal.";

    public static TheoryData<HttpStatusCode?> Failures => new()
    {
        HttpStatusCode.BadRequest,
        HttpStatusCode.RequestEntityTooLarge,
        HttpStatusCode.InternalServerError,
        HttpStatusCode.ServiceUnavailable,
        (HttpStatusCode?)null,
    };

    [Fact]
    public void Every_card_and_tip_has_a_report_button_named_after_it()
    {
        var view = RenderView(Evaluation());

        var reports = view.FindAll(".result-card .feedback > button");
        Assert.Equal(
            ["Fehler melden: Titel a", "Fehler melden: Titel b", "Fehler melden: Titel e", "Fehler melden: Säule 3a"],
            reports.Select(button => button.GetAttribute("aria-label")));
        Assert.All(reports, button =>
        {
            Assert.Equal("Fehler melden", button.TextContent);
            Assert.Equal("button", button.GetAttribute("type"));
            Assert.Equal("false", button.GetAttribute("aria-expanded"));
            Assert.Null(button.GetAttribute("aria-controls"));
        });
        Assert.All(view.FindAll(".feedback"), panel => Assert.Contains("no-print", panel.ClassList));
        Assert.Empty(view.FindAll("form, textarea"));
        Assert.Empty(Server.Requests);
    }

    /// <summary>«Fehlt ein Abzug?» steht am Ende der Auswertung, auch ohne Ergebnisse, und nicht im Druck.</summary>
    [Fact]
    public void Missing_deduction_comes_last_even_without_results()
    {
        foreach (var evaluation in new[] { Evaluation(), new TaxEvaluation(2026, [], []) })
        {
            var view = RenderView(evaluation);

            var missing = view.Find("section.evaluation > .result-groups").Children.Last();
            Assert.Contains("feedback-missing", missing.ClassList);
            Assert.Contains("no-print", missing.ClassList);
            Assert.Equal("fehlt-ein-abzug", missing.GetAttribute("aria-labelledby"));
            Assert.Equal("Fehlt ein Abzug?", missing.QuerySelector("h3#fehlt-ein-abzug")!.TextContent);
            Assert.Equal(
                "Vermisst du einen Abzug, der zu deiner Situation passt? Dann kannst du ihn hier melden.",
                missing.QuerySelector("h3 + p")!.TextContent);
            var button = missing.QuerySelector(".feedback > button")!;
            Assert.Equal("Abzug fehlt", button.TextContent);
            Assert.Null(button.GetAttribute("aria-label"));
            Assert.Equal("false", button.GetAttribute("aria-expanded"));
        }
    }

    [Fact]
    public void Opening_shows_the_form_with_the_hint_and_focuses_the_text()
    {
        var view = RenderView(Evaluation());

        Toggle(view, CardA).Click();

        var toggle = Toggle(view, CardA);
        Assert.Equal("true", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("meldung-abzug-a-formular", toggle.GetAttribute("aria-controls"));
        var form = view.Find($"{CardA} form#meldung-abzug-a-formular");
        var label = form.QuerySelector("label")!;
        Assert.Equal("Was stimmt bei diesem Abzug nicht?", label.TextContent);
        Assert.Equal("meldung-abzug-a-text", label.GetAttribute("for"));
        Assert.Equal(Hint, form.QuerySelector("p.hint#meldung-abzug-a-hinweis")!.TextContent);
        var text = form.QuerySelector("textarea#meldung-abzug-a-text")!;
        Assert.Equal("1000", text.GetAttribute("maxlength"));
        Assert.Equal("meldung-abzug-a-hinweis", text.GetAttribute("aria-describedby"));
        Assert.Null(text.GetAttribute("aria-invalid"));
        Assert.Equal(["Senden", "Abbrechen"], form.QuerySelectorAll("button").Select(button => button.TextContent));
        Assert.Equal(["submit", "button"], form.QuerySelectorAll("button").Select(button => button.GetAttribute("type")));
        Assert.Empty(form.QuerySelectorAll(".field-error, .feedback-failure"));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(text);
        Assert.Single(view.FindAll("form"));
        Assert.Empty(Server.Requests);
    }

    [Fact]
    public void Tips_and_missing_deductions_ask_their_own_question()
    {
        var view = RenderView(Evaluation());

        Toggle(view, TipE).Click();
        Toggle(view, Missing).Click();

        Assert.Equal("Was stimmt bei diesem Tipp nicht?", view.Find($"{TipE} label[for='meldung-tipp-e-text']").TextContent);
        Assert.Equal(Hint, view.Find("#meldung-tipp-e-hinweis").TextContent);
        Assert.Equal("Welcher Abzug fehlt?", view.Find($"{Missing} label[for='meldung-fehlt-text']").TextContent);
        Assert.Equal(MissingHint, view.Find("#meldung-fehlt-hinweis").TextContent);
    }

    /// <summary>Eine Karte und ein Tipp zum selben Abzug haben verschiedene IDs, auch mit offenen Formularen.</summary>
    [Fact]
    public void Ids_stay_unique_with_every_form_open()
    {
        var view = RenderView(Evaluation());

        foreach (var container in new[] { CardA, "article[aria-labelledby='abzug-b']", "article[aria-labelledby='abzug-e']", TipE, Missing })
        {
            Toggle(view, container).Click();
        }

        var ids = view.FindAll("[id]").Select(element => element.Id!).ToList();
        Assert.Equal(5, view.FindAll("form").Count);
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Sending_posts_exactly_year_kind_rule_and_text()
    {
        var view = RenderView(Evaluation(2027));
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("  Der Höchstbetrag\nstimmt nicht.\n ");

        view.Find("#meldung-abzug-a-formular").Submit();

        view.WaitForAssertion(() => Assert.Empty(view.FindAll("form")));
        AssertPosted(2027, "wrong", "a", "Der Höchstbetrag\nstimmt nicht.");
        AssertSaved(view, CardA);
    }

    [Fact]
    public void Sending_from_a_tip_names_the_deduction_of_the_tip()
    {
        var view = RenderView(Evaluation());
        Toggle(view, TipE).Click();
        view.Find("#meldung-tipp-e-text").Input("Der Tipp passt nicht.");

        view.Find("#meldung-tipp-e-formular").Submit();

        view.WaitForAssertion(() => Assert.Empty(view.FindAll("form")));
        AssertPosted(2026, "wrong", "e", "Der Tipp passt nicht.");
        AssertSaved(view, TipE);
    }

    [Fact]
    public void Missing_deduction_is_sent_without_a_rule()
    {
        var view = RenderView(new TaxEvaluation(2026, [], []));
        Toggle(view, Missing).Click();
        view.Find("#meldung-fehlt-text").Input("Es fehlt der Abzug für Velofahrten.");

        view.Find("#meldung-fehlt-formular").Submit();

        view.WaitForAssertion(() => Assert.Empty(view.FindAll("form")));
        AssertPosted(2026, "missing", null, "Es fehlt der Abzug für Velofahrten.");
        AssertSaved(view, Missing);
    }

    [Fact]
    public void Empty_text_is_not_sent()
    {
        var view = RenderView(Evaluation());
        Toggle(view, CardA).Click();
        Toggle(view, Missing).Click();
        var missingText = ReferenceId(view.Find("#meldung-fehlt-text"));
        view.Find("#meldung-abzug-a-text").Input(" \n\t ");

        view.Find("#meldung-abzug-a-formular").Submit();
        view.Find("#meldung-fehlt-formular").Submit();

        AssertEmptyError(view, "meldung-abzug-a", "Bitte beschreib kurz, was nicht stimmt.");
        AssertEmptyError(view, "meldung-fehlt", "Bitte schreib, welcher Abzug fehlt.");
        Assert.Equal(missingText, FocusedId());
        Assert.Empty(Server.Requests);

        // Sobald die Person tippt, verschwindet die Fehlermeldung; die des anderen Formulars bleibt.
        view.Find("#meldung-abzug-a-text").Input("Jetzt mit Text.");
        Assert.Empty(view.FindAll("#meldung-abzug-a-fehler"));
        var text = view.Find("#meldung-abzug-a-text");
        Assert.Null(text.GetAttribute("aria-invalid"));
        Assert.Equal("meldung-abzug-a-hinweis", text.GetAttribute("aria-describedby"));
        AssertEmptyError(view, "meldung-fehlt", "Bitte schreib, welcher Abzug fehlt.");

        view.Find("#meldung-abzug-a-formular").Submit();

        view.WaitForAssertion(() => Assert.Empty(view.FindAll("#meldung-abzug-a-formular")));
        AssertPosted(2026, "wrong", "a", "Jetzt mit Text.");
    }

    /// <summary>Bei 429 bleibt der Text im Feld, und die Meldung sagt, dass es später wieder geht.</summary>
    [Fact]
    public void Too_many_requests_keep_the_text()
    {
        Server.FeedbackStatus = HttpStatusCode.TooManyRequests;
        var view = RenderView(Evaluation());
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("Der Höchstbetrag stimmt nicht.");

        view.Find("#meldung-abzug-a-formular").Submit();

        view.WaitForAssertion(() => Assert.Equal(TooMany, view.Find($"{CardA} .feedback-failure").TextContent));
        AssertStillOpen(view, "Der Höchstbetrag stimmt nicht.");
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(view.Find($"{CardA} .feedback-failure"));

        // Wie im Entwurf eine Zusammenfassung mit dem Symbol Fehler (Spec 002, Task 2.6).
        var failure = view.Find($"{CardA} .feedback-failure");
        Assert.Equal(["error-summary", "feedback-failure"], failure.ClassList);
        Assert.Equal(["#i-fehler"], Icons(failure));

        Server.FeedbackStatus = HttpStatusCode.InternalServerError;
        view.Find("#meldung-abzug-a-formular").Submit();

        view.WaitForAssertion(() => Assert.Equal(Failed, view.Find($"{CardA} .feedback-failure").TextContent));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(view.Find($"{CardA} .feedback-failure"));
        Assert.Equal(2, Server.Posts.Count);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public void Other_failures_keep_the_text(HttpStatusCode? status)
    {
        Server.FeedbackStatus = status;
        var view = RenderView(Evaluation());
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("Der Höchstbetrag stimmt nicht.");

        view.Find("#meldung-abzug-a-formular").Submit();

        view.WaitForAssertion(() => Assert.Equal(Failed, view.Find($"{CardA} .feedback-failure").TextContent));
        AssertStillOpen(view, "Der Höchstbetrag stimmt nicht.");
        Assert.Empty(view.FindAll($"{CardA} [role=status] p"));
    }

    [Fact]
    public void Cancel_sends_nothing_forgets_the_text_and_returns_the_focus()
    {
        var view = RenderView(Evaluation());
        var toggle = ReferenceId(Toggle(view, CardA));
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("Doch nicht.");

        view.FindAll($"{CardA} form button").Single(button => button.TextContent == "Abbrechen").Click();

        Assert.Empty(view.FindAll("form"));
        Assert.Equal("false", Toggle(view, CardA).GetAttribute("aria-expanded"));
        Assert.Equal(toggle, FocusedId());
        Toggle(view, CardA).Click();
        Assert.Equal(string.Empty, TextOf(view.Find("#meldung-abzug-a-text")));
        Assert.Empty(Server.Requests);
    }

    [Fact]
    public void Button_closes_the_open_form_again()
    {
        var view = RenderView(Evaluation());
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("Doch nicht.");

        Toggle(view, CardA).Click();

        Assert.Empty(view.FindAll("form"));
        Assert.Equal("false", Toggle(view, CardA).GetAttribute("aria-expanded"));
        Toggle(view, CardA).Click();
        Assert.Equal(string.Empty, TextOf(view.Find("#meldung-abzug-a-text")));
        Assert.Empty(Server.Requests);
    }

    /// <summary>Ein zweites «Senden», während die erste Meldung unterwegs ist, schickt nichts.</summary>
    [Fact]
    public void Sends_once_while_the_server_answers()
    {
        var answer = new TaskCompletionSource();
        Server.FeedbackDelay = answer.Task;
        var view = RenderView(Evaluation());
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("Einmal.");

        _ = view.Find("#meldung-abzug-a-formular").SubmitAsync();
        view.WaitForAssertion(() => Assert.Single(Server.Posts));
        _ = view.Find("#meldung-abzug-a-formular").SubmitAsync();
        answer.SetResult();

        view.WaitForAssertion(() => Assert.Empty(view.FindAll("form")));
        Assert.Single(Server.Posts);
        AssertSaved(view, CardA);
    }

    /// <summary>Nach dem Senden beginnt die nächste Meldung leer, und der Dank verschwindet.</summary>
    [Fact]
    public void Opening_again_after_sending_starts_empty()
    {
        var view = RenderView(Evaluation());
        Toggle(view, CardA).Click();
        view.Find("#meldung-abzug-a-text").Input("Erste Meldung.");
        view.Find("#meldung-abzug-a-formular").Submit();
        view.WaitForAssertion(() => Assert.Empty(view.FindAll("form")));

        Toggle(view, CardA).Click();

        Assert.Empty(view.FindAll($"{CardA} [role=status] p"));
        Assert.Equal(string.Empty, TextOf(view.Find("#meldung-abzug-a-text")));
    }

    private static TaxEvaluation Evaluation(int taxYear = 2026) => new(
        taxYear,
        [
            new CardGroup(ResultGroup.Likely, [Card("a"), Card("b")]),
            new CardGroup(ResultGroup.NeedsCheck, [Card("e", ResultGroup.NeedsCheck)]),
        ],
        [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], [])]);

    private static IElement Toggle(IRenderedComponent<EvaluationView> view, string container) => view.Find($"{container} .feedback > button");

    /// <summary>
    /// Die ID der Elementreferenz. bUnit schreibt sie nur ins Markup des Renders, in dem das Element entsteht; für den Fokus
    /// auf ein Element, das bleibt, merkt sich der Test sie deshalb gleich danach.
    /// </summary>
    private static string ReferenceId(IElement element)
    {
        var id = element.GetAttribute("blazor:elementreference");
        Assert.False(string.IsNullOrEmpty(id), "Das Element ist nicht frisch gerendert.");
        return id!;
    }

    /// <summary>Der Text im Feld, ob der Renderer ihn als Attribut oder als Inhalt schreibt.</summary>
    private static string TextOf(IElement textArea) => textArea.GetAttribute("value") ?? textArea.TextContent;

    private static string?[] Icons(IElement element) => [.. element.QuerySelectorAll("use").Select(use => use.GetAttribute("href"))];

    private static void AssertEmptyError(IRenderedComponent<EvaluationView> view, string id, string error)
    {
        Assert.Equal(error, view.Find($"p.field-error#{id}-fehler").TextContent);
        Assert.Equal(["#i-fehler"], Icons(view.Find($"#{id}-fehler")));
        var text = view.Find($"#{id}-text");
        Assert.Equal("true", text.GetAttribute("aria-invalid"));
        Assert.Equal($"{id}-hinweis {id}-fehler", text.GetAttribute("aria-describedby"));
    }

    /// <summary>Die ID der Elementreferenz, auf die der Client zuletzt den Fokus gesetzt hat.</summary>
    private string FocusedId() => Assert.IsType<ElementReference>(LastFocus().Arguments[0]).Id;

    private void AssertStillOpen(IRenderedComponent<EvaluationView> view, string text)
    {
        Assert.Equal(text, TextOf(view.Find("#meldung-abzug-a-text")));
        Assert.Equal("true", Toggle(view, CardA).GetAttribute("aria-expanded"));
        Assert.Null(view.Find("#meldung-abzug-a-text").GetAttribute("aria-invalid"));
    }

    private void AssertPosted(int year, string kind, string? ruleId, string message)
    {
        var post = Assert.Single(Server.Posts);
        Assert.Equal("application/json; charset=utf-8", post.ContentType);
        using var json = JsonDocument.Parse(post.Body);
        Assert.Equal(["year", "kind", "ruleId", "message"], json.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(year, json.RootElement.GetProperty("year").GetInt32());
        Assert.Equal(kind, json.RootElement.GetProperty("kind").GetString());
        Assert.Equal(ruleId, json.RootElement.GetProperty("ruleId").GetString());
        Assert.Equal(ruleId is null ? JsonValueKind.Null : JsonValueKind.String, json.RootElement.GetProperty("ruleId").ValueKind);
        Assert.Equal(message, json.RootElement.GetProperty("message").GetString());
        Assert.Equal(["/api/feedback"], Server.Requests);
    }

    private void AssertSaved(IRenderedComponent<EvaluationView> view, string container)
    {
        var status = view.Find($"{container} .feedback [role=status] p.status-message");
        Assert.Equal(Saved, status.TextContent);
        Assert.Equal(["#i-haekchen"], Icons(status));
        Assert.Equal("-1", status.GetAttribute("tabindex"));
        Assert.Equal("false", Toggle(view, container).GetAttribute("aria-expanded"));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(status);
    }

    private IRenderedComponent<EvaluationView> RenderView(TaxEvaluation evaluation) =>
        Render<EvaluationView>(parameters => parameters
            .Add(view => view.Evaluation, evaluation)
            .Add(view => view.OnChange, _ => { })
            .Add(view => view.OnChecklist, () => { })
            .Add(view => view.OpenCards, new HashSet<string>(StringComparer.Ordinal)));
}
