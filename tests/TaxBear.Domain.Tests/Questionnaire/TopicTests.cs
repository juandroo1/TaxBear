using System.Text.Json;

using TaxBear.Catalog;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Yaml;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Questionnaire;

/// <summary>
/// Themenwahl (Entscheidungsprotokoll vom 2026-12-14, Task 3.2): Auf einer Karte mit <c>topics</c> sind die Ja/Nein-Fragen
/// ohne Bedingung auf derselben Karte Themen; Folgefragen stehen direkt nach ihrem Thema, Fragen ohne Thema nach allen
/// Themen.
/// </summary>
public sealed class TopicTests
{
    private const string Topics = "Was trifft zu?";

    [Fact]
    public void Topics_collect_their_follow_up_questions()
    {
        var card = Compile(
            TopicCard("themen"),
            Question("saeule-3a", "yes_no", "person.pillar_3a"),
            Question("saeule-3a-betrag", "amount", "person.pillar_3a_amount", "equals: { field: person.pillar_3a, value: true }"),
            Question("saeule-3a-einkauf", "yes_no", "person.pillar_3a_buy_in", "equals: { field: person.pillar_3a, value: true }"),
            Question("saeule-3a-einkauf-betrag", "amount", "person.pillar_3a_buy_in_amount", "equals: { field: person.pillar_3a_buy_in, value: true }"),
            Question("computer", "yes_no", "person.computer"),
            Question("uebrige-berufskosten", "amount", "person.other_professional_costs"));

        Assert.Equal(
            ["saeule-3a: saeule-3a-betrag, saeule-3a-einkauf, saeule-3a-einkauf-betrag", "computer: "],
            card.Topics.Select(topic => $"{topic.Question.Question.Id}: {string.Join(", ", topic.FollowUps.Select(question => question.Question.Id))}"));
    }

    /// <summary>Ein berechnetes Feld wie das Alter liest die Antwort, aus der es entsteht; steht sie auf der Karte, ist die Frage eine Folgefrage.</summary>
    [Fact]
    public void Derived_fields_count_with_the_answers_they_come_from()
    {
        var card = Compile(
            TopicCard("themen"),
            Question("weiterbildung", "yes_no", "person.further_education"),
            Question("jahrgang", "year", "person.birth_year", "equals: { field: person.further_education, value: true }"),
            Question("sekundarstufe-2", "yes_no", "person.upper_secondary_degree", "less_than: { field: person.age, param: \"be:test.alter\" }"));

        var topic = Assert.Single(card.Topics);
        Assert.Equal(["jahrgang", "sekundarstufe-2"], topic.FollowUps.Select(question => question.Question.Id));
    }

    [Fact]
    public void Cards_without_topics_have_no_topics()
    {
        var card = Compile(
            new CatalogQuestionCard("themen", new CatalogText("Themen")),
            Question("saeule-3a", "yes_no", "person.pillar_3a"));

        Assert.Empty(card.Topics);
    }

    [Fact]
    public void Follow_up_question_must_directly_follow_its_topic()
    {
        var issues = Issues(
            TopicCard("themen"),
            Question("saeule-3a", "yes_no", "person.pillar_3a"),
            Question("computer", "yes_no", "person.computer"),
            Question("saeule-3a-betrag", "amount", "person.pillar_3a_amount", "equals: { field: person.pillar_3a, value: true }"));

        var issue = Assert.Single(issues);
        Assert.Equal("/questions/2/show_if", issue.Pointer);
        Assert.Equal(
            "Die Frage «saeule-3a-betrag» liest «person.pillar_3a»; auf einer Themenwahl steht eine Folgefrage direkt nach ihrem Thema und liest von der Karte nur Antworten dieses Themas.",
            issue.Message);
    }

