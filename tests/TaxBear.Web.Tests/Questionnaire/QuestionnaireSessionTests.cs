using System.Globalization;
using System.Text.Json;

using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Questionnaire;
using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Catalogs;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Ablauf in Schritten, ohne Rendern (Spec 002, AK-4.2, AK-4.3 und AK-4.6; Plan 002, Abschnitt 8): Schlüssel der Schritte,
/// «Weiter» je Schritt, Vorgaben beim Verlassen, Fortschritt und Stände von vor US-4 im sessionStorage und im
/// localStorage.
/// </summary>
public sealed class QuestionnaireSessionTests : IDisposable
{
    private const string Key = QuestionnaireState.StorageKey;

    /// <summary>Ein Stand von vor US-4 mitten in der Karte «Haushalt»: Zivilstand beantwortet, Wohnsituation offen.</summary>
    private const string OldHousehold = """{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"marital_status":"single","persons":[{}]}}""";

    /// <summary>Der vollständige Referenzfall, wie ihn TaxBear vor US-4 gespeichert hat: Karten in «besucht», Stelle Übersicht.</summary>
    private const string OldReferencePath = "tests/TaxBear.E2E/Data/referenzfall-2026-vor-us4.json";

    private static readonly TaxpayerProfile Referenzfall = RepositoryCatalogs.CaseProfile(2026, "referenzfall");

    private readonly FakeCatalogServer server = new();
    private readonly FakeBrowserStorage storage = new();
    private readonly List<string> reported = [];
    private QuestionnaireState state = null!;

    public void Dispose() => server.Dispose();

    [Fact]
    public void No_question_of_a_catalog_is_called_like_the_topic_choice()
    {
        Assert.All(
            RepositoryCatalogs.All,
            catalog => Assert.DoesNotContain(catalog.Questions, question => question.Id == QuestionnaireStep.TopicChoiceId));
    }

    /// <summary>Im Referenzfall hat jeder Schritt seinen eigenen Schlüssel; «besucht» nennt am Ende genau diese Schritte.</summary>
    [Fact]
    public async Task Each_step_has_the_key_of_its_card_and_its_question()
    {
        var session = await OpenAsync();

        await AnswerUntilAsync(session, Referenzfall, QuestionnaireStep.OverviewKey);

        var keys = session.Steps.Select(step => step.Key).ToList();
        Assert.Equal(
            [
                "steuerpflicht@household#wohnsitz",
                "steuerpflicht@household#ganzes-jahr",
                "steuerpflicht@household#quellensteuer",
                "haushalt@household#zivilstand",
                "haushalt@household#wohnsituation",
                "haushalt@household#kinder",
                "haushalt@household#unterstuetzte",
                "erwerb@person:1#erwerb",
            ],
            keys.Take(8));
        Assert.Contains("erwerb@person:1#nettolohn", keys);
        Assert.Contains("themen@person:1#themenwahl", keys);
        Assert.Contains("themen-haushalt@household#themenwahl", keys);
        Assert.Equal(34, keys.Count);
        Assert.Equal(keys.Order(StringComparer.Ordinal), state.Visited.Order(StringComparer.Ordinal));
        Assert.Contains("\"position\":\"uebersicht\"", storage.Tab[Key], StringComparison.Ordinal);
        Assert.Equal("erwerb@person:1", QuestionnaireStep.CardKeyOf("erwerb@person:1#nettolohn"));
        Assert.Equal("erwerb@person:1", QuestionnaireStep.CardKeyOf("erwerb@person:1"));
    }

    [Fact]
    public async Task Continue_checks_only_the_question_of_its_step()
    {
        var session = await OpenAsync();
        Assert.Equal("steuerpflicht@household#wohnsitz", session.Current.Key);

        await session.SetAsync(session.Current.Step!.Question!, Scope.Household, FieldValue.YesNo(true));
        Assert.True(await session.ContinueAsync());

        Assert.Empty(session.Problems);
        Assert.Equal("steuerpflicht@household#ganzes-jahr", session.Current.Key);
        Assert.Contains("\"position\":\"steuerpflicht@household#ganzes-jahr\",\"visited\":[\"steuerpflicht@household#wohnsitz\"]", storage.Tab[Key], StringComparison.Ordinal);

        Assert.False(await session.ContinueAsync());
        Assert.Equal("steuerpflicht@household#ganzes-jahr", session.Current.Key);
        var problem = Assert.Single(session.Problems);
        Assert.Equal("ganzes-jahr@household", problem.Key);
        Assert.Equal(ProblemKind.Choose, problem.Value.Kind);
    }

