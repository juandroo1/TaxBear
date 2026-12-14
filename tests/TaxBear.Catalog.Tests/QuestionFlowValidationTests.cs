using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Enden, Ablauf und Abdeckung in <c>questions.yaml</c> (Task 3.1). Im Testkatalog: Karten 0 einstieg, 1 personen,
/// 2 kinder, 3 abschluss; Fragen 0 zivilstand und 2 kinder auf einstieg, 1 erwerb auf personen, 3 kind-jahrgang auf kinder,
/// 4 quellensteuer und 5 unterstuetzte auf abschluss; nach abschluss das Ende test-ende. Die Abzüge testabzug und
/// test-checkliste haben in <see cref="RuleRegistry"/> keine Regel; die Abdeckung prüfen die Tests mit erfundenen Regeln.
/// </summary>
public sealed class QuestionFlowValidationTests : IDisposable
{
    private const string Questions = "questions.yaml";
    private const string ExitSource = "    source: { source: be-test-merkblatt, locator: \"Ziffer 1\" }\n";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Test_catalog_is_valid()
    {
        Valid(fixture);
    }

    [Fact]
    public void Exit_ids_do_not_repeat()
    {
        fixture.Replace(
            Questions,
            ExitSource,
            ExitSource + "  - id: test-ende\n    card: abschluss\n    condition: { equals: { field: household.withholding_tax, value: false } }\n    text: { de: \"Zweiter Hinweis.\" }\n    source: { source: be-test-merkblatt, locator: \"Ziffer 2\" }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/exits/1/id", "Die ID «test-ende» kommt mehrfach vor.");
    }

    [Fact]
    public void Exit_card_must_exist()
    {
        fixture.Replace(Questions, "    card: abschluss\n    condition:", "    card: fehlt\n    condition:");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/exits/0/card", "Die Fragekarte «fehlt» gibt es nicht.");
    }

    /// <summary>Ein Ende beendet den Fragebogen; es folgt auf eine Karte zum Haushalt, nicht auf eine je Person oder Kind.</summary>
    [Fact]
    public void Exit_follows_a_household_card()
    {
        fixture.Replace(Questions, "    card: abschluss\n    condition:", "    card: personen\n    condition:");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/exits/0/card", "Ein Ende folgt auf eine Karte zum Haushalt; die Karte «personen» kommt je person.");
    }

    [Fact]
    public void Exit_condition_reads_household_fields()
    {
        fixture.Replace(
            Questions,
            "        - exists: { field: household.supported_persons }\n",
            "        - in: { field: person.employment, values: [employed_main] }\n");

        SingleIssue(
            fixture,
            CatalogIssueCode.Content,
            Questions,
            "/exits/0/condition/and/1/in/field",
            "Das Feld «person.employment» gibt es hier nicht: Felder von person nur bei Fragen mit repeat: person oder in any bzw. count über household.persons.");
    }

    /// <summary>Der Hinweis eines Endes verlinkt auf die offizielle Information; sie steht im Register des Steuerjahrs (AK-2.7).</summary>
    [Fact]
    public void Exit_source_must_be_in_the_register()
    {
        fixture.Replace(Questions, ExitSource, "    source: { source: be-fehlt, locator: \"Ziffer 1\" }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/exits/0/source/source", "Die Quelle «be-fehlt» steht nicht im Register");
    }

    /// <summary>Ein Ende liest nur Antworten auf Fragen bis zu seiner Karte, sonst wüsste der Fragebogen nicht, ob er enden muss.</summary>
    [Fact]
    public void Exit_reads_only_answers_up_to_its_card()
    {
        fixture.Replace(Questions, "    card: abschluss\n    condition:", "    card: einstieg\n    condition:");

        var issues = Validate(fixture).Issues;

        Assert.Equal(2, issues.Count);
        HasIssue(fixture, CatalogIssueCode.Content, Questions, "/exits/0/condition", "Die Bedingung liest «household.withholding_tax»; dieses Feld setzt keine Frage bis zur Karte «einstieg».");
        HasIssue(fixture, CatalogIssueCode.Content, Questions, "/exits/0/condition", "Die Bedingung liest «household.supported_persons»; dieses Feld setzt keine Frage bis zur Karte «einstieg».");
    }

    /// <summary>Eine Anzeigebedingung liest nur Antworten auf frühere Fragen: auf früheren Karten oder weiter oben auf derselben.</summary>
    [Fact]
    public void Show_if_reads_only_earlier_answers()
    {
        fixture.Replace(Questions, "    target: household.marital_status\n", "    target: household.marital_status\n    show_if: { exists: { field: household.children } }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/show_if", "Die Anzeigebedingung liest «household.children»; dieses Feld setzt keine frühere Frage.");
    }

