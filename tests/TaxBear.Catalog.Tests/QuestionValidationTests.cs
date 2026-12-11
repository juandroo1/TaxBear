using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Fragen <c>questions.yaml</c>. Im Testkatalog: Karten 0 einstieg, 1 kinder; Fragen 0 zivilstand, 1 kinder,
/// 2 kind-alter, 3 ausbildung, 4 betreuung.
/// </summary>
public sealed class QuestionValidationTests : IDisposable
{
    private const string Questions = "questions.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Card_ids_do_not_repeat()
    {
        fixture.Replace(Questions, "questions:\n", "  - id: kinder\n    title: { de: \"Nochmals\" }\nquestions:\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/cards/2/id", "Die ID «kinder» kommt mehrfach vor.");
    }

    [Fact]
    public void Question_ids_do_not_repeat()
    {
        fixture.Replace(Questions, "id: betreuung", "id: zivilstand");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/4/id", "Die ID «zivilstand» kommt mehrfach vor.");
    }

    [Fact]
    public void Card_must_exist()
    {
        fixture.Replace(Questions, "card: einstieg", "card: fehlt");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/card", "Die Fragekarte «fehlt» gibt es nicht.");
    }

    [Fact]
    public void Choice_needs_options()
    {
        fixture.Replace(Questions, "type: yes_no", "type: multi_choice");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/3", "Eine Frage vom Typ multi_choice braucht Antwortmöglichkeiten (options).");
    }

    [Fact]
    public void Only_choices_have_options()
    {
        fixture.Replace(Questions, "type: choice", "type: yes_no");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/options", "Antwortmöglichkeiten (options) gibt es nur bei choice und multi_choice.");
    }

    [Fact]
    public void Option_values_do_not_repeat()
    {
        fixture.Replace(Questions, "{ value: married,", "{ value: single,");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/options/1/value", "Der Wert «single» kommt mehrfach vor.");
    }

    [Fact]
    public void Only_numbers_have_input_limits()
    {
        fixture.Replace(Questions, "type: number", "type: yes_no");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/2/input", "Grenzen für Eingaben (input) gibt es nur bei number, amount und year.");
    }

    [Fact]
    public void Minimum_is_not_above_maximum()
    {
        fixture.Replace(Questions, "input: { min: 0, max: 120 }", "input: { min: 130, max: 120 }");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/2/input", "Das Minimum ist grösser als das Maximum.");
    }

    [Theory]
    [InlineData(
        "greater_than: { field: child.age, param: \"be:testabzug.alter\" }",
        "greater_than: { field: child.age, param: \"be:testabzug.fehlt\" }",
        "/questions/3/show_if/and/0/greater_than/param",
        "Den Parameter «testabzug.fehlt» gibt es in parameters.be.yaml nicht.")]
    [InlineData(
        "less_than: { field: child.age, param: \"be:testabzug.alter\" }",
        "less_than: { field: child.age, param: \"zh:testabzug.alter\" }",
        "/questions/3/show_if/and/1/not/less_than/param",
        "Die Steuerhoheit «zh» fehlt in catalog.yaml.")]
    [InlineData(
        "at_least: \"be:testabzug.alter\"",
        "at_least: \"ch:testabzug.alter\"",
        "/questions/4/show_if/or/2/count/at_least",
        "Den Parameter «testabzug.alter» gibt es in parameters.ch.yaml nicht.")]
    public void Parameter_references_must_exist(string old, string replacement, string pointer, string message)
    {
        fixture.Replace(Questions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, pointer, message);
    }

    /// <summary>CLAUDE.md: keine Zahl aus dem Steuerrecht in Fragebedingungen, Zahlenvergleiche nur mit Parameterreferenz.</summary>
    [Fact]
    public void Comparisons_use_a_parameter_not_a_number()
    {
        fixture.Replace(Questions, "greater_than: { field: child.age, param: \"be:testabzug.alter\" }", "greater_than: { field: child.age, value: 18 }");

        HasIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/3/show_if/and/0/greater_than", "Das Pflichtfeld «param» fehlt.");
        HasIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/3/show_if/and/0/greater_than/value", "Das Feld «value» ist hier nicht vorgesehen.");
    }

    [Fact]
    public void Equality_compares_text_or_yes_no_only()
    {
        fixture.Replace(Questions, "equals: { field: household.marital_status, value: married }", "equals: { field: household.marital_status, value: 5 }");

        SingleIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/3/show_if/and/2/or/0/equals/value", "Falscher Typ: erwartet Text oder true oder false, gefunden Zahl.");
    }

    // Als Zahl nur «mehr als eins»: Jede andere Anzahl könnte eine Grenze aus dem Steuerrecht sein und gehört als
    // Parameter mit Quelle in den Katalog (plan.md, Entscheidungsprotokoll vom 2026-12-11).
    [Theory]
    [InlineData("1", "Die Zahl 1 ist kleiner als 2.")]
    [InlineData("3", "Die Zahl 3 ist grösser als 2.")]
    public void Count_as_number_is_only_two(string atLeast, string message)
    {
        fixture.Replace(Questions, "at_least: 2", $"at_least: {atLeast}");

        SingleIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/4/show_if/or/1/count/at_least", message);
    }

    [Fact]
    public void Condition_has_exactly_one_operator()
    {
        fixture.Replace(
            Questions,
            "show_if: { exists: { field: household.children } }",
            "show_if: { exists: { field: household.children }, equals: { field: household.marital_status, value: married } }");

        SingleIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/2/show_if", "Genau ein Operator.");
    }

    [Fact]
    public void Conditions_do_not_form_a_cycle()
    {
        fixture.Replace(Questions, "    allow_unknown: false\n", "    allow_unknown: false\n    show_if: { exists: { field: household.childcare_costs } }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/show_if", "Die Anzeigebedingungen bilden einen Zyklus: zivilstand → betreuung → ausbildung → zivilstand.");
    }

    [Fact]
    public void Question_does_not_depend_on_itself()
    {
        fixture.Replace(Questions, "show_if: { exists: { field: household.children } }", "show_if: { exists: { field: child.age } }");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/2/show_if", "Die Anzeigebedingungen bilden einen Zyklus: kind-alter → kind-alter.");
    }
}
