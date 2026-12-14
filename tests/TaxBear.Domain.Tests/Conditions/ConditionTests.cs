using System.Text.Json;

using TaxBear.Catalog;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Yaml;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Conditions;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Conditions;

/// <summary>
/// Auswertung der Anzeigebedingungen mit drei Werten (Entscheidungsprotokoll vom 2026-12-11): nicht gefragt ergibt nein,
/// «weiss nicht» ergibt unklar, and, or und not nach Kleene. Die Bedingungen stehen wie in questions.yaml; die Parameter
/// sind erfunden.
/// </summary>
public sealed class ConditionTests
{
    private static readonly TaxYearParameters Parameters = TaxYearParameters.From(Catalog(
        ("test.alter", "age_limit", "years", "child", "14"),
        ("test.ohne_wert", "age_limit", "years", "child", "null"),
        ("test.jahrgang", "threshold", "calendar_year", "child", "2012"),
        ("test.anzahl", "count", "count", "household", "2"),
        ("test.anzahl_ohne_wert", "count", "count", "household", "null"),
        ("test.max", "cap", "CHF", "household", "1000")));

    private static readonly ChildAnswers Born2010 = new() { BirthYear = Answer.Of(2010) };
    private static readonly ChildAnswers Born2015 = new() { BirthYear = Answer.Of(2015) };
    private static readonly ChildAnswers BirthYearUnknown = new() { BirthYear = Answer<int>.Unknown };
    private static readonly ChildAnswers BirthYearNotAsked = new();

    public static TheoryData<string, Truth> YesNo => new()
    {
        { "true", Truth.True },
        { "false", Truth.False },
        { "unknown", Truth.Unknown },
        { "not_asked", Truth.False },
    };

    [Theory]
    [MemberData(nameof(YesNo))]
    public void Equals_on_yes_no(string answer, Truth expected)
    {
        var profile = Profile() with
        {
            WithholdingTax = answer switch
            {
                "true" => Answer.Of(true),
                "false" => Answer.Of(false),
                "unknown" => Answer<bool>.Unknown,
                _ => Answer<bool>.NotAsked,
            },
        };

        Assert.Equal(expected, Evaluate("equals: { field: household.withholding_tax, value: true }", profile));
    }

    [Fact]
    public void Equals_and_in_on_a_choice()
    {
        var married = Profile() with { MaritalStatus = Answer.Of(MaritalStatus.Married) };
        var unknown = Profile() with { MaritalStatus = Answer<MaritalStatus>.Unknown };

        Assert.Equal(Truth.True, Evaluate("equals: { field: household.marital_status, value: married }", married));
        Assert.Equal(Truth.False, Evaluate("equals: { field: household.marital_status, value: single }", married));
        Assert.Equal(Truth.Unknown, Evaluate("equals: { field: household.marital_status, value: single }", unknown));
        Assert.Equal(Truth.False, Evaluate("equals: { field: household.marital_status, value: single }", Profile()));
        Assert.Equal(Truth.True, Evaluate("in: { field: household.marital_status, values: [separated, married] }", married));
        Assert.Equal(Truth.False, Evaluate("in: { field: household.marital_status, values: [separated, divorced] }", married));
        Assert.Equal(Truth.Unknown, Evaluate("in: { field: household.marital_status, values: [married] }", unknown));
        Assert.Equal(Truth.False, Evaluate("in: { field: household.marital_status, values: [married] }", Profile()));
    }

    /// <summary>Bei einer Mehrfachauswahl heisst in: mindestens ein gewählter Wert steht in der Liste.</summary>
    [Theory]
    [InlineData(Employment.EmployedMain | Employment.SelfEmployedSide, Truth.True)]
    [InlineData(Employment.SelfEmployedSide, Truth.True)]
    [InlineData(Employment.EmployedMain, Truth.False)]
    [InlineData(Employment.None, Truth.False)]
    public void In_on_a_multi_choice_means_any_selected(Employment employment, Truth expected)
    {
        var profile = new TaxpayerProfile { Persons = [new PersonAnswers { Employment = Answer.Of(employment) }] };

        Assert.Equal(expected, Evaluate("in: { field: person.employment, values: [self_employed_main, self_employed_side] }", profile, Scope.Person(1), ScopeKind.Person));
    }

