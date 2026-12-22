using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using AngleSharp.Dom;

using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.Resources;
using TaxBear.Web.Tests.Questionnaire;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>
/// Die Auswertung im Fragebogen (Task 4.1): gerechnet im Browser ohne weitere Requests ausser den zwei Nachrichten für
/// die Nutzungszahlen (Task 5.3), «Ändern» bei einer offenen Antwort führt zum Schritt der Frage (Plan 002,
/// Entscheidungsprotokoll vom 2026-12-21), und nach einer Änderung zeigt die Auswertung den neuen Stand.
/// </summary>
public sealed class EvaluationPageTests : QuestionnaireTestContext
{
    private const int TaxYear = RepositoryCatalogs.TaxYear;

    /// <summary>Der Stand, mit dem tests/TaxBear.E2E/EvaluationTests.cs die Auswertung im Browser öffnet.</summary>
    private const string BrowserStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026.json";

    private static readonly TaxYearCatalog Catalog = RepositoryCatalogs.Of(TaxYear);
    private static readonly TaxYearParameters Parameters = TaxYearParameters.From(Catalog);
    private static readonly QuestionFlow Flow = QuestionFlow.Compile(Catalog).Flow!;

    [Fact]
    public void The_evaluation_needs_no_further_requests()
    {
        Server.Serve(includesUnverified: true, Catalog);
        Stored(null);
        var page = Open();
        var requests = Server.Requests.ToList();

        new QuestionnaireDriver(page, State, Catalog).Complete(RepositoryCatalogs.CaseProfile(TaxYear, "referenzfall"));

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.NotEmpty(page.FindAll(".result-card"));
        Assert.Equal([.. requests, "/api/stats/event", "/api/stats/event"], Server.Requests);
        Assert.Equal(["""{"event":"started"}""", """{"event":"completed"}"""], Server.UsagePosts.Select(post => post.Body));
    }

