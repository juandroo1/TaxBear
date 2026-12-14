using System.Text.Json;

using TaxBear.Catalog;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Yaml;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;

namespace TaxBear.Domain.Tests.Questionnaire;

/// <summary>
/// Der Ablauf des Fragebogens (Task 3.1; Entscheidungsprotokoll vom 2026-12-14) an einem erfundenen Fragebogen: Karten
/// start, person-a und person-b je Person, kind je Kind, ende; nach start das Ende quellensteuer-ohne-veranlagung.
/// </summary>
public sealed class QuestionFlowTests
{
    private static readonly QuestionFlow Flow = Compile();

    [Fact]
    public void Test_flow_compiles()
    {
        var compilation = QuestionFlow.Compile(Catalog("14"));

        Assert.Empty(compilation.Issues);
        Assert.Equal(
            ["start:household", "person-a:person", "person-b:person", "kind:child", "ende:household"],
            compilation.Flow!.Cards.Select(card => $"{card.Card.Id}:{ScopeKinds.Names.NameOf(card.Repeat)}"));
    }

    /// <summary>Eine Person, bei Ehepaaren zwei, auch mit je eigenem Haushalt; ohne Antwort oder mit «weiss nicht» eine.</summary>
    [Theory]
    [InlineData(MaritalStatus.Married, 2)]
    [InlineData(MaritalStatus.Single, 1)]
    [InlineData(MaritalStatus.Separated, 1)]
    [InlineData(MaritalStatus.Divorced, 1)]
    [InlineData(MaritalStatus.Widowed, 1)]
    public void Persons_follow_the_marital_status(MaritalStatus status, int persons)
    {
        Assert.Equal(persons, QuestionFlow.PersonCount(new TaxpayerProfile { MaritalStatus = Answer.Of(status) }));
        Assert.Equal(1, QuestionFlow.PersonCount(new TaxpayerProfile { MaritalStatus = Answer<MaritalStatus>.Unknown }));
        Assert.Equal(1, QuestionFlow.PersonCount(new TaxpayerProfile()));
    }

    /// <summary>
    /// Antworten auf ausgeblendete Fragen kommen als «nicht gefragt» ins Profil, auch wenn die Person sie früher gegeben hat
    /// (AK-2.5). Eine Karte ohne sichtbare Frage erscheint nicht.
    /// </summary>
    [Fact]
    public void Hidden_questions_give_not_asked()
    {
        var answers = Answers(MaritalStatus.Single) with
        {
            WithholdingTax = Answer.Of(false),
            OrdinaryTaxReturn = Answer.Of(true),
            Persons = [new PersonAnswers { Employment = Answer.Of(Employment.NotEmployed), NetWage = Answer.Of(5000m), Pillar3a = Answer.Of(true) }],
        };

        var walk = Flow.Walk(answers, Parameters("14"));

        Assert.Null(walk.Exit);
        Assert.Equal(["start household", "person-a person:1", "ende household"], Cards(walk));
        Assert.Equal(Answer<bool>.NotAsked, walk.Profile.OrdinaryTaxReturn);
        Assert.Equal(Answer.Of(false), walk.Profile.WithholdingTax);
        var person = Assert.Single(walk.Profile.Persons);
        Assert.Equal(Answer.Of(Employment.NotEmployed), person.Employment);
        Assert.Equal(Answer<decimal>.NotAsked, person.NetWage);
        Assert.Equal(Answer<bool>.NotAsked, person.Pillar3a);
    }

    /// <summary>Ist eine Bedingung unklar, z. B. wegen «weiss nicht», erscheint die Frage; ein Ende braucht eine erfüllte Bedingung.</summary>
    [Fact]
    public void Unclear_condition_shows_the_question_but_does_not_end()
    {
        var answers = Answers(MaritalStatus.Single) with { WithholdingTax = Answer<bool>.Unknown, OrdinaryTaxReturn = Answer.Of(false) };

        var walk = Flow.Walk(answers, Parameters("14"));

        Assert.Null(walk.Exit);
        Assert.Equal(Answer.Of(false), walk.Profile.OrdinaryTaxReturn);
        Assert.Contains(walk.Cards.Single(card => card.Card.Card.Id == "start").Questions, question => question.Question.Id == "nov");
        Assert.Equal("ende household", Cards(walk)[^1]);
    }