    /// <summary>child.age = Steuerjahr minus Jahrgang: 2026 ist ein Kind mit Jahrgang 2010 16, mit Jahrgang 2015 11.</summary>
    [Fact]
    public void Comparison_with_a_parameter()
    {
        var profile = Profile() with { Children = [Born2010, Born2015, BirthYearUnknown, BirthYearNotAsked] };

        Assert.Equal(
            [Truth.True, Truth.False, Truth.Unknown, Truth.False],
            Children(profile).Select(scope => Evaluate("greater_than: { field: child.age, param: be:test.alter }", profile, scope, ScopeKind.Child)));
        Assert.Equal(
            [Truth.False, Truth.True, Truth.Unknown, Truth.False],
            Children(profile).Select(scope => Evaluate("less_than: { field: child.age, param: be:test.alter }", profile, scope, ScopeKind.Child)));
        Assert.Equal(
            [Truth.True, Truth.False, Truth.Unknown, Truth.False],
            Children(profile).Select(scope => Evaluate("less_than: { field: child.birth_year, param: be:test.jahrgang }", profile, scope, ScopeKind.Child)));
    }

    /// <summary>Gleich viel wie die Grenze ist weder grösser noch kleiner.</summary>
    [Fact]
    public void Comparison_is_strict()
    {
        var profile = Profile() with { Children = [new ChildAnswers { BirthYear = Answer.Of(2012) }] };

        Assert.Equal(Truth.False, Evaluate("greater_than: { field: child.age, param: be:test.alter }", profile, Scope.Child(1), ScopeKind.Child));
        Assert.Equal(Truth.False, Evaluate("less_than: { field: child.age, param: be:test.alter }", profile, Scope.Child(1), ScopeKind.Child));
    }

    /// <summary>Fehlt der Wert eines Parameters (öffentlich: nicht verifiziert), ist der Vergleich unklar.</summary>
    [Theory]
    [InlineData("be:test.ohne_wert")]
    [InlineData("be:test.fehlt")]
    public void Comparison_without_parameter_value_is_unknown(string parameter)
    {
        var profile = Profile() with { Children = [Born2010] };

        Assert.Equal(Truth.Unknown, Evaluate($"greater_than: {{ field: child.age, param: {parameter} }}", profile, Scope.Child(1), ScopeKind.Child));
    }

    [Fact]
    public void Exists_on_fields_and_lists()
    {
        Assert.Equal(Truth.True, Evaluate("exists: { field: household.marital_status }", Profile() with { MaritalStatus = Answer.Of(MaritalStatus.Single) }));
        Assert.Equal(Truth.Unknown, Evaluate("exists: { field: household.marital_status }", Profile() with { MaritalStatus = Answer<MaritalStatus>.Unknown }));
        Assert.Equal(Truth.False, Evaluate("exists: { field: household.marital_status }", Profile()));
        Assert.Equal(Truth.True, Evaluate("exists: { field: household.children }", Profile() with { Children = [BirthYearNotAsked] }));
        Assert.Equal(Truth.False, Evaluate("exists: { field: household.children }", Profile()));
    }

    [Theory]
    [InlineData(new[] { 2015, 2010 }, Truth.True)]
    [InlineData(new[] { 2015, 0 }, Truth.Unknown)]
    [InlineData(new[] { 0, 2010 }, Truth.True)]
    [InlineData(new[] { 2015, 2016 }, Truth.False)]
    [InlineData(new int[0], Truth.False)]
    public void Any_is_true_if_one_item_is(int[] birthYears, Truth expected)
    {
        var profile = Profile() with { Children = Children(birthYears) };

        Assert.Equal(expected, Evaluate("any: { list: household.children, where: { greater_than: { field: child.age, param: be:test.alter } } }", profile));
    }

