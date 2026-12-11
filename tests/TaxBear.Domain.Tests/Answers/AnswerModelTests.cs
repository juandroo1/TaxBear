using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Answers;

/// <summary>Register der Felder (plan.md, Abschnitt 3, «Antworten»): Pfade, Typen und Lesen und Schreiben ohne Reflection.</summary>
public sealed class AnswerModelTests
{
    public static TheoryData<string, FieldValue> Values => new()
    {
        { "household.resident_in_bern", FieldValue.YesNo(true) },
        { "household.full_year_liability", FieldValue.YesNo(false) },
        { "household.withholding_tax", FieldValue.Unknown },
        { "household.ordinary_tax_return", FieldValue.YesNo(true) },
        { "household.marital_status", FieldValue.Choice("separated") },
        { "person.employment", FieldValue.MultiChoice(["employed_main", "self_employed_side"]) },
        { "person.employment", FieldValue.MultiChoice([]) },
        { "child.birth_year", FieldValue.Number(2015) },
        { "child.birth_year", FieldValue.Unknown },
    };

    [Fact]
    public void Paths_are_unique_snake_case_and_name_their_owner()
    {
        Assert.Equal(AnswerModel.Fields.Count, AnswerModel.Fields.Select(field => field.Path).Distinct(StringComparer.Ordinal).Count());
        Assert.All(AnswerModel.Fields, field =>
        {
            Assert.Matches("^(household|person|child|supported_person)\\.[a-z]+(_[a-z0-9]+)*$", field.Path);
            Assert.Equal($"{ScopeKinds.Names.NameOf(field.Owner)}.{field.Name}", field.Path);
            Assert.Same(field, AnswerModel.Find(field.Path));
            Assert.False(string.IsNullOrWhiteSpace(field.Description));
        });
    }

    /// <summary>Jede Art von Eintrag hat genau eine Liste im Haushalt; Listen gibt es nur dort.</summary>
    [Fact]
    public void Each_item_kind_has_one_list_in_the_household()
    {
        var lists = AnswerModel.Fields.Where(field => field.Kind == FieldKind.List).ToList();

        Assert.All(lists, list => Assert.Equal(ScopeKind.Household, list.Owner));
        Assert.Equal([ScopeKind.Person, ScopeKind.Child, ScopeKind.SupportedPerson], lists.Select(list => list.ItemKind!.Value));
        Assert.Equal("household.children", AnswerModel.ListOf(ScopeKind.Child)!.Path);
        Assert.Null(AnswerModel.ListOf(ScopeKind.Household));
    }

    [Fact]
    public void Choices_name_their_values()
    {
        Assert.Equal(AnswerNames.MaritalStatus.Names, AnswerModel.Find("household.marital_status")!.Values);
        Assert.Equal(AnswerNames.Employment.Names, AnswerModel.Find("person.employment")!.Values);
        Assert.All(AnswerModel.Fields.Where(field => field.Kind is not (FieldKind.Choice or FieldKind.MultiChoice)), field => Assert.Empty(field.Values));
    }

    [Fact]
    public void Numbers_carry_a_unit()
    {
        Assert.Equal(Unit.CalendarYear, AnswerModel.Find("child.birth_year")!.Unit);
        Assert.Equal(Unit.Years, AnswerModel.Find("child.age")!.Unit);
        Assert.All(AnswerModel.Fields.Where(field => !field.IsNumeric), field => Assert.Null(field.Unit));
    }

    [Fact]
    public void Persons_are_one_or_two()
    {
        var persons = AnswerModel.Find("household.persons")!;

        Assert.Equal((1, 2), (persons.MinItems, persons.MaxItems));
        Assert.Null(AnswerModel.Find("household.children")!.MaxItems);
    }

    [Theory]
    [MemberData(nameof(Values))]
    public void Written_value_is_read_back(string path, FieldValue value)
    {
        var field = AnswerModel.Find(path)!;
        var entity = AnswerModel.Create(field.Owner);

        Assert.Equal(FieldValue.NotAsked, field.Read(entity, 2026));
        Assert.Equal(value, field.Read(field.Write(entity, value), 2026));
    }

