using System.Text.Json;

using TaxBear.Catalog;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Yaml;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Questionnaire;

/// <summary>
/// Schritte der Fragekarten (Spec 002, AK-4.2; Plan 002, Abschnitt 8): je sichtbare Frage ein Schritt; bei einer Themenwahl
/// zuerst alle sichtbaren Themen in einem Schritt, dann die Folgefragen in der Reihenfolge der Themen, zuletzt die Fragen ohne
/// Thema. Beim Verlassen eines Schritts heisst ein nicht angekreuztes Thema «Nein» und eine Mehrfachauswahl ohne Pflicht
/// ohne Kreuz «nichts davon».
/// </summary>
public sealed class CardStepsTests
{
    private static readonly FlowCard Topics = Compile(
        new CatalogQuestionCard("themen", new CatalogText("Themen"), new CatalogText("Was trifft zu?")),
        Question("saeule-3a", "yes_no", "person.pillar_3a"),
        Question("saeule-3a-betrag", "amount", "person.pillar_3a_amount", "equals: { field: person.pillar_3a, value: true }"),
        Question("computer", "yes_no", "person.computer"),
        Question("weiterbildung", "yes_no", "person.further_education"),
        Question("jahrgang", "year", "person.birth_year", "equals: { field: person.further_education, value: true }"),
        Question("uebrige-berufskosten", "amount", "person.other_professional_costs"));

    private static readonly FlowCard Plain = Compile(
        new CatalogQuestionCard("erwerb", new CatalogText("Erwerb")),
        Question("erwerb", "multi_choice", "person.employment", card: "erwerb"),
        Question("nettolohn", "amount", "person.net_wage", card: "erwerb"),
        Question("arbeitsweg", "multi_choice", "person.commute", card: "erwerb"));

    private static readonly Comparer<FlowQuestion> Comparer = Comparer<FlowQuestion>.Create((left, right) => left.Index.CompareTo(right.Index));

    [Fact]
    public void A_card_without_topics_has_one_step_per_visible_question()
    {
        var card = Visible(Plain, "erwerb", "arbeitsweg");

        var steps = CardSteps.Of(card);

        Assert.Equal(["erwerb", "arbeitsweg"], steps.Select(Describe));
        Assert.All(steps, step => Assert.Same(card, step.Card));
        Assert.DoesNotContain(steps, step => step.IsTopicChoice);
    }

    [Fact]
    public void A_topic_card_starts_with_all_topics_then_follow_ups_by_topic_then_questions_without_topic()
    {
        var steps = CardSteps.Of(Visible(Topics, "saeule-3a", "saeule-3a-betrag", "computer", "weiterbildung", "jahrgang", "uebrige-berufskosten"));

        Assert.Equal(["themenwahl: saeule-3a, computer, weiterbildung", "saeule-3a-betrag", "jahrgang", "uebrige-berufskosten"], steps.Select(Describe));
        Assert.True(steps[0].IsTopicChoice);
        Assert.Null(steps[0].Question);
    }

    [Fact]
    public void Hidden_follow_ups_and_topics_have_no_step()
    {
        Assert.Equal(
            ["themenwahl: saeule-3a, weiterbildung", "jahrgang", "uebrige-berufskosten"],
            CardSteps.Of(Visible(Topics, "saeule-3a", "weiterbildung", "jahrgang", "uebrige-berufskosten")).Select(Describe));
        Assert.Equal(["uebrige-berufskosten"], CardSteps.Of(Visible(Topics, "uebrige-berufskosten")).Select(Describe));
    }

    /// <summary>
    /// Alle Fallbeispiele 2026: Jede sichtbare Frage steht in genau einem Schritt ihrer Karte, Themen in der Themenwahl am
    /// Anfang, jede andere Frage allein; die Folgefragen eines Themas stehen vor denen des nächsten.
    /// </summary>
    [Fact]
    public void Steps_of_every_card_in_the_cases_of_2026_hold_each_visible_question_once()
    {
        var catalog = RepositoryCases.Export(2026);
        var flow = QuestionFlow.Compile(catalog).Flow!;
        var parameters = TaxYearParameters.From(catalog);
        var cards = 0;
        foreach (var @case in RepositoryCases.Cases(2026).Cases)
        {
            foreach (var card in flow.Walk(@case.Profile, parameters).Cards)
            {
                cards++;
                var steps = CardSteps.Of(card);
                var topics = card.Card.Topics.Select(topic => topic.Question).Where(card.Questions.Contains).ToList();
                Assert.Equal(card.Questions.Order(Comparer).ToList(), steps.SelectMany(step => step.Questions).Order(Comparer).ToList());
                Assert.Equal(topics.Count > 0, steps[0].IsTopicChoice);
                Assert.Equal(topics, steps[0].IsTopicChoice ? steps[0].Questions : Array.Empty<FlowQuestion>());
                Assert.All(steps.Skip(1), step => Assert.False(step.IsTopicChoice));

                var followUps = steps.Where(step => step.Question is { } question && card.Card.Topics.Any(topic => topic.FollowUps.Contains(question))).ToList();
                var topicOrder = followUps.Select(step => card.Card.Topics.ToList().FindIndex(topic => topic.FollowUps.Contains(step.Question!))).ToList();
                Assert.Equal(topicOrder.Order(), topicOrder);
                Assert.Equal(steps.Skip(steps[0].IsTopicChoice ? 1 : 0).Take(followUps.Count), followUps);
            }
        }

        Assert.True(cards > 100, $"Nur {cards} Karten in den Fallbeispielen.");
    }