    /// <summary>count: erfüllt, sobald genug Einträge sicher passen; unklar, wenn es mit den unklaren reichen könnte.</summary>
    [Theory]
    [InlineData(new[] { 2010, 2011 }, Truth.True)]
    [InlineData(new[] { 2010, 2015, 2011 }, Truth.True)]
    [InlineData(new[] { 2010, 0 }, Truth.Unknown)]
    [InlineData(new[] { 0, 0 }, Truth.Unknown)]
    [InlineData(new[] { 2010, 2015 }, Truth.False)]
    [InlineData(new[] { 2010, 0, 2015 }, Truth.Unknown)]
    [InlineData(new[] { 2010 }, Truth.False)]
    public void Count_with_a_condition(int[] birthYears, Truth expected)
    {
        var profile = Profile() with { Children = Children(birthYears) };
        const string Where = "where: { greater_than: { field: child.age, param: be:test.alter } }";

        Assert.Equal(expected, Evaluate($"count: {{ list: household.children, {Where}, at_least: 2 }}", profile));
        Assert.Equal(expected, Evaluate($"count: {{ list: household.children, {Where}, at_least: be:test.anzahl }}", profile));
    }

    [Theory]
    [InlineData(0, Truth.False)]
    [InlineData(1, Truth.False)]
    [InlineData(2, Truth.True)]
    [InlineData(3, Truth.True)]
    public void Count_without_condition_counts_the_items(int children, Truth expected)
    {
        var profile = Profile() with { Children = [.. Enumerable.Repeat(BirthYearNotAsked, children)] };

        Assert.Equal(expected, Evaluate("count: { list: household.children, at_least: 2 }", profile));
    }

    [Fact]
    public void Count_without_parameter_value_is_unknown()
    {
        var profile = Profile() with { Children = [Born2010, Born2010, Born2010] };

        Assert.Equal(Truth.Unknown, Evaluate("count: { list: household.children, at_least: be:test.anzahl_ohne_wert }", profile));
    }

    /// <summary>and, or und not nach Kleene: Ein Nein entscheidet and, ein Ja entscheidet or, sonst bleibt es unklar.</summary>
    [Theory]
    [InlineData(Truth.True, Truth.True, Truth.True, Truth.True)]
    [InlineData(Truth.True, Truth.Unknown, Truth.Unknown, Truth.True)]
    [InlineData(Truth.True, Truth.False, Truth.False, Truth.True)]
    [InlineData(Truth.Unknown, Truth.Unknown, Truth.Unknown, Truth.Unknown)]
    [InlineData(Truth.Unknown, Truth.False, Truth.False, Truth.Unknown)]
    [InlineData(Truth.False, Truth.False, Truth.False, Truth.False)]
    [InlineData(Truth.False, Truth.Unknown, Truth.False, Truth.Unknown)]
    public void And_or_not_follow_kleene(Truth left, Truth right, Truth and, Truth or)
    {
        var profile = Profile() with { WithholdingTax = Of(left), OrdinaryTaxReturn = Of(right) };
        const string Left = "{ equals: { field: household.withholding_tax, value: true } }";
        const string Right = "{ equals: { field: household.ordinary_tax_return, value: true } }";

        Assert.Equal(and, Evaluate($"and: [{Left}, {Right}]", profile));
        Assert.Equal(and, Evaluate($"and: [{Right}, {Left}]", profile));
        Assert.Equal(or, Evaluate($"or: [{Left}, {Right}]", profile));
        Assert.Equal(or, Evaluate($"or: [{Right}, {Left}]", profile));
        Assert.Equal(left == Truth.Unknown ? Truth.Unknown : left == Truth.True ? Truth.False : Truth.True, Evaluate($"not: {Left}", profile));
    }

    [Fact]
    public void Truth_logic_tables()
    {
        Truth[] values = [Truth.False, Truth.Unknown, Truth.True];

        Assert.Equal([Truth.True, Truth.Unknown, Truth.False], values.Select(value => value.Not()));
        Assert.Equal(
            [Truth.False, Truth.False, Truth.False, Truth.False, Truth.Unknown, Truth.Unknown, Truth.False, Truth.Unknown, Truth.True],
            values.SelectMany(left => values.Select(right => left.And(right))));
        Assert.Equal(
            [Truth.False, Truth.Unknown, Truth.True, Truth.Unknown, Truth.Unknown, Truth.True, Truth.True, Truth.True, Truth.True],
            values.SelectMany(left => values.Select(right => left.Or(right))));
    }