    /// <summary>Das Ende gilt schon nach der ersten Frage, kommt aber erst nach dem letzten Schritt seiner Karte.</summary>
    [Fact]
    public async Task The_exit_follows_the_last_step_of_its_card()
    {
        var session = await OpenAsync();

        await session.SetAsync(session.Current.Step!.Question!, Scope.Household, FieldValue.YesNo(false));
        Assert.NotNull(session.Walk.Exit);
        Assert.True(await session.ContinueAsync());
        Assert.Equal("steuerpflicht@household#ganzes-jahr", session.Current.Key);
        await session.SetAsync(session.Current.Step!.Question!, Scope.Household, FieldValue.YesNo(true));
        Assert.True(await session.ContinueAsync());
        Assert.Equal("steuerpflicht@household#quellensteuer", session.Current.Key);
        await session.SetAsync(session.Current.Step!.Question!, Scope.Household, FieldValue.YesNo(false));
        Assert.True(await session.ContinueAsync());

        Assert.Equal(StepKind.Exit, session.Current.Kind);
        Assert.Equal(["started", "completed"], reported);
    }

    /// <summary>«Frage n von m» zählt die Schritte der Karte, der Balken die Schritte im ganzen Fragebogen (AK-4.3).</summary>
    [Fact]
    public async Task Progress_counts_the_steps_of_the_card_and_of_the_whole_questionnaire()
    {
        var session = await OpenAsync();

        await AnswerUntilAsync(session, Referenzfall, "haushalt@household#wohnsituation");

        Assert.Equal(new StepPosition(session.Current.Card!, 2, 4), session.PositionInCard);
        Assert.Equal(5, session.Number);
        Assert.Equal(session.Steps.Count, session.Total);
    }