    /// <summary>
    /// Die Abzüge liest der Client erst für die Auswertung (Entscheidungsprotokoll vom 2026-12-15, Task 5.4b): Lassen sie
    /// sich nicht lesen, startet der Fragebogen trotzdem, und die Auswertung zeigt eine Meldung statt der Ergebnisse, ohne
    /// neuen Request; «Deine Antworten» bleibt.
    /// </summary>
    [Fact]
    public void Deductions_are_read_only_for_the_evaluation()
    {
        Server.Serve(includesUnverified: true, Catalog).Respond($"/api/catalog/{TaxYear}", WithUnreadableDeductions(Catalog));
        Stored(null);

        var page = Open();
        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        Assert.Empty(page.FindAll("[role=alert]"));

        new QuestionnaireDriver(page, State, Catalog).Complete(RepositoryCatalogs.CaseProfile(TaxYear, "referenzfall"));

        Assert.Equal(QuestionnaireStep.OverviewKey, State.Position);
        Assert.Equal("Deine Auswertung", Heading(page));
        var alert = Assert.Single(page.FindAll("[role=alert]"));
        Assert.Equal("Die Auswertung konnte nicht geladen werden. Lade die Seite neu und versuche es noch einmal.", alert.TextContent);

        // Wie der Fehler beim Laden des Fragebogens eine Zusammenfassung mit dem Symbol Fehler (Plan 002,
        // Entscheidungsprotokoll vom 2026-12-20); ohne Auswertung gibt es keine linke Spalte.
        Assert.Equal(["p", "error-summary", "result-intro"], [alert.LocalName, alert.ClassName, alert.ParentElement!.ClassName]);
        Assert.Equal(["#i-fehler"], alert.QuerySelectorAll("use").Select(use => use.GetAttribute("href")));
        Assert.Equal(["questionnaire", "questionnaire-result"], page.Find("h1").ParentElement!.ClassList);
        Assert.Empty(page.FindAll(".result-aside"));
        Assert.Empty(page.FindAll(".result-card"));
        Assert.Empty(page.FindAll(".checklist-open"));
        Assert.Equal("Deine Antworten", page.Find("#overview-title").TextContent);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find("#evaluation-title"));
        Assert.Equal(["/api/catalog", $"/api/catalog/{TaxYear}", "/api/stats/event", "/api/stats/event"], Server.Requests);
    }

    /// <summary>
    /// Simulierter Usability-Test, Aufgabe 3 (#82): Wer nur seine Krankheitskosten einträgt, sieht auf der Karte, dass das
    /// Reineinkommen fehlt, kommt mit einem Klick zur Frage und sieht danach den abziehbaren Betrag.
    /// </summary>
    [Fact]
    public void An_amount_without_net_income_leads_to_the_question_and_then_shows_the_deduction()
    {
        Server.Serve(includesUnverified: true, Catalog);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Catalog);
        driver.Complete(RepositoryCatalogs.CaseProfile(TaxYear, "referenzfall") with
        {
            MedicalCosts = Answer.Of(true),
            MedicalCostsAmount = Answer.Of(6500m),
            NetIncomeBe = Answer<decimal>.NotAsked,
            NetIncomeCh = Answer<decimal>.NotAsked,
        });

        IElement Note() => page.Find("article[aria-labelledby='abzug-krankheitskosten'] > .pending-amount");
        Assert.Equal("Dein Betrag von CHF 6'500 ist gespeichert. Für die Berechnung fehlt noch:", Note().QuerySelector("p")!.TextContent);
        Assert.Equal(["Reineinkommen beim Kanton ergänzen", "Reineinkommen beim Bund ergänzen"], Note().QuerySelectorAll("button").Select(button => button.TextContent));

        Note().QuerySelector("button")!.Click();
        Assert.Equal("einkommen@household#reineinkommen-be", State.Position);
        page.Find("#q-reineinkommen-be-household").Change("40000");
        Button(page, "Zur Auswertung").Click();

        Assert.Equal(["Reineinkommen beim Bund ergänzen"], Note().QuerySelectorAll("button").Select(button => button.TextContent));
        Assert.Contains("CHF ", page.Find("article[aria-labelledby='abzug-krankheitskosten'] .result-glance").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Change_on_an_open_answer_leads_to_the_card_and_back_to_the_new_evaluation()
    {
        var (profile, open) = ProfileWithOpenAnswer();
        Server.Serve(includesUnverified: true, Catalog);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Catalog);
        driver.Complete(profile);
        var texts = Services.GetRequiredService<IStringLocalizer<Texts>>();
        var question = UiText.Of(open.Question!.Question.Text);
        var buttons = page.FindAll(".open-answer button")
            .Where(button => button.GetAttribute("aria-label")!.EndsWith(question, StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(buttons);

        // «Ändern» steht in der Karte; erst aufgeklappt ist es zu sehen.
        var card = buttons[0].Closest("article.result-card")!.GetAttribute("aria-labelledby")!;
        page.Find($"#{card} > button").Click();
        Assert.Equal([card], OpenCards(page));
        page.FindAll(".open-answer button").First(button => button.GetAttribute("aria-label")!.EndsWith(question, StringComparison.Ordinal)).Click();

        Assert.Equal(QuestionnaireStep.KeyOf(open.Card!, open.Question!), State.Position);
        Assert.Equal(question, Heading(page));
        Assert.StartsWith(UiText.CardTitle(texts, open.Card!, QuestionFlow.PersonCount(driver.Walk.Profile) > 1), Position(page), StringComparison.Ordinal);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find(".question-step h2"));

        // Mit der Antwort des Referenzfalls statt «weiss nicht» verschwindet die offene Antwort aus der Auswertung.
        driver.AnswerStep(RepositoryCatalogs.CaseProfile(TaxYear, "referenzfall"));
        Button(page, "Zur Auswertung").Click();

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.DoesNotContain(page.FindAll(".open-answer button"), button => button.GetAttribute("aria-label")!.EndsWith(question, StringComparison.Ordinal));
        Assert.Empty(OpenCards(page));
    }

    /// <summary>
    /// Alle Karten sind zu Beginn zugeklappt. Offene Karten bleiben offen, solange die Auswertung steht, auch über die
    /// Checkliste (ChecklistPageTests); nach «Zurück», «Ändern» oder neu laden entsteht die Auswertung neu, und alle sind
    /// wieder zu (Plan 002, Entscheidungsprotokoll vom 2026-12-20). TaxBear speichert nicht, welche Karten offen sind.
    /// </summary>
    [Fact]
    public void Cards_start_closed_and_back_closes_them_again()
    {
        Server.Serve(includesUnverified: true, Catalog);
        Stored(File.ReadAllText(RepositoryLayout.PathOf(BrowserStatePath)));
        var page = Open();
        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal(["questionnaire", "questionnaire-result"], page.Find("h1").ParentElement!.ClassList);
        Assert.NotEmpty(page.FindAll(".result-card-toggle"));
        Assert.Empty(OpenCards(page));

        page.FindAll(".result-card-toggle")[0].Click();
        page.FindAll(".result-card-toggle")[^1].Click();

        Assert.Equal(2, OpenCards(page).Count);
        Assert.DoesNotContain(Storage.Calls, call => call.Identifier.EndsWith(".setItem", StringComparison.Ordinal));

        Button(page, "Zurück").Click();
        Assert.NotEqual("Deine Auswertung", Heading(page));
        Continue(page);

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Empty(OpenCards(page));
    }

    /// <summary>
    /// Die Browser-Tests öffnen die Auswertung mit dem Stand, den der Client nach dem Referenzfall in den sessionStorage
    /// schreibt. Ändern sich Fragen oder Format, entsteht hier die neue Fassung.
    /// </summary>
    [Fact]
    public void Stored_state_for_the_browser_tests_is_up_to_date()
    {
        Server.Serve(includesUnverified: true, Catalog);
        Stored(null);
        var page = Open();

        new QuestionnaireDriver(page, State, Catalog).Complete(RepositoryCatalogs.CaseProfile(TaxYear, "referenzfall"));

        Assert.Equal(QuestionnaireStep.OverviewKey, State.Position);
        var expected = JsonNode.Parse(LastWrite())!.ToJsonString(new JsonSerializerOptions { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n";
        var path = RepositoryLayout.PathOf(BrowserStatePath);
        var actual = File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n") : string.Empty;
        if (actual != expected)
        {
            var generated = Path.Combine(AppContext.BaseDirectory, "referenzfall-2026.json");
            File.WriteAllText(generated, expected);
            Assert.Fail($"{BrowserStatePath} passt nicht zum Fragebogen. Die neue Fassung liegt in {generated}; kopiere sie nach {BrowserStatePath}.");
        }
    }

    /// <summary>Die IDs der Titel offener Karten, in der Reihenfolge der Seite.</summary>
    private static List<string> OpenCards(IRenderedComponent<Fragebogen> page) =>
        [.. page.FindAll(".result-card-toggle[aria-expanded='true']").Select(toggle => toggle.ParentElement!.Id!)];

    /// <summary>Das JSON des Katalogs mit Abzügen, die nicht zum Vertrag passen; alles andere lässt sich lesen.</summary>
    private static string WithUnreadableDeductions(TaxYearCatalog catalog)
    {
        var json = JsonNode.Parse(RepositoryCatalogs.Json(catalog))!.AsObject();
        json["deductions"] = new JsonArray(new JsonObject { ["id"] = 1 });
        return json.ToJsonString();
    }

    /// <summary>
    /// Der Referenzfall mit «weiss nicht» auf der ersten sichtbaren Ja/Nein- oder Auswahlfrage mit Antwort, die das anbietet
    /// und eine offene Antwort in der Auswertung ergibt. Die Antwort wählt die Person mit einem Optionsfeld.
    /// </summary>
    private static (TaxpayerProfile Profile, OpenAnswerView Open) ProfileWithOpenAnswer()
    {
        var reference = RepositoryCatalogs.CaseProfile(TaxYear, "referenzfall");
        foreach (var card in Flow.Walk(reference, Parameters).Cards)
        {
            foreach (var question in card.Questions.Where(question => question.Question.AllowUnknown == true
                && question.Target.Kind is FieldKind.YesNo or FieldKind.Choice
                && !CardSteps.IsTopic(card.Card, question)
                && ProfileEdits.Get(reference, card.Scope, question.Target, TaxYear).State == AnswerState.Answered))
            {
                var profile = ProfileEdits.Set(reference, card.Scope, question.Target, FieldValue.Unknown);
                var open = EvaluationBuilder.Build(Catalog, Parameters, Flow.Walk(profile, Parameters), RuleRegistry.All)
                    .Groups.SelectMany(group => group.Cards)
                    .SelectMany(result => result.Scopes)
                    .SelectMany(scope => scope.OpenAnswers)
                    .FirstOrDefault(view => view.Card is not null && view.Question?.Question.Id == question.Question.Id);
                if (open is not null)
                {
                    return (profile, open);
                }
            }
        }

        throw new InvalidOperationException("Keine Frage im Referenzfall ergibt mit «weiss nicht» eine offene Antwort.");
    }
}