    /// <summary>Bei Fragen mit repeat gilt der Eintrag der Frage; in any und count der jeweilige Eintrag der Liste, danach wieder der der Frage.</summary>
    [Fact]
    public void Innermost_binding_wins_and_is_restored()
    {
        var profile = Profile() with { Children = [Born2010, Born2015] };
        const string Condition =
            """
            and:
              - { greater_than: { field: child.age, param: be:test.alter } }
              - { any: { list: household.children, where: { less_than: { field: child.age, param: be:test.alter } } } }
              - { greater_than: { field: child.age, param: be:test.alter } }
            """;

        Assert.Equal(Truth.True, Evaluate(Condition, profile, Scope.Child(1), ScopeKind.Child));
        Assert.Equal(Truth.False, Evaluate(Condition, profile, Scope.Child(2), ScopeKind.Child));
    }

    [Fact]
    public void Persons_and_children_combine()
    {
        var profile = new TaxpayerProfile
        {
            Persons = [new PersonAnswers { Employment = Answer.Of(Employment.SelfEmployedMain) }],
            Children = [Born2015],
        };
        const string Condition =
            """
            any:
              list: household.persons
              where:
                and:
                  - { in: { field: person.employment, values: [self_employed_main] } }
                  - { any: { list: household.children, where: { less_than: { field: child.age, param: be:test.alter } } } }
            """;

        Assert.Equal(Truth.True, Evaluate(Condition, profile));
        Assert.Equal(Truth.False, Evaluate(Condition, profile with { Children = [Born2010] }));
    }

    [Fact]
    public void Scope_outside_the_profile_is_rejected()
    {
        var condition = Compile("exists: { field: child.birth_year }", ScopeKind.Child);

        Assert.Throws<ArgumentOutOfRangeException>(() => condition.Evaluate(Profile(), Parameters, Scope.Child(1)));
    }