    /// <summary>Antworten bringen Fragen dazu; dann ändern sich beide Zahlen (AK-4.3).</summary>
    [Fact]
    public async Task Progress_changes_when_answers_add_questions()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, "erwerb@person:1#erwerb");
        var total = session.Total;
        Assert.Equal(3, session.PositionInCard!.Value.Total);

        await AnswerAsync(session, Referenzfall);

        Assert.Equal(1, session.PositionInCard!.Value.Number);
        Assert.Equal(8, session.PositionInCard!.Value.Total);
        // Die Erwerbstätigkeit bringt fünf Fragen in diese Karte und weitere Karten wie den Arbeitsweg.
        Assert.True(session.Total >= total + 5, $"Schritte vorher {total}, nachher {session.Total}.");
        Assert.Equal(session.Steps.Count, session.Total);
        Assert.Equal(8, session.Number);
    }

    [Fact]
    public async Task Leaving_the_topic_choice_answers_unchecked_topics_with_no()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, "themen@person:1#themenwahl");
        var step = session.Current.Step!;
        Assert.True(step.IsTopicChoice);
        Assert.True(step.Questions.Count > 5);
        Assert.All(step.Questions, question => Assert.Equal(AnswerState.NotAsked, session.Value(question, step.Card.Scope).State));

        Assert.True(await session.ContinueAsync());

        Assert.All(step.Questions, question => Assert.Equal(FieldValue.YesNo(false), session.Value(question, step.Card.Scope)));
    }

    [Fact]
    public async Task Leaving_a_multiple_choice_without_a_tick_answers_none_of_them()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, "arbeitsweg@person:1#verkehrsmittel");
        var commute = session.Current.Step!.Question!;
        Assert.Equal(AnswerState.NotAsked, session.Value(commute, Scope.Person(1)).State);

        Assert.True(await session.ContinueAsync());

        Assert.Equal(FieldValue.MultiChoice([]), session.Value(commute, Scope.Person(1)));
    }

    [Fact]
    public async Task Back_goes_to_the_last_step_of_the_previous_card()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, "haushalt@household#zivilstand");

        await session.BackAsync();

        Assert.Equal("steuerpflicht@household#quellensteuer", session.Current.Key);
    }

    /// <summary>«Ändern» in «Deine Antworten» nennt die Karte und öffnet ihre erste Frage; der Schlüssel eines Schritts öffnet ihn.</summary>
    [Fact]
    public async Task Going_to_a_card_opens_its_first_question_and_going_to_a_step_opens_it()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, QuestionnaireStep.OverviewKey);

        await session.GoToAsync("haushalt@household");
        Assert.Equal("haushalt@household#zivilstand", session.Current.Key);

        await session.GoToAsync("erwerb@person:1#nettolohn");
        Assert.Equal("erwerb@person:1#nettolohn", session.Current.Key);
    }

    /// <summary>
    /// Ein Stand von vor US-4 im sessionStorage oder im localStorage öffnet die erste Frage ohne Antwort der gespeicherten
    /// Karte; die Antworten bleiben, und die beantworteten Fragen davor gelten als besucht (AK-4.6; Plan 002,
    /// Entscheidungsprotokoll vom 2026-12-21).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_old_position_opens_the_first_question_of_its_card_without_an_answer(bool inTab)
    {
        FakeBrowserStorage.Put(inTab ? storage.Tab : storage.Device, OldHousehold);

        var session = await OpenAsync();

        Assert.Equal("haushalt@household#wohnsituation", session.Current.Key);
        Assert.Equal(2, session.PositionInCard!.Value.Number);
        var zivilstand = session.Steps.Single(step => step.Key == "haushalt@household#zivilstand");
        Assert.Equal(FieldValue.Choice("single"), session.Value(zivilstand.Step!.Question!, Scope.Household));
        Assert.True(session.IsComplete(zivilstand));
        Assert.All(session.Steps.Take(3), step => Assert.True(session.IsComplete(step), step.Key));
        Assert.Equal(["haushalt@household#zivilstand", "steuerpflicht@household"], state.Visited.Order(StringComparer.Ordinal));

        await session.BackAsync();
        Assert.Equal("haushalt@household#zivilstand", session.Current.Key);
    }

    /// <summary>Hat jede Frage der gespeicherten Karte eine Antwort, öffnet sie ihre erste Frage, ohne etwas als besucht zu zählen.</summary>
    [Fact]
    public async Task An_old_position_of_an_answered_card_opens_its_first_question()
    {
        FakeBrowserStorage.Put(storage.Tab, """{"version":1,"taxYear":2026,"position":"steuerpflicht@household","visited":[],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"persons":[{}]}}""");

        var session = await OpenAsync();

        Assert.Equal("steuerpflicht@household#wohnsitz", session.Current.Key);
        Assert.Empty(state.Visited);
    }

    /// <summary>
    /// Der vollständige Referenzfall von vor US-4: Die Karten in «besucht» gelten für alle ihre Schritte, also öffnet er die
    /// Übersicht wie vorher (AK-4.6).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_old_reference_state_still_opens_the_overview(bool inTab)
    {
        var old = await File.ReadAllTextAsync(RepositoryLayout.PathOf(OldReferencePath), TestContext.Current.CancellationToken);
        Assert.Contains("\"position\": \"uebersicht\"", old, StringComparison.Ordinal);
        Assert.DoesNotContain("#", old, StringComparison.Ordinal);
        FakeBrowserStorage.Put(inTab ? storage.Tab : storage.Device, old);

        var session = await OpenAsync();

        Assert.Equal(StepKind.Overview, session.Current.Kind);
        Assert.All(session.Steps, step => Assert.True(session.IsComplete(step), step.Key));
        Assert.Equal(34, session.Total);
    }

    /// <summary>
    /// Spec 002, AK-4.4: In den Karten für den Haushalt gibt es «Zur Auswertung» erst, wenn sie abgeschlossen sind; ab dem
    /// ersten Schritt danach in jedem Schritt, dann auch zurück in diesen Karten. Der Knopf prüft den Schritt wie «Weiter».
    /// </summary>
    [Fact]
    public async Task The_way_to_the_evaluation_opens_after_the_household_cards()
    {
        var session = await OpenAsync();
        while (session.Current.Key != "erwerb@person:1#erwerb")
        {
            Assert.False(session.CanGoToOverview, $"«Zur Auswertung» schon bei {session.Current.Key}.");
            await AnswerAsync(session, Referenzfall);
            Assert.True(await session.ContinueAsync(), $"«Weiter» bleibt bei {session.Current.Key} stehen.");
        }

        Assert.True(session.CanGoToOverview);
        Assert.False(await session.ToOverviewAsync());
        Assert.Equal("erwerb@person:1#erwerb", session.Current.Key);
        Assert.NotEmpty(session.Problems);

        await AnswerAsync(session, Referenzfall);
        Assert.True(await session.ToOverviewAsync());
        Assert.Equal(StepKind.Overview, session.Current.Kind);

        await session.GoToAsync("steuerpflicht@household");
        Assert.True(session.CanGoToOverview);
    }

    /// <summary>
    /// AK-4.4: Die Auswertung vor dem Ende rechnet offene Fragen als «weiss nicht» und nennt sie «Noch nicht beantwortet».
    /// Gespeichert werden nur die Stelle und der besuchte Schritt, keine Antwort. Ein leerer Betrag in einem besuchten
    /// Schritt ist nicht offen (Plan 002, Entscheidungsprotokoll vom 2026-12-21). Mit allen Antworten ist keine Frage offen.
    /// </summary>
    [Fact]
    public async Task The_early_evaluation_fills_open_questions_without_storing_them()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, "erwerb@person:1#nettolohn");
        var answers = AnswersOf(storage.Tab[Key]);

        Assert.True(await session.ToOverviewAsync());
        var evaluation = session.Evaluate();

        Assert.True(evaluation.HasOpenQuestions);
        var open = OpenAnswersOf(evaluation);
        Assert.Contains(open, answer => answer.Unanswered && answer.Question?.Question.Id == "verkehrsmittel");
        Assert.All(open, answer => Assert.True(answer.Unanswered, answer.Answer.Field));
        Assert.DoesNotContain(open, answer => answer.Question?.Question.Id is "erwerb" or "nettolohn");
        Assert.Equal(answers, AnswersOf(storage.Tab[Key]));
        Assert.DoesNotContain("unknown", answers, StringComparison.Ordinal);
        Assert.Contains("\"position\":\"uebersicht\"", storage.Tab[Key], StringComparison.Ordinal);
        Assert.Contains("erwerb@person:1#nettolohn", state.Visited);

        var nettolohn = StepOf(session, "erwerb@person:1#nettolohn");
        var teilzeit = StepOf(session, "erwerb@person:1#teilzeit");
        Assert.False(session.IsOpen(nettolohn.Card, nettolohn.Questions[0]));
        Assert.True(session.IsOpen(teilzeit.Card, teilzeit.Questions[0]));

        // Auch das nächste Speichern, hier mit «Zurück», nimmt nichts von der Ergänzung mit.
        await session.BackAsync();
        Assert.Equal("erwerb@person:1#nettolohn", session.Current.Key);
        Assert.Equal(answers, AnswersOf(storage.Tab[Key]));

        await session.ResumeAsync();
        await AnswerUntilAsync(session, Referenzfall, QuestionnaireStep.OverviewKey);
        evaluation = session.Evaluate();
        Assert.False(evaluation.HasOpenQuestions);
        Assert.DoesNotContain(OpenAnswersOf(evaluation), answer => answer.Unanswered);
    }

    /// <summary>
    /// AK-4.4 und Plan 002, Entscheidungsprotokoll vom 2026-12-21: Aus der Auswertung vor dem Ende führt «Fragebogen
    /// fortsetzen» zum ersten offenen Schritt und «Zurück» zum letzten besuchten. «Beantworten» öffnet den Schritt der
    /// Frage; zeigt der Fragebogen ihn nicht, den ersten offenen Schritt ihrer Karte, sonst den ersten offenen Schritt des
    /// Fragebogens. Mit dem Schlüssel einer Karte den ersten offenen Schritt der Karte. Ein Reload zeigt wieder die
    /// Auswertung.
    /// </summary>
    [Fact]
    public async Task From_the_early_evaluation_the_buttons_lead_to_open_steps()
    {
        var session = await OpenAsync();
        await AnswerUntilAsync(session, Referenzfall, "erwerb@person:1#nettolohn");
        Assert.True(await session.ToOverviewAsync());
        var atOverview = storage.Tab[Key];
        var keys = session.Steps.Select(step => step.Key).ToList();
        var next = keys[keys.IndexOf("erwerb@person:1#nettolohn") + 1];
        var arbeitsweg = keys.First(key => key.StartsWith("arbeitsweg@person:1#", StringComparison.Ordinal));
        Assert.Equal("erwerb@person:1#teilzeit", next);
        Assert.NotEqual(next, arbeitsweg);
        Assert.DoesNotContain("erwerb@person:1#ersatzeinkommen-betrag", keys);
        Assert.DoesNotContain("arbeitsweg@person:1#fahrzeug-gruende", keys);

        await (await ReopenAsync()).ResumeAsync();
        Assert.Equal(next, Position());

        await (await ReopenAsync()).BackAsync();
        Assert.Equal("erwerb@person:1#nettolohn", Position());

        string[][] answers =
        [
            ["erwerb@person:1#pensionskasse", "erwerb@person:1#pensionskasse"],
            ["erwerb@person:1#ersatzeinkommen-betrag", next],
            ["arbeitsweg@person:1#fahrzeug-gruende", arbeitsweg],
            ["kind@child:1#kind-jahrgang", next],
            ["erwerb@person:1", next],
            ["arbeitsweg@person:1", arbeitsweg],
        ];
        foreach (var answer in answers)
        {
            await (await ReopenAsync()).AnswerAsync(answer[0]);
            Assert.True(answer[1] == Position(), $"«Beantworten» mit {answer[0]} öffnet {Position()} statt {answer[1]}.");
        }

        async Task<QuestionnaireSession> ReopenAsync()
        {
            FakeBrowserStorage.Put(storage.Tab, atOverview);
            var reopened = await OpenAsync();
            Assert.Equal(StepKind.Overview, reopened.Current.Kind);
            return reopened;
        }

        string? Position() => state.Position;
    }

    private static string AnswersOf(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("answers").GetRawText();
    }

    private static List<OpenAnswerView> OpenAnswersOf(TaxEvaluation evaluation) =>
        [.. evaluation.Groups.SelectMany(group => group.Cards).SelectMany(card => card.Scopes).SelectMany(scope => scope.OpenAnswers)];

    private static CardStep StepOf(QuestionnaireSession session, string key) => session.Steps.Single(step => step.Key == key).Step!;

    /// <summary>Lädt die Kataloge vom Server im Test, liest den Zustand aus dem Speicher und öffnet den Fragebogen.</summary>
    private async Task<QuestionnaireSession> OpenAsync()
    {
        server.Serve(includesUnverified: true, RepositoryCatalogs.Of(2026));
        var catalogs = await new CatalogClient(server.CreateClient()).LoadAsync();
        state = new QuestionnaireState(storage);
        await state.LoadAsync();
        return new QuestionnaireSession(catalogs, state, reported.Add);
    }

    /// <summary>Beantwortet Schritt für Schritt mit dem Profil und drückt «Weiter», bis die Stelle mit dem Schlüssel kommt.</summary>
    private static async Task AnswerUntilAsync(QuestionnaireSession session, TaxpayerProfile profile, string key)
    {
        while (session.Current.Key != key)
        {
            Assert.True(session.Current.Kind == StepKind.Question, $"Die Stelle {key} kommt nicht; der Fragebogen steht bei {session.Current.Key}.");
            await AnswerAsync(session, profile);
            Assert.True(await session.ContinueAsync(), $"«Weiter» bleibt bei {session.Current.Key} stehen.");
        }
    }

    /// <summary>Gibt im aktuellen Schritt die Antworten des Profils; Fragen ohne Antwort im Profil bleiben leer.</summary>
    private static async Task AnswerAsync(QuestionnaireSession session, TaxpayerProfile profile)
    {
        var step = session.Current.Step!;
        foreach (var question in step.Questions)
        {
            if (question.Target.Kind == FieldKind.List)
            {
                var count = AnswerModel.Items(profile, question.Target.ItemKind!.Value).Count;
                await session.SetTextAsync(question, step.Card.Scope, count.ToString(CultureInfo.InvariantCulture));
            }
            else if (ProfileEdits.Get(profile, step.Card.Scope, question.Target, 2026) is { State: not AnswerState.NotAsked } value)
            {
                await session.SetAsync(question, step.Card.Scope, value);
            }
        }
    }
}