    /// <summary>Ist die Bedingung eines Endes erfüllt, endet der Fragebogen nach dessen Karte (AK-2.7).</summary>
    [Fact]
    public void Fulfilled_exit_condition_ends_after_its_card()
    {
        var answers = Answers(MaritalStatus.Single) with
        {
            WithholdingTax = Answer.Of(true),
            OrdinaryTaxReturn = Answer.Of(false),
            DebtInterest = Answer.Of(true),
        };

        var walk = Flow.Walk(answers, Parameters("14"));

        Assert.Equal("quellensteuer-ohne-veranlagung", walk.Exit?.Exit.Id);
        Assert.Equal(["start household"], Cards(walk));
        Assert.Equal(Answer<bool>.NotAsked, walk.Profile.DebtInterest);
    }

    /// <summary>
    /// Karten mit demselben repeat laufen als Block je Person; bei Ehepaaren kommt die zweite Person dazu, auch wenn die
    /// Antworten nur eine kennen. Ohne Ehe fällt eine zweite Person weg.
    /// </summary>
    [Fact]
    public void Cards_with_the_same_repeat_run_as_a_block_per_person()
    {
        var employed = new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain), NetWage = Answer.Of(80000m), Pillar3a = Answer.Of(true) };
        var married = Answers(MaritalStatus.Married) with { Persons = [employed] };
        var single = Answers(MaritalStatus.Single) with { Persons = [employed, employed] };

        var marriedWalk = Flow.Walk(married, Parameters("14"));
        var singleWalk = Flow.Walk(single, Parameters("14"));

        Assert.Equal(["start household", "person-a person:1", "person-b person:1", "person-a person:2", "ende household"], Cards(marriedWalk));
        Assert.Equal(2, marriedWalk.Profile.Persons.Count);
        Assert.Equal(employed, marriedWalk.Profile.Persons[0]);
        Assert.Equal(new PersonAnswers(), marriedWalk.Profile.Persons[1]);
        Assert.Equal(employed, Assert.Single(singleWalk.Profile.Persons));
    }

    /// <summary>Die Karten je Kind kommen für jedes Kind der Liste; ihre Fragen erscheinen nach den Antworten des Kindes.</summary>
    [Fact]
    public void Child_cards_come_for_every_child()
    {
        var answers = Answers(MaritalStatus.Single) with
        {
            Children = [new ChildAnswers { BirthYear = Answer.Of(2020), Childcare = Answer.Of(true) }, new ChildAnswers { BirthYear = Answer.Of(2000), Childcare = Answer.Of(true) }],
        };

        var walk = Flow.Walk(answers, Parameters("14"));

        Assert.Equal(["start household", "person-a person:1", "kind child:1", "kind child:2", "ende household"], Cards(walk));
        Assert.Equal(Answer.Of(true), walk.Profile.Children[0].Childcare);
        Assert.Equal(Answer<bool>.NotAsked, walk.Profile.Children[1].Childcare);
        Assert.Equal(Answer.Of(2000), walk.Profile.Children[1].BirthYear);
    }

    /// <summary>Fehlt ein Parameter in einer Bedingung, weil er öffentlich nicht verifiziert ist, ist sie unklar: Die Frage erscheint.</summary>
    [Fact]
    public void Missing_parameter_shows_the_question()
    {
        var answers = Answers(MaritalStatus.Single) with { Children = [new ChildAnswers { BirthYear = Answer.Of(2000), Childcare = Answer.Of(true) }] };

        var walk = Flow.Walk(answers, Parameters("null"));

        Assert.Equal(Answer.Of(true), Assert.Single(walk.Profile.Children).Childcare);
    }

    /// <summary>Kommt die Frage nach einer Liste nicht vor, ist die Liste leer, und ihre Karten fallen weg.</summary>
    [Fact]
    public void Hidden_list_question_drops_its_entries()
    {
        var answers = Answers(MaritalStatus.Single) with
        {
            WithholdingTax = Answer.Of(true),
            OrdinaryTaxReturn = Answer.Of(true),
            Children = [new ChildAnswers { BirthYear = Answer.Of(2020) }],
        };

        var walk = Flow.Walk(answers, Parameters("14"));

        Assert.Empty(walk.Profile.Children);
        Assert.DoesNotContain(Cards(walk), card => card.StartsWith("kind", StringComparison.Ordinal));
    }

    private static List<string> Cards(QuestionWalk walk) => [.. walk.Cards.Select(card => $"{card.Card.Card.Id} {card.Scope}")];

    private static TaxpayerProfile Answers(MaritalStatus status) =>
        new() { MaritalStatus = Answer.Of(status), Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }] };

    private static QuestionFlow Compile()
    {
        var compilation = QuestionFlow.Compile(Catalog("14"));
        Assert.Empty(compilation.Issues);
        return compilation.Flow!;
    }

    private static TaxYearParameters Parameters(string age) => TaxYearParameters.From(Catalog(age));

    private static TaxYearCatalog Catalog(string age) =>
        new(
            2026,
            "draft",
            null,
            true,
            "natural_person",
            new Dictionary<string, CatalogJurisdiction> { ["be"] = new(["income", "wealth"]) },
            new Dictionary<string, IReadOnlyList<CatalogParameter>>
            {
                ["be"] = [new CatalogParameter("test.alter", "age_limit", "years", "child", JsonDocument.Parse(age).RootElement, "be-test", "Ziffer 1", false)],
            },
            [],
            [Card("start"), Card("person-a"), Card("person-b"), Card("kind"), Card("ende")],
            [
                Question("zivilstand", "start", "choice", "household.marital_status"),
                Question("quellensteuer", "start", "yes_no", "household.withholding_tax"),
                Question("nov", "start", "yes_no", "household.ordinary_tax_return", showIf: "equals: { field: household.withholding_tax, value: true }"),
                Question("kinder", "start", "list", "household.children", showIf: "not: { equals: { field: household.withholding_tax, value: true } }"),
                Question("erwerb", "person-a", "multi_choice", "person.employment", "person"),
                Question("nettolohn", "person-a", "amount", "person.net_wage", "person", "in: { field: person.employment, values: [employed_main] }"),
                Question("saeule-3a", "person-b", "yes_no", "person.pillar_3a", "person", "and: [ { in: { field: person.employment, values: [employed_main] } }, { exists: { field: person.net_wage } } ]"),
                Question("kind-jahrgang", "kind", "year", "child.birth_year", "child"),
                Question("drittbetreuung", "kind", "yes_no", "child.childcare", "child", "less_than: { field: child.age, param: \"be:test.alter\" }"),
                Question("schuldzinsen", "ende", "yes_no", "household.debt_interest"),
            ],
            [
                new CatalogExit(
                    "quellensteuer-ohne-veranlagung",
                    "start",
                    Condition("and: [ { equals: { field: household.withholding_tax, value: true } }, { equals: { field: household.ordinary_tax_return, value: false } } ]"),
                    new CatalogText("Erfundener Hinweis."),
                    new CatalogSourceReference("be-test", "Ziffer 1")),
            ],
            []);

    private static CatalogQuestionCard Card(string id) => new(id, new CatalogText(id));

    private static CatalogQuestion Question(string id, string card, string type, string target, string? repeat = null, string? showIf = null) =>
        new(id, card, type, new CatalogText(id), null, target, repeat, null, null, null, showIf is null ? null : Condition(showIf));

    /// <summary>Bedingung in der Schreibweise von questions.yaml, über das Katalogmodell in den Vertrag der API.</summary>
    private static CatalogCondition Condition(string yaml) =>
        CatalogExport.ShowIf(YamlJsonReader.Read(yaml).Root.Deserialize(CatalogJsonContext.Default.Condition)!);
}