    [Fact]
    public void Writing_sets_the_typed_answer()
    {
        var profile = (TaxpayerProfile)AnswerModel.Find("household.marital_status")!.Write(new TaxpayerProfile(), FieldValue.Choice("married"));
        var person = (PersonAnswers)AnswerModel.Find("person.employment")!.Write(new PersonAnswers(), FieldValue.MultiChoice(["employed_main", "retired"]));
        var child = (ChildAnswers)AnswerModel.Find("child.birth_year")!.Write(new ChildAnswers(), FieldValue.Number(2015));

        Assert.Equal(Answer.Of(MaritalStatus.Married), profile.MaritalStatus);
        Assert.Equal(Answer.Of(Employment.EmployedMain | Employment.Retired), person.Employment);
        Assert.Equal(Answer.Of(2015), child.BirthYear);
    }

    [Fact]
    public void Lists_are_read_and_written_as_items()
    {
        var children = AnswerModel.Find("household.children")!;
        var items = new List<object> { new ChildAnswers { BirthYear = Answer.Of(2015) }, new ChildAnswers() };

        var profile = (TaxpayerProfile)children.Write(new TaxpayerProfile(), FieldValue.Items(items));

        Assert.Equal(items, children.Read(profile, 2026).AsItems());
        Assert.Equal(2, profile.Children.Count);
        Assert.Equal(FieldValue.Items([]), AnswerModel.Find("household.persons")!.Read(new TaxpayerProfile(), 2026));
    }

    /// <summary>child.age = Steuerjahr minus Jahrgang (Entscheidungsprotokoll vom 2026-12-11); setzen lässt es sich nicht.</summary>
    [Fact]
    public void Age_is_derived_from_the_birth_year()
    {
        var age = AnswerModel.Find("child.age")!;

        Assert.True(age.IsDerived);
        Assert.Equal(["child.birth_year"], age.DependsOn);
        Assert.Equal(FieldValue.Number(11), age.Read(new ChildAnswers { BirthYear = Answer.Of(2015) }, 2026));
        Assert.Equal(FieldValue.Number(12), age.Read(new ChildAnswers { BirthYear = Answer.Of(2015) }, 2027));
        Assert.Equal(FieldValue.Unknown, age.Read(new ChildAnswers { BirthYear = Answer<int>.Unknown }, 2026));
        Assert.Equal(FieldValue.NotAsked, age.Read(new ChildAnswers(), 2026));
        Assert.Throws<InvalidOperationException>(() => age.Write(new ChildAnswers(), FieldValue.Number(11)));
    }

    [Fact]
    public void Wrong_value_type_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => AnswerModel.Find("household.resident_in_bern")!.Write(new TaxpayerProfile(), FieldValue.Number(1)));
        Assert.Throws<FormatException>(() => AnswerModel.Find("household.marital_status")!.Write(new TaxpayerProfile(), FieldValue.Choice("ledig")));
        Assert.Throws<ArgumentException>(() => AnswerModel.Find("child.birth_year")!.Write(new ChildAnswers(), FieldValue.Number(2015.5m)));
    }

    [Fact]
    public void Entity_is_found_by_scope()
    {
        var first = new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) };
        var profile = new TaxpayerProfile { Persons = [first, new PersonAnswers()], Children = [new ChildAnswers()] };

        Assert.Same(profile, AnswerModel.Entity(profile, Scope.Household));
        Assert.Same(first, AnswerModel.Entity(profile, Scope.Person(1)));
        Assert.Same(profile.Children[0], AnswerModel.Entity(profile, Scope.Child(1)));
        Assert.Null(AnswerModel.Entity(profile, Scope.Person(3)));
        Assert.Null(AnswerModel.Entity(profile, Scope.SupportedPerson(1)));
    }
}
