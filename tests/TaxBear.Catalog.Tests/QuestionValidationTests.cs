using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Fragen <c>questions.yaml</c>. Im Testkatalog: Karten 0 einstieg, 1 personen, 2 kinder, 3 abschluss; Fragen 0 zivilstand,
/// 1 erwerb, 2 kinder, 3 kind-jahrgang, 4 quellensteuer, 5 unterstuetzte. Zielfelder und Felder in Bedingungen prüft
/// <c>catalog validate</c> gegen das Antwortmodell (Task 2.1).
/// </summary>
public sealed class QuestionValidationTests : IDisposable
{
    private const string Questions = "questions.yaml";
    private const string WithholdingTax = "    target: household.withholding_tax\n";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Card_ids_do_not_repeat()
    {
        fixture.Replace(Questions, "questions:\n", "  - id: kinder\n    title: { de: \"Nochmals\" }\nquestions:\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/cards/4/id", "Die ID «kinder» kommt mehrfach vor.");
    }

    [Fact]
    public void Question_ids_do_not_repeat()
    {
        fixture.Replace(Questions, "id: unterstuetzte", "id: zivilstand");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/5/id", "Die ID «zivilstand» kommt mehrfach vor.");
    }

    [Fact]
    public void Card_must_exist()
    {
        fixture.Replace(Questions, "card: einstieg\n    type: choice", "card: fehlt\n    type: choice");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/card", "Die Fragekarte «fehlt» gibt es nicht.");
    }

    [Fact]
    public void Choice_needs_options()
    {
        fixture.Replace(
            Questions,
            "    options:\n      - { value: employed_main, text: { de: \"angestellt\" } }\n      - { value: self_employed_main, text: { de: \"selbständig\" } }\n",
            string.Empty);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/1", "Eine Frage vom Typ multi_choice braucht Antwortmöglichkeiten (options).");
    }

    [Fact]
    public void Only_choices_have_options()
    {
        fixture.Replace(Questions, WithholdingTax, WithholdingTax + "    options:\n      - { value: a, text: { de: \"A\" } }\n      - { value: b, text: { de: \"B\" } }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/4/options", "Antwortmöglichkeiten (options) gibt es nur bei choice und multi_choice.");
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
        fixture.Replace(Questions, WithholdingTax, WithholdingTax + "    input: { min: 0 }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/4/input", "Grenzen für Eingaben (input) gibt es nur bei number, amount und year.");
    }

    [Fact]
    public void Minimum_is_not_above_maximum()
    {
        fixture.Replace(Questions, "input: { min: 1900, max: 2099 }", "input: { min: 2100, max: 2099 }");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/3/input", "Das Minimum ist grösser als das Maximum.");
    }