    [Theory]
    [InlineData("exists: { field: household.hobby }", ScopeKind.Household, "/exists/field", "Das Feld «household.hobby» gibt es im Antwortmodell nicht.")]
    [InlineData("exists: { field: child.birth_year }", ScopeKind.Household, "/exists/field", "Das Feld «child.birth_year» gibt es hier nicht: Felder von child nur bei Fragen mit repeat: child oder in any bzw. count über household.children.")]
    [InlineData("exists: { field: child.birth_year }", ScopeKind.Person, "/exists/field", "Das Feld «child.birth_year» gibt es hier nicht")]
    [InlineData("any: { list: household.persons, where: { exists: { field: child.age } } }", ScopeKind.Household, "/any/where/exists/field", "Das Feld «child.age» gibt es hier nicht")]
    [InlineData("equals: { field: household.children, value: true }", ScopeKind.Household, "/equals/field", "equals gibt es nur bei Feldern vom Typ yes_no und choice; «household.children» ist list.")]
    [InlineData("equals: { field: household.withholding_tax, value: ja }", ScopeKind.Household, "/equals/value", "«household.withholding_tax» ist ja oder nein; erwartet true oder false.")]
    [InlineData("equals: { field: household.marital_status, value: ledig }", ScopeKind.Household, "/equals/value", "Den Wert «ledig» gibt es bei «household.marital_status» nicht. Erlaubt: single, married, separated, divorced, widowed.")]
    [InlineData("in: { field: household.marital_status, values: [single, ledig] }", ScopeKind.Household, "/in/values/1", "Den Wert «ledig» gibt es bei «household.marital_status» nicht.")]
    [InlineData("in: { field: household.withholding_tax, values: [single] }", ScopeKind.Household, "/in/field", "in gibt es nur bei Feldern vom Typ choice und multi_choice; «household.withholding_tax» ist yes_no.")]
    [InlineData("less_than: { field: household.withholding_tax, param: be:test.max }", ScopeKind.Household, "/less_than/field", "less_than gibt es nur bei Zahlen, Beträgen und Jahren (number, amount, year); «household.withholding_tax» ist yes_no.")]
    [InlineData("greater_than: { field: child.birth_year, param: be:test.alter }", ScopeKind.Child, "/greater_than/param", "Der Parameter be:test.alter hat die Einheit years, das Feld «child.birth_year» die Einheit calendar_year; verglichen wird nur bei gleicher Einheit.")]
    [InlineData("greater_than: { field: child.age, param: alter }", ScopeKind.Child, "/greater_than/param", "alter")]
    [InlineData("any: { list: household.marital_status, where: { exists: { field: child.age } } }", ScopeKind.Household, "/any/list", "«household.marital_status» ist keine Liste; any und count gibt es nur bei Listen.")]
    [InlineData("count: { list: household.children, at_least: be:test.max }", ScopeKind.Household, "/count/at_least", "Die Mindestanzahl braucht einen Parameter mit der Einheit count; be:test.max hat die Einheit CHF.")]
    [InlineData("count: { list: household.children, at_least: 1.5 }", ScopeKind.Household, "/count/at_least", "Die Mindestanzahl ist eine ganze Zahl oder ein Verweis auf einen Parameter wie be:schluessel.")]
    [InlineData("or: [ { exists: { field: household.children } }, { not: { exists: { field: person.employment } } } ]", ScopeKind.Household, "/or/1/not/exists/field", "Das Feld «person.employment» gibt es hier nicht")]
    public void Invalid_condition_is_reported(string condition, ScopeKind repeat, string pointer, string message)
    {
        var compilation = ConditionCompiler.Compile(Contract(condition), repeat, UnitOf);

        Assert.Null(compilation.Condition);
        var issue = Assert.Single(compilation.Issues);
        Assert.Equal(pointer, issue.Pointer);
        Assert.Contains(message, issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Condition_needs_exactly_one_operator()
    {
        var both = Contract("exists: { field: household.children }") with { Not = Contract("exists: { field: household.children }") };

        Assert.Equal("Eine Bedingung braucht genau einen Operator.", Assert.Single(ConditionCompiler.Compile(both).Issues).Message);
    }

    /// <summary>Ohne Funktion für die Einheiten prüft der Compiler sie nicht; catalog validate prüft sie mit den Parameterdateien.</summary>
    [Fact]
    public void Units_are_checked_only_with_a_lookup()
    {
        Assert.NotNull(ConditionCompiler.Compile(Contract("greater_than: { field: child.birth_year, param: be:test.alter }"), ScopeKind.Child).Condition);
    }

    private static Unit? UnitOf(ParameterRef reference) => Parameters.Find(reference)?.Unit;

    private static TaxpayerProfile Profile() => new() { Persons = [new PersonAnswers()] };

    private static IEnumerable<Scope> Children(TaxpayerProfile profile) => Enumerable.Range(1, profile.Children.Count).Select(Scope.Child);

    /// <summary>Kinder nach Jahrgang; 0 heisst «weiss nicht».</summary>
    private static List<ChildAnswers> Children(int[] birthYears) =>
        [.. birthYears.Select(year => year == 0 ? BirthYearUnknown : new ChildAnswers { BirthYear = Answer.Of(year) })];

    private static Answer<bool> Of(Truth truth) => truth switch
    {
        Truth.True => Answer.Of(true),
        Truth.False => Answer.Of(false),
        _ => Answer<bool>.Unknown,
    };

    private static Truth Evaluate(string condition, TaxpayerProfile profile, Scope scope = default, ScopeKind repeat = ScopeKind.Household) =>
        Compile(condition, repeat).Evaluate(profile, Parameters, scope);

    private static CompiledCondition Compile(string condition, ScopeKind repeat = ScopeKind.Household)
    {
        var compilation = ConditionCompiler.Compile(Contract(condition), repeat, UnitOf);
        Assert.True(compilation.Condition is not null, string.Join(Environment.NewLine, compilation.Issues));
        return compilation.Condition;
    }

    /// <summary>Bedingung in der Schreibweise von questions.yaml, über das Katalogmodell in den Vertrag der API.</summary>
    private static CatalogCondition Contract(string yaml) =>
        CatalogExport.ShowIf(YamlJsonReader.Read(yaml).Root.Deserialize(CatalogJsonContext.Default.Condition)!);

    private static TaxYearCatalog Catalog(params (string Key, string Kind, string Unit, string Scope, string Value)[] parameters) =>
        new(
            2026,
            "draft",
            null,
            true,
            "natural_person",
            new Dictionary<string, CatalogJurisdiction> { ["be"] = new(["income", "wealth"]) },
            new Dictionary<string, IReadOnlyList<CatalogParameter>>
            {
                ["be"] = [.. parameters.Select(parameter => new CatalogParameter(
                    parameter.Key,
                    parameter.Kind,
                    parameter.Unit,
                    parameter.Scope,
                    JsonDocument.Parse(parameter.Value).RootElement,
                    "be-test",
                    "Ziffer 1",
                    false))],
            },
            [],
            [],
            [],
            [],
            []);
}