    [Fact]
    public void Follow_up_question_reads_only_its_own_topic()
    {
        var issues = Issues(
            TopicCard("themen"),
            Question("saeule-3a", "yes_no", "person.pillar_3a"),
            Question("computer", "yes_no", "person.computer"),
            Question("beides", "amount", "person.other_professional_costs", "and: [ { equals: { field: person.computer, value: true } }, { equals: { field: person.pillar_3a, value: true } } ]"));

        Assert.Equal(["/questions/2/show_if"], issues.Select(issue => issue.Pointer));
        Assert.Contains("liest «person.pillar_3a»", issues[0].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Questions_without_topic_come_after_all_topics()
    {
        var issues = Issues(
            TopicCard("themen"),
            Question("saeule-3a", "yes_no", "person.pillar_3a"),
            Question("uebrige-berufskosten", "amount", "person.other_professional_costs"),
            Question("gesundheit", "yes_no", "person.health_needs"));

        var issue = Assert.Single(issues);
        Assert.Equal("/questions/2", issue.Pointer);
        Assert.Equal(
            "Das Thema «gesundheit» steht nach der Frage ohne Thema «uebrige-berufskosten»; auf einer Themenwahl stehen die Fragen ohne Thema nach allen Themen.",
            issue.Message);
    }

    [Fact]
    public void Topic_card_needs_a_topic()
    {
        var issues = Issues(TopicCard("themen"), Question("uebrige-berufskosten", "amount", "person.other_professional_costs"));

        var issue = Assert.Single(issues);
        Assert.Equal("/cards/0/topics", issue.Pointer);
        Assert.Equal(
            "Die Karte «themen» ist eine Themenwahl, hat aber kein Thema: eine Ja/Nein-Frage, deren Anzeige keine Antwort derselben Karte liest.",
            issue.Message);
    }

    /// <summary>Die beiden Themenwahlen in questions.yaml 2026: Themen in der Reihenfolge der Datei, die Fragen ohne Thema danach.</summary>
    [Fact]
    public void Topic_cards_of_2026_have_the_expected_topics()
    {
        var flow = QuestionFlow.Compile(RepositoryCases.Export(2026)).Flow!;
        var cards = flow.Cards.Where(card => card.Card.Topics is not null).ToDictionary(card => card.Card.Id);

        Assert.Equal(["themen", "themen-haushalt"], cards.Keys);
        Assert.Equal(
            [
                "saeule-3a: saeule-3a-betrag, pk-wechsel, referenzalter, saeule-3a-einkauf, saeule-3a-einkauf-betrag",
                "pk-einkauf: pk-einkauf-betrag",
                "bv-beitraege: bv-beitraege-betrag",
                "ahv-nichterwerbstaetig: ahv-nichterwerbstaetig-betrag",
                "weiterbildung: weiterbildung-betrag, sekundarstufe-2, jahrgang",
                "parteibeitraege: parteibeitraege-betrag",
                "unterhalt-ehegatte: unterhalt-ehegatte-betrag",
                "berufsverband: berufsverband-betrag",
                "computer: ",
                "gesundheit: ",
            ],
            Describe(cards["themen"]));
        Assert.Equal(["uebrige-berufskosten"], WithoutTopic(cards["themen"]));
        Assert.Equal(
            [
                "krankheitskosten: krankheitskosten-betrag",
                "vergabungen: vergabungen-betrag",
                "schuldzinsen: schuldzinsen-betrag, vermoegensertraege-be, vermoegensertraege-ch",
                "grundstueck: ",
                "nanny: nanny-lohn",
            ],
            Describe(cards["themen-haushalt"]));
        Assert.Empty(WithoutTopic(cards["themen-haushalt"]));
    }

    private static IEnumerable<string> Describe(FlowCard card) =>
        card.Topics.Select(topic => $"{topic.Question.Question.Id}: {string.Join(", ", topic.FollowUps.Select(question => question.Question.Id))}");

    private static IEnumerable<string> WithoutTopic(FlowCard card)
    {
        var inTopics = card.Topics.SelectMany(topic => topic.FollowUps.Prepend(topic.Question)).ToHashSet();
        return card.Questions.Where(question => !inTopics.Contains(question)).Select(question => question.Question.Id);
    }

    private static FlowCard Compile(CatalogQuestionCard card, params CatalogQuestion[] questions)
    {
        var compilation = QuestionFlow.Compile([card], questions, [], UnitOf);
        Assert.Empty(compilation.Issues);
        return Assert.Single(compilation.Flow!.Cards);
    }

    private static IReadOnlyList<QuestionFlowIssue> Issues(CatalogQuestionCard card, params CatalogQuestion[] questions)
    {
        var compilation = QuestionFlow.Compile([card], questions, [], UnitOf);
        Assert.Null(compilation.Flow);
        return compilation.Issues;
    }

    private static Unit? UnitOf(ParameterRef reference) => Unit.Years;

    private static CatalogQuestionCard TopicCard(string id) => new(id, new CatalogText(id), new CatalogText(Topics));

    private static CatalogQuestion Question(string id, string type, string target, string? showIf = null) =>
        new(id, "themen", type, new CatalogText(id), null, target, "person", null, null, null, showIf is null ? null : Condition(showIf));

    /// <summary>Bedingung in der Schreibweise von questions.yaml, über das Katalogmodell in den Vertrag der API.</summary>
    private static CatalogCondition Condition(string yaml) =>
        CatalogExport.ShowIf(YamlJsonReader.Read(yaml).Root.Deserialize(CatalogJsonContext.Default.Condition)!);
}