    /// <summary>Eine Frage darf die Grenzen des Zielfelds enger fassen, aber nicht weiter (Entscheidungsprotokoll vom 2026-12-12).</summary>
    [Theory]
    [InlineData("input: { min: 1899, max: 2099 }", "/questions/3/input/min", "Die Grenze min: 1899 passt nicht zum Zielfeld «child.birth_year»; es erwartet ein Jahr als ganze Zahl ab 1900.")]
    [InlineData("input: { min: 1900, max: 2099.5 }", "/questions/3/input/max", "Die Grenze max: 2099.5 passt nicht zum Zielfeld «child.birth_year»; es erwartet ein Jahr als ganze Zahl ab 1900.")]
    public void Input_limits_stay_within_the_target_field(string input, string pointer, string message)
    {
        fixture.Replace(Questions, "input: { min: 1900, max: 2099 }", input);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, pointer, message);
    }

    [Fact]
    public void Narrower_input_limits_are_valid()
    {
        fixture.Replace(Questions, "input: { min: 1900, max: 2099 }", "input: { min: 1990, max: 2030 }");

        Valid(fixture);
    }

    [Fact]
    public void Target_must_exist_in_the_answer_model()
    {
        fixture.Replace(Questions, "target: household.withholding_tax", "target: household.fehlt");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/4/target", "Das Zielfeld «household.fehlt» gibt es im Antwortmodell nicht.");
    }

    [Fact]
    public void Target_is_not_derived()
    {
        fixture.Replace(Questions, "target: child.birth_year", "target: child.age");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/3/target", "Das Feld «child.age» wird aus child.birth_year berechnet; eine Frage kann es nicht setzen.");
    }

    [Fact]
    public void Type_fits_the_target()
    {
        fixture.Replace(Questions, "type: multi_choice", "type: choice");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/1/type", "Das Zielfeld «person.employment» ist multi_choice; die Frage hat den Typ choice.");
    }

    [Fact]
    public void Target_of_a_child_needs_repeat_child()
    {
        fixture.Replace(Questions, "    repeat: child\n", string.Empty);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/3", "Das Zielfeld «child.birth_year» gehört zu child; die Frage braucht repeat: child.");
    }

    [Fact]
    public void Repeat_fits_the_target()
    {
        fixture.Replace(Questions, "    repeat: person\n", "    repeat: child\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/1/repeat", "Das Zielfeld «person.employment» gehört zu person; die Frage braucht repeat: person.");
    }

    [Fact]
    public void Target_of_the_household_has_no_repeat()
    {
        fixture.Replace(Questions, WithholdingTax, WithholdingTax + "    repeat: child\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/4/repeat", "Das Zielfeld «household.withholding_tax» gehört zum Haushalt; die Frage hat kein repeat.");
    }

    [Fact]
    public void Options_are_values_of_the_target()
    {
        fixture.Replace(Questions, "{ value: married,", "{ value: verheiratet,");

        SingleIssue(
            fixture,
            CatalogIssueCode.Content,
            Questions,
            "/questions/0/options/1/value",
            "Den Wert «verheiratet» gibt es bei «household.marital_status» nicht. Erlaubt: single, married, separated, divorced, widowed.");
    }

    [Fact]
    public void List_has_no_unknown()
    {
        fixture.Replace(Questions, "    target: household.children\n", "    target: household.children\n    allow_unknown: true\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/2/allow_unknown", "Bei einer Liste gibt es kein «Weiss nicht»; ohne Einträge ist sie leer.");
    }

    [Theory]
    [InlineData(
        "greater_than: { field: child.age, param: \"be:testabzug.alter\" }",
        "greater_than: { field: child.age, param: \"be:testabzug.fehlt\" }",
        "/questions/4/show_if/and/0/any/where/greater_than/param",
        "Den Parameter «testabzug.fehlt» gibt es in parameters.be.yaml nicht.")]
    [InlineData(
        "less_than: { field: child.age, param: \"be:testabzug.alter\" }",
        "less_than: { field: child.age, param: \"zh:testabzug.alter\" }",
        "/questions/4/show_if/and/1/not/any/where/less_than/param",
        "Die Steuerhoheit «zh» fehlt in catalog.yaml.")]
    [InlineData(
        "at_least: \"be:testabzug.anzahl\"",
        "at_least: \"ch:testabzug.anzahl\"",
        "/questions/5/show_if/or/2/count/at_least",
        "Den Parameter «testabzug.anzahl» gibt es in parameters.ch.yaml nicht.")]
    public void Parameter_references_must_exist(string old, string replacement, string pointer, string message)
    {
        fixture.Replace(Questions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, pointer, message);
    }

    /// <summary>Anzeigebedingungen nutzen nur Felder des Antwortmodells, in einem Zusammenhang, in dem es sie gibt.</summary>
    [Theory]
    [InlineData(
        "{ equals: { field: household.marital_status, value: married } }",
        "{ equals: { field: household.fehlt, value: married } }",
        "/questions/4/show_if/and/2/or/0/equals/field",
        "Das Feld «household.fehlt» gibt es im Antwortmodell nicht.")]
    [InlineData(
        "- any: { list: household.children, where: { greater_than: { field: child.age, param: \"be:testabzug.alter\" } } }",
        "- { greater_than: { field: child.age, param: \"be:testabzug.alter\" } }",
        "/questions/4/show_if/and/0/greater_than/field",
        "Das Feld «child.age» gibt es hier nicht: Felder von child nur bei Fragen mit repeat: child oder in any bzw. count über household.children.")]
    [InlineData(
        "any: { list: household.persons, where: { in: { field: person.employment, values: [self_employed_main] } } }",
        "any: { list: household.children, where: { in: { field: person.employment, values: [self_employed_main] } } }",
        "/questions/5/show_if/or/0/any/where/in/field",
        "Das Feld «person.employment» gibt es hier nicht: Felder von person nur bei Fragen mit repeat: person oder in any bzw. count über household.persons.")]
    [InlineData(
        "any: { list: household.children, where: { greater_than:",
        "any: { list: household.marital_status, where: { greater_than:",
        "/questions/4/show_if/and/0/any/list",
        "«household.marital_status» ist keine Liste; any und count gibt es nur bei Listen.")]
    public void Condition_fields_exist_in_their_context(string old, string replacement, string pointer, string message)
    {
        fixture.Replace(Questions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, pointer, message);
    }

    /// <summary>Operator und Wert passen zum Feld: Werte aus dem Antwortmodell, Zahlenvergleiche nur bei gleicher Einheit.</summary>
    [Theory]
    [InlineData(
        "{ equals: { field: household.marital_status, value: married } }",
        "{ equals: { field: household.marital_status, value: verheiratet } }",
        "/questions/4/show_if/and/2/or/0/equals/value",
        "Den Wert «verheiratet» gibt es bei «household.marital_status» nicht. Erlaubt: single, married, separated, divorced, widowed.")]
    [InlineData(
        "{ equals: { field: household.withholding_tax, value: true } }",
        "{ equals: { field: household.withholding_tax, value: \"ja\" } }",
        "/questions/5/show_if/or/3/equals/value",
        "«household.withholding_tax» ist ja oder nein; erwartet true oder false.")]
    [InlineData(
        "{ equals: { field: household.withholding_tax, value: true } }",
        "{ equals: { field: person.employment, value: true } }",
        "/questions/5/show_if/or/3/equals/field",
        "Das Feld «person.employment» gibt es hier nicht")]
    [InlineData(
        "{ in: { field: household.marital_status, values: [single] } }",
        "{ in: { field: household.marital_status, values: [ledig] } }",
        "/questions/4/show_if/and/2/or/1/in/values/0",
        "Den Wert «ledig» gibt es bei «household.marital_status» nicht.")]
    [InlineData(
        "{ equals: { field: household.withholding_tax, value: true } }",
        "{ in: { field: household.withholding_tax, values: [ja] } }",
        "/questions/5/show_if/or/3/in/field",
        "in gibt es nur bei Feldern vom Typ choice und multi_choice; «household.withholding_tax» ist yes_no.")]
    [InlineData(
        "{ in: { field: household.marital_status, values: [single] } }",
        "{ equals: { field: household.children, value: true } }",
        "/questions/4/show_if/and/2/or/1/equals/field",
        "equals gibt es nur bei Feldern vom Typ yes_no und choice; «household.children» ist list.")]
    [InlineData(
        "greater_than: { field: child.age, param: \"be:testabzug.alter\" }",
        "greater_than: { field: child.birth_year, param: \"be:testabzug.alter\" }",
        "/questions/4/show_if/and/0/any/where/greater_than/param",
        "Der Parameter be:testabzug.alter hat die Einheit years, das Feld «child.birth_year» die Einheit calendar_year; verglichen wird nur bei gleicher Einheit.")]
    [InlineData(
        "{ equals: { field: household.withholding_tax, value: true } }",
        "{ less_than: { field: household.withholding_tax, param: \"be:testabzug.max\" } }",
        "/questions/5/show_if/or/3/less_than/field",
        "less_than gibt es nur bei Zahlen, Beträgen und Jahren (number, amount, year); «household.withholding_tax» ist yes_no.")]
    [InlineData(
        "at_least: \"be:testabzug.anzahl\"",
        "at_least: \"be:testabzug.max\"",
        "/questions/5/show_if/or/2/count/at_least",
        "Die Mindestanzahl braucht einen Parameter mit der Einheit count; be:testabzug.max hat die Einheit CHF.")]
    public void Condition_operators_fit_the_field(string old, string replacement, string pointer, string message)
    {
        fixture.Replace(Questions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, pointer, message);
    }

    /// <summary>CLAUDE.md: keine Zahl aus dem Steuerrecht in Fragebedingungen, Zahlenvergleiche nur mit Parameterreferenz.</summary>
    [Fact]
    public void Comparisons_use_a_parameter_not_a_number()
    {
        fixture.Replace(Questions, "greater_than: { field: child.age, param: \"be:testabzug.alter\" }", "greater_than: { field: child.age, value: 18 }");

        HasIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/4/show_if/and/0/any/where/greater_than", "Das Pflichtfeld «param» fehlt.");
        HasIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/4/show_if/and/0/any/where/greater_than/value", "Das Feld «value» ist hier nicht vorgesehen.");
    }

    [Fact]
    public void Equality_compares_text_or_yes_no_only()
    {
        fixture.Replace(Questions, "equals: { field: household.marital_status, value: married }", "equals: { field: household.marital_status, value: 5 }");

        SingleIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/4/show_if/and/2/or/0/equals/value", "Falscher Typ: erwartet Text oder true oder false, gefunden Zahl.");
    }

    // Als Zahl nur «mehr als eins»: Jede andere Anzahl könnte eine Grenze aus dem Steuerrecht sein und gehört als
    // Parameter mit Quelle in den Katalog (plan.md, Entscheidungsprotokoll vom 2026-12-11).
    [Theory]
    [InlineData("1", "Die Zahl 1 ist kleiner als 2.")]
    [InlineData("3", "Die Zahl 3 ist grösser als 2.")]
    public void Count_as_number_is_only_two(string atLeast, string message)
    {
        fixture.Replace(Questions, "at_least: 2", $"at_least: {atLeast}");

        SingleIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/5/show_if/or/1/count/at_least", message);
    }

    [Fact]
    public void Condition_has_exactly_one_operator()
    {
        fixture.Replace(
            Questions,
            "show_if: { exists: { field: household.children } }",
            "show_if: { exists: { field: household.children }, equals: { field: household.marital_status, value: married } }");

        SingleIssue(fixture, CatalogIssueCode.Schema, Questions, "/questions/3/show_if", "Genau ein Operator.");
    }

    [Fact]
    public void Conditions_do_not_form_a_cycle()
    {
        fixture.Replace(Questions, "    allow_unknown: false\n", "    allow_unknown: false\n    show_if: { exists: { field: household.supported_persons } }\n");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/0/show_if", "Die Anzeigebedingungen bilden einen Zyklus: zivilstand → unterstuetzte → quellensteuer → zivilstand.");
    }

    /// <summary>child.age wird aus child.birth_year berechnet; wer child.age liest, hängt von der Frage nach dem Jahrgang ab.</summary>
    [Fact]
    public void Question_does_not_depend_on_itself_through_a_derived_field()
    {
        fixture.Replace(Questions, "show_if: { exists: { field: household.children } }", "show_if: { exists: { field: child.age } }");

        SingleIssue(fixture, CatalogIssueCode.Content, Questions, "/questions/3/show_if", "Die Anzeigebedingungen bilden einen Zyklus: kind-jahrgang → kind-jahrgang.");
    }
}