    [Fact]
    public void Questions_of_a_card_share_their_repeat()
    {
        fixture.Replace(Questions, "exits:\n", "  - id: jahrgang\n    card: einstieg\n    type: year\n    text: { de: \"Jahrgang?\" }\n    target: person.birth_year\n    repeat: person\nexits:\n");

        SingleIssue(
            fixture,
            CatalogIssueCode.Content,
            Questions,
            "/cards/0",
            "Auf der Karte «einstieg» stehen Fragen zum Haushalt und zu person; alle Fragen einer Karte gelten für den Haushalt oder für dieselbe Art von Eintrag (repeat).");
    }

    [Fact]
    public void Card_needs_a_question()
    {
        fixture.Replace(Questions, "questions:\n", "  - id: leer\n    title: { de: \"Leer\" }\nquestions:\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/cards/4", "Auf der Karte «leer» steht keine Frage.");
    }

    /// <summary>Die Zahl der Personen folgt aus dem Zivilstand (Entscheidungsprotokoll vom 2026-12-14); keine Frage setzt sie.</summary>
    [Fact]
    public void Persons_follow_from_the_marital_status()
    {
        fixture.Replace(Questions, "exits:\n", "  - id: personen\n    card: einstieg\n    type: list\n    text: { de: \"Personen?\" }\n    target: household.persons\nexits:\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/6/target", "Das Feld «household.persons» folgt aus household.marital_status; eine Frage kann es nicht setzen.");
    }

    [Fact]
    public void Every_input_field_of_a_rule_has_a_question()
    {
        var issues = Issues(new TestRule("testabzug", "household.withholding_tax", "person.net_wage"));

        var issue = Assert.Single(issues);
        Assert.Equal(("/questions", "Die Regel «testabzug» liest «person.net_wage»; dieses Feld setzt keine Frage."), (issue.Pointer, issue.Message));
    }

    /// <summary>
    /// Ein berechnetes Feld wie <c>child.age</c> zählt als gefragt, wenn seine Quellen gefragt sind, die Personen über den
    /// Zivilstand. Regeln ohne Abzug im Katalog des Jahrs prüft die Abdeckung nicht.
    /// </summary>
    [Fact]
    public void Derived_fields_and_persons_count_through_their_sources()
    {
        var issues = Issues(
            new TestRule("testabzug", "child.age", "household.persons", "person.employment"),
            new TestRule("ohne-abzug", "person.net_wage"));

        Assert.Empty(issues);
    }

    [Fact]
    public void Every_question_serves_a_rule_a_condition_or_an_exit()
    {
        fixture.Replace(Questions, "exits:\n", "  - id: nettolohn\n    card: personen\n    type: amount\n    text: { de: \"Nettolohn?\" }\n    target: person.net_wage\n    repeat: person\nexits:\n");

        var unread = Assert.Single(Issues());
        var read = Issues(new TestRule("testabzug", "person.net_wage"));

        Assert.Equal(
            ("/questions/6/target", "Die Frage «nettolohn» setzt «person.net_wage», doch keine Regel, keine Anzeigebedingung und kein Ende liest dieses Feld."),
            (unread.Pointer, unread.Message));
        Assert.Empty(read);
    }

    /// <summary>
    /// Themenwahl (Task 3.2): Auf abschluss ist quellensteuer ein Thema und unterstuetzte seine Folgefrage, weil sie die
    /// Antwort auf quellensteuer liest.
    /// </summary>
    [Fact]
    public void Topic_card_is_valid()
    {
        fixture.Replace(Questions, "    title: { de: \"Abschluss\" }\n", "    title: { de: \"Abschluss\" }\n    topics: { de: \"Was trifft zu?\" }\n");

        Valid(fixture);
    }

    /// <summary>Auf einstieg stehen nur eine Auswahl und eine Liste; ein Thema ist eine Ja/Nein-Frage.</summary>
    [Fact]
    public void Topic_card_needs_a_topic()
    {
        fixture.Replace(Questions, "    title: { de: \"Einstieg\" }\n", "    title: { de: \"Einstieg\" }\n    topics: { de: \"Was trifft zu?\" }\n");

        SingleIssue(
            fixture,
            CatalogIssueCode.Content,
            Questions,
            "/cards/0/topics",
            "Die Karte «einstieg» ist eine Themenwahl, hat aber kein Thema: eine Ja/Nein-Frage, deren Anzeige keine Antwort derselben Karte liest.");
    }

    private List<CatalogIssue> Issues(params IDeductionRule[] rules) =>
        [.. CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today, rules).Issues];

    /// <summary>Erfundene Regel: nur ID und Eingabefelder zählen für die Abdeckung.</summary>
    private sealed class TestRule(string id, params string[] inputFields) : IDeductionRule
    {
        public string Id => id;

        public IReadOnlyCollection<string> InputFields => inputFields;

        public IReadOnlyCollection<ParameterRef> Parameters => [];

        public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters) => new(id, [], []);
    }
}
