using System.Text.Json.Nodes;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests;

/// <summary>Kleine Werttypen der Domain: Antwort, Bezug, Steuerhoheit, Verweis auf Parameter, Tag im Jahr, Namen.</summary>
public sealed class ValueTypeTests
{
    [Fact]
    public void Answer_has_three_states()
    {
        Assert.Equal(AnswerState.NotAsked, default(Answer<int>).State);
        Assert.Equal(Answer<int>.NotAsked, default);
        Assert.Equal(AnswerState.Unknown, Answer<int>.Unknown.State);
        Assert.Equal(AnswerState.Answered, Answer.Of(0).State);
        Assert.NotEqual(Answer<int>.NotAsked, Answer.Of(0));
        Assert.NotEqual(Answer<int>.Unknown, Answer.Of(0));
        Assert.Equal(Answer.Of(2015), Answer.Of(2015));
    }

    [Fact]
    public void Answer_has_a_value_only_when_answered()
    {
        Assert.Equal(7, Answer.Of(7).Value);
        Assert.Equal(7, Answer.Of(7).ValueOrNull);
        Assert.Null(Answer<int>.Unknown.ValueOrNull);
        Assert.Throws<InvalidOperationException>(() => Answer<int>.Unknown.Value);
        Assert.Throws<InvalidOperationException>(() => Answer<int>.NotAsked.Value);
        Assert.Equal(["not asked", "unknown", "7"], [Answer<int>.NotAsked.ToString(), Answer<int>.Unknown.ToString(), Answer.Of(7).ToString()]);
    }

    [Theory]
    [InlineData("household", ScopeKind.Household, 0)]
    [InlineData("person:1", ScopeKind.Person, 1)]
    [InlineData("person:2", ScopeKind.Person, 2)]
    [InlineData("child:12", ScopeKind.Child, 12)]
    [InlineData("supported_person:1", ScopeKind.SupportedPerson, 1)]
    public void Scope_is_parsed_and_written(string text, ScopeKind kind, int number)
    {
        var scope = Scope.Parse(text);

        Assert.Equal((kind, number), (scope.Kind, scope.Number));
        Assert.Equal(text, scope.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("household:1")]
    [InlineData("person")]
    [InlineData("person:")]
    [InlineData("person:0")]
    [InlineData("person:01")]
    [InlineData("person:-1")]
    [InlineData("person:+1")]
    [InlineData("person: 1")]
    [InlineData("Person:1")]
    [InlineData("kind:1")]
    public void Invalid_scope_is_rejected(string? text)
    {
        Assert.False(Scope.TryParse(text, out _));
    }

    [Fact]
    public void Scope_numbers_start_at_one()
    {
        Assert.Equal(Scope.Household, Scope.Of(ScopeKind.Household, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Scope.Of(ScopeKind.Household, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Scope.Person(0));
        Assert.Throws<FormatException>(() => Scope.Parse("person:0"));
    }

    [Fact]
    public void Jurisdiction_is_two_lowercase_letters()
    {
        Assert.Equal("be", JurisdictionId.Be.Value);
        Assert.Equal(JurisdictionId.Ch, new JurisdictionId("ch"));
        Assert.All(new[] { "BE", "b", "bern", "b1", "" }, value => Assert.Throws<ArgumentException>(() => new JurisdictionId(value)));
    }

    [Theory]
    [InlineData("be:fahrkosten.max", "be", "fahrkosten.max")]
    [InlineData("ch:saeule_3a.mit_pk.max", "ch", "saeule_3a.mit_pk.max")]
    public void Parameter_reference_is_parsed_and_written(string text, string jurisdiction, string key)
    {
        var reference = ParameterRef.Parse(text);

        Assert.Equal((new JurisdictionId(jurisdiction), key), (reference.Jurisdiction, reference.Key));
        Assert.Equal(text, reference.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("fahrkosten.max")]
    [InlineData("be:fahrkosten")]
    [InlineData("BE:fahrkosten.max")]
    [InlineData("be:Fahrkosten.max")]
    [InlineData("be:fahrkosten..max")]
    [InlineData("be:fahrkosten.max.")]
    [InlineData("be:fahrkosten-max.x")]
    public void Invalid_parameter_reference_is_rejected(string? text)
    {
        Assert.False(ParameterRef.TryParse(text, out _));
    }

    [Theory]
    [InlineData("--03-31", 3, 31)]
    [InlineData("--02-29", 2, 29)]
    [InlineData("--12-01", 12, 1)]
    public void Month_day_is_parsed_and_written(string text, int month, int day)
    {
        Assert.True(MonthDay.TryParse(text, out var value));
        Assert.Equal((month, day), (value.Month, value.Day));
        Assert.Equal(text, value.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("03-31")]
    [InlineData("--3-31")]
    [InlineData("--13-01")]
    [InlineData("--04-31")]
    [InlineData("--02-30")]
    [InlineData("--00-10")]
    [InlineData("2026-03-31")]
    public void Invalid_month_day_is_rejected(string? text)
    {
        Assert.False(MonthDay.TryParse(text, out _));
    }

    [Fact]
    public void Name_table_maps_both_ways()
    {
        Assert.Equal("self_employed_main", AnswerNames.Employment.NameOf(Employment.SelfEmployedMain));
        Assert.Equal(MaritalStatus.Widowed, AnswerNames.MaritalStatus.Parse("widowed"));
        Assert.False(AnswerNames.MaritalStatus.TryParse("Widowed", out _));
        Assert.Equal("Den Wert «ledig» gibt es nicht. Erlaubt: single, married, separated, divorced, widowed.", Assert.Throws<FormatException>(() => AnswerNames.MaritalStatus.Parse("ledig")).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => AnswerNames.Employment.NameOf(Employment.EmployedMain | Employment.Retired));
    }

    [Fact]
    public void Name_table_rejects_duplicates()
    {
        Assert.Throws<ArgumentException>(() => new NameTable<TaxKind>((TaxKind.Income, "income"), (TaxKind.Wealth, "income")));
        Assert.Throws<ArgumentException>(() => new NameTable<TaxKind>((TaxKind.Income, "income"), (TaxKind.Income, "wealth")));
    }

    /// <summary>Die Namen der Domain sind die Werte der Schemas im Katalog (catalog/schemas).</summary>
    [Fact]
    public void Names_match_the_catalog_schemas()
    {
        Assert.Equal(SchemaEnum("common", "tax_kind"), Sorted(TaxKinds.Names.Names));
        Assert.Equal(SchemaEnum("common", "scope"), Sorted(ScopeKinds.Names.Names));
        Assert.Equal(SchemaEnum("questions", "question", "repeat"), Sorted(ScopeKinds.Names.Names.Where(name => name != "household")));
        Assert.Equal(SchemaEnum("questions", "question", "type"), Sorted(FieldKinds.Names.Names));
        Assert.Equal(SchemaEnum("parameters", "parameter", "kind"), Sorted(ParameterKinds.Names.Names));
        Assert.Equal(SchemaEnum("parameters", "parameter", "unit"), Sorted(Units.Names.Names));
    }

    private static List<string> SchemaEnum(string schema, string definition, string? property = null)
    {
        var root = JsonNode.Parse(File.ReadAllText(RepositoryLayout.PathOf($"catalog/schemas/{schema}.schema.json")))!;
        var node = root["definitions"]![definition]!;
        if (property is not null)
        {
            node = node["properties"]![property]!;
        }

        return Sorted(node["enum"]!.AsArray().Select(value => value!.GetValue<string>()));
    }

    private static List<string> Sorted(IEnumerable<string> names) => [.. names.Order(StringComparer.Ordinal)];
}