    [Fact]
    public void An_unchecked_topic_means_no()
    {
        var pillar = Topics.Questions.Single(question => question.Question.Id == "saeule-3a");

        Assert.Equal(FieldValue.YesNo(false), CardSteps.DefaultOf(Topics, pillar, FieldValue.NotAsked));
        Assert.Null(CardSteps.DefaultOf(Topics, pillar, FieldValue.YesNo(true)));
        Assert.Null(CardSteps.DefaultOf(Topics, pillar, FieldValue.YesNo(false)));
        Assert.Null(CardSteps.DefaultOf(Topics, pillar, FieldValue.Unknown));
    }

    /// <summary>Ohne Vorgabe bleiben Ja/Nein-Fragen, die keine Themen sind, Beträge und Mehrfachauswahlen mit Pflicht.</summary>
    [Fact]
    public void Other_questions_have_no_default()
    {
        var amount = Topics.Questions.Single(question => question.Question.Id == "uebrige-berufskosten");
        var employment = Plain.Questions.Single(question => question.Question.Id == "erwerb");
        var yesNo = Compile(new CatalogQuestionCard("themen", new CatalogText("Themen")), Question("computer", "yes_no", "person.computer")).Questions[0];

        Assert.Null(CardSteps.DefaultOf(Topics, amount, FieldValue.NotAsked));
        Assert.Equal(1, employment.Target.MinValues);
        Assert.Null(CardSteps.DefaultOf(Plain, employment, FieldValue.NotAsked));
        Assert.False(CardSteps.IsTopic(Plain, yesNo));
        Assert.Null(CardSteps.DefaultOf(Plain, yesNo, FieldValue.NotAsked));
    }

    [Fact]
    public void A_multiple_choice_without_a_minimum_and_without_a_tick_means_none_of_them()
    {
        var commute = Plain.Questions.Single(question => question.Question.Id == "arbeitsweg");

        Assert.Equal(0, commute.Target.MinValues);
        Assert.Equal(FieldValue.MultiChoice([]), CardSteps.DefaultOf(Plain, commute, FieldValue.NotAsked));
        Assert.Null(CardSteps.DefaultOf(Plain, commute, FieldValue.MultiChoice(["car"])));
        Assert.Null(CardSteps.DefaultOf(Plain, commute, FieldValue.Unknown));
    }

    private static string Describe(CardStep step) =>
        step.IsTopicChoice
            ? $"themenwahl: {string.Join(", ", step.Questions.Select(question => question.Question.Id))}"
            : step.Question!.Question.Id;

    /// <summary>Die Karte mit den genannten sichtbaren Fragen, für Person 1.</summary>
    private static VisibleCard Visible(FlowCard card, params string[] visible) =>
        new(card, Scope.Person(1), [.. card.Questions.Where(question => visible.Contains(question.Question.Id))]);

    private static FlowCard Compile(CatalogQuestionCard card, params CatalogQuestion[] questions)
    {
        var compilation = QuestionFlow.Compile([card], questions, [], static _ => Unit.Years);
        Assert.Empty(compilation.Issues);
        return Assert.Single(compilation.Flow!.Cards);
    }

    private static CatalogQuestion Question(string id, string type, string target, string? showIf = null, string card = "themen") =>
        new(id, card, type, new CatalogText(id), null, target, "person", null, null, null, showIf is null ? null : Condition(showIf));

    /// <summary>Bedingung in der Schreibweise von questions.yaml, über das Katalogmodell in den Vertrag der API.</summary>
    private static CatalogCondition Condition(string yaml) =>
        CatalogExport.ShowIf(YamlJsonReader.Read(yaml).Root.Deserialize(CatalogJsonContext.Default.Condition)!);
}
