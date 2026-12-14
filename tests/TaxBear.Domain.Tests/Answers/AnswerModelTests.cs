using System.Reflection;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Answers;

/// <summary>
/// Register der Felder (plan.md, Abschnitt 3, «Antworten»): Pfade, Typen, Grenzen und Lesen und Schreiben ohne Reflection.
/// Die Tests selbst nutzen Reflection, um das Register mit den Eigenschaften der Antworten zu vergleichen.
/// </summary>
public sealed class AnswerModelTests
{
    private static readonly (Type Type, ScopeKind Kind)[] Parts =
    [
        (typeof(TaxpayerProfile), ScopeKind.Household),
        (typeof(PersonAnswers), ScopeKind.Person),
        (typeof(ChildAnswers), ScopeKind.Child),
        (typeof(SupportedPersonAnswers), ScopeKind.SupportedPerson),
    ];

    public static TheoryData<string, FieldValue> Values => new()
    {
        { "household.resident_in_bern", FieldValue.YesNo(true) },
        { "household.full_year_liability", FieldValue.YesNo(false) },
        { "household.withholding_tax", FieldValue.Unknown },
        { "household.ordinary_tax_return", FieldValue.YesNo(true) },
        { "household.marital_status", FieldValue.Choice("separated") },
        { "household.living_arrangement", FieldValue.Choice("separate_households") },
        { "household.partner_situation", FieldValue.MultiChoice(["unable_to_work", "unable_to_care"]) },
        { "household.net_income_ch", FieldValue.Number(84250.35m) },
        { "person.employment", FieldValue.MultiChoice(["employed_main", "self_employed_side"]) },
        { "person.commute", FieldValue.MultiChoice([]) },
        { "person.employment", FieldValue.Unknown },
        { "person.self_employment_income", FieldValue.Number(-12500) },
        { "person.vehicle_distance", FieldValue.Number(12.5m) },
        { "person.diet", FieldValue.Choice("coeliac") },
        { "child.birth_year", FieldValue.Number(2015) },
        { "child.birth_year", FieldValue.Unknown },
        { "child.birth_month", FieldValue.Number(12) },
        { "child.care_level", FieldValue.Number(4) },
        { "supported_person.care_needs", FieldValue.MultiChoice(["permanent_care", "disability"]) },
        { "supported_person.children_count", FieldValue.Number(0) },
    };

    /// <summary>Alle Felder, die ein Profil setzen kann: ohne berechnete Felder und ohne Listen.</summary>
    public static TheoryData<string> WritablePaths()
    {
        var paths = new TheoryData<string>();
        foreach (var field in AnswerModel.Fields.Where(IsWritable))
        {
            paths.Add(field.Path);
        }

        return paths;
    }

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

    /// <summary>Das Register folgt der Reihenfolge der Teile: Haushalt, Person, Kind, unterstützte Person.</summary>
    [Fact]
    public void Fields_are_grouped_by_part()
    {
        Assert.Equal(Parts.Select(part => part.Kind), AnswerModel.Fields.Select(field => field.Owner).Distinct());
        Assert.Equal(AnswerModel.Fields, Parts.SelectMany(part => AnswerModel.FieldsOf(part.Kind)));
    }

    /// <summary>Jede Antwort im Modell hat ein Feld im Register, jedes Feld eine Antwort; der Name ist der Pfad in PascalCase.</summary>
    [Fact]
    public void Every_answer_has_a_field()
    {
        Assert.All(Parts, part =>
        {
            var fields = AnswerModel.FieldsOf(part.Kind).Where(field => !field.IsDerived).Select(field => PropertyName(field.Name));
            var answers = part.Type.GetProperties().Select(property => property.Name).Where(name => name != nameof(PersonAnswers.Health));
            if (part.Type.GetProperty(nameof(PersonAnswers.Health)) is not null)
            {
                answers = answers.Concat(typeof(HealthAnswers).GetProperties().Select(property => property.Name));
            }

            Assert.Equal(answers.Order(StringComparer.Ordinal), fields.Order(StringComparer.Ordinal));
        });
    }

    /// <summary>Ein Feld schreibt genau seine Antwort und liest sie zurück; die übrigen Felder seines Teils bleiben «nicht gefragt».</summary>
    [Theory]
    [MemberData(nameof(WritablePaths))]
    public void Field_writes_only_its_own_answer(string path)
    {
        var field = AnswerModel.Find(path)!;
        var value = Sample(field);

        var entity = field.Write(AnswerModel.Create(field.Owner), value);

        Assert.Equal(value, field.Read(entity, 2026));
        Assert.Equal(AnswerState.Answered, StateOf(entity, field));
        Assert.All(
            AnswerModel.FieldsOf(field.Owner).Where(other => other != field && IsWritable(other)),
            other => Assert.Equal(FieldValue.NotAsked, other.Read(entity, 2026)));
        Assert.Equal(FieldValue.Unknown, field.Read(field.Write(entity, FieldValue.Unknown), 2026));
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
        Assert.Equal(AnswerNames.MaritalStatus.Names, AnswerModel.Find("supported_person.marital_status")!.Values);
        Assert.Equal(AnswerNames.Employment.Names, AnswerModel.Find("person.employment")!.Values);
        Assert.Equal(AnswerNames.Commute.Names, AnswerModel.Find("person.commute")!.Values);
        Assert.Equal(AnswerNames.Education.Names, AnswerModel.Find("child.education")!.Values);
        Assert.All(AnswerModel.Fields.Where(field => field.Kind is not (FieldKind.Choice or FieldKind.MultiChoice)), field => Assert.Empty(field.Values));
    }

    /// <summary>Eine Auswahl hat mindestens zwei Werte in snake_case, ohne Wiederholungen; «weiss nicht» ist kein Wert.</summary>
    [Fact]
    public void Choice_values_are_snake_case_and_unique()
    {
        Assert.All(AnswerModel.Fields.Where(field => field.Kind is FieldKind.Choice or FieldKind.MultiChoice), field =>
        {
            Assert.True(field.Values.Count >= 2, field.Path);
            Assert.Equal(field.Values.Count, field.Values.Distinct(StringComparer.Ordinal).Count());
            Assert.All(field.Values, value => Assert.Matches("^[a-z]+(_[a-z0-9]+)*$", value));
            Assert.DoesNotContain(ProfileJson.UnknownValue, field.Values);
        });
    }

    /// <summary>
    /// Beträge in CHF, Jahre als Kalenderjahr; ohne Einheit nur Zahlen, die sich mit keinem Parameter vergleichen lassen
    /// (Entscheidungsprotokoll vom 2026-12-12).
    /// </summary>
    [Fact]
    public void Numbers_carry_a_unit()
    {
        Assert.Equal(Unit.CalendarYear, AnswerModel.Find("child.birth_year")!.Unit);
        Assert.Equal(Unit.Years, AnswerModel.Find("child.age")!.Unit);
        Assert.Equal(Unit.MinutesPerDay, AnswerModel.Find("person.care_minutes")!.Unit);
        Assert.All(AnswerModel.Fields.Where(field => field.Kind == FieldKind.Amount), field => Assert.Equal(Unit.Chf, field.Unit));
        Assert.All(AnswerModel.Fields.Where(field => !field.IsNumeric), field => Assert.Null(field.Unit));
        Assert.Equal(
            ["person.vehicle_distance", "child.birth_month", "child.holiday_care_weeks"],
            AnswerModel.Fields.Where(field => field.IsNumeric && field.Unit is null).Select(field => field.Path));
    }

    /// <summary>
    /// Grenzen nur bei Zahlen: Beträge ab 0, ausser beim Einkommen aus selbständiger Erwerbstätigkeit (Verlust); Jahre als
    /// ganze Zahl ab 1900 (Entscheidungsprotokoll vom 2026-12-12).
    /// </summary>
    [Fact]
    public void Numbers_have_limits()
    {
        Assert.All(AnswerModel.Fields, field =>
        {
            var limits = field.Limits;
            if (!field.IsNumeric || field.IsDerived)
            {
                Assert.Equal(default, limits);
                return;
            }

            if (limits is { Minimum: { } minimum, Maximum: { } maximum })
            {
                Assert.True(minimum < maximum, field.Path);
            }

            if (field.Kind == FieldKind.Amount)
            {
                Assert.Equal(new NumberLimits(Minimum: field.Path == "person.self_employment_income" ? null : 0), limits);
            }

            if (field.Kind == FieldKind.Year)
            {
                Assert.Equal(new NumberLimits(1900, null, Integer: true), limits);
            }
        });
        Assert.Equal(new NumberLimits(1, 12, Integer: true), AnswerModel.Find("child.birth_month")!.Limits);
        Assert.Equal(new NumberLimits(0, 366, Integer: true), AnswerModel.Find("person.workdays")!.Limits);
        Assert.Equal(new NumberLimits(0, 100), AnswerModel.Find("child.residual_vision")!.Limits);
    }

    [Theory]
    [InlineData("household.net_income_be", -1)]
    [InlineData("person.net_wage", -0.05)]
    [InlineData("person.workdays", 367)]
    [InlineData("person.workdays", 200.5)]
    [InlineData("person.public_transport_extra_time", 24.5)]
    [InlineData("person.care_minutes", 1441)]
    [InlineData("child.birth_year", 1899)]
    [InlineData("child.birth_month", 0)]
    [InlineData("child.birth_month", 13)]
    [InlineData("child.residual_vision", 100.5)]
    [InlineData("supported_person.children_count", -1)]
    public void Values_outside_the_limits_are_rejected(string path, double value)
    {
        var field = AnswerModel.Find(path)!;

        var error = Assert.Throws<ArgumentException>(() => field.Write(AnswerModel.Create(field.Owner), FieldValue.Number((decimal)value)));

        Assert.StartsWith($"{path} erwartet ", error.Message, StringComparison.Ordinal);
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
        var supported = (SupportedPersonAnswers)AnswerModel.Find("supported_person.support")!.Write(new SupportedPersonAnswers(), FieldValue.Number(12000));

        Assert.Equal(Answer.Of(MaritalStatus.Married), profile.MaritalStatus);
        Assert.Equal(Answer.Of(Employment.EmployedMain | Employment.Retired), person.Employment);
        Assert.Equal(Answer.Of(2015), child.BirthYear);
        Assert.Equal(Answer.Of(12000m), supported.Support);
    }

    /// <summary>
    /// Die Erwerbssituation hat immer mindestens einen Wert, weil eine ihrer Antworten zutrifft (Entscheidungsprotokoll vom
    /// 2026-12-14, Task 3.2); die übrigen Mehrfachauswahlen dürfen leer sein («nichts davon»).
    /// </summary>
    [Fact]
    public void Employment_needs_at_least_one_value()
    {
        var employment = AnswerModel.Find("person.employment")!;

        Assert.Equal(1, employment.MinValues);
        Assert.All(
            AnswerModel.Fields.Where(field => field.Kind == FieldKind.MultiChoice && field != employment),
            field => Assert.Equal(0, field.MinValues));
        Assert.All(AnswerModel.Fields.Where(field => field.Kind != FieldKind.MultiChoice), field => Assert.Equal(0, field.MinValues));
        var error = Assert.Throws<ArgumentException>(() => employment.Write(new PersonAnswers(), FieldValue.MultiChoice([])));
        Assert.Contains("person.employment braucht mindestens 1 Wert", error.Message, StringComparison.Ordinal);
    }

    /// <summary>Die Gesundheit liegt bei Person und Kind im Teil <see cref="HealthAnswers"/>; die übrigen Antworten bleiben.</summary>
    [Fact]
    public void Health_fields_write_the_health_part()
    {
        var person = new PersonAnswers { BirthYear = Answer.Of(1950) };

        var written = (PersonAnswers)AnswerModel.Find("person.helplessness_allowance")!.Write(person, FieldValue.Choice("medium"));

        Assert.Equal(Answer.Of(HelplessnessAllowance.Medium), written.Health.HelplessnessAllowance);
        Assert.Equal(Answer.Of(1950), written.BirthYear);
        Assert.Equal(new HealthAnswers(), person.Health);
    }

    /// <summary>Person und Kind haben dieselben Felder zur Gesundheit, mit gleicher Art, Einheit, Grenzen, Werten und Beschreibung.</summary>
    [Fact]
    public void Health_fields_are_the_same_for_persons_and_children()
    {
        var health = typeof(HealthAnswers).GetProperties().Select(property => property.Name).ToHashSet(StringComparer.Ordinal);

        string[] Describe(ScopeKind kind) =>
        [
            .. AnswerModel.FieldsOf(kind)
                .Where(field => health.Contains(PropertyName(field.Name)))
                .Select(field => $"{field.Name}|{field.Kind}|{field.Unit}|{field.Limits}|{string.Join(",", field.Values)}|{field.Description}"),
        ];

        Assert.Equal(health.Count, Describe(ScopeKind.Person).Length);
        Assert.Equal(Describe(ScopeKind.Person), Describe(ScopeKind.Child));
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

    /// <summary>
    /// person.age wie child.age; person.years_since_reference_age = Steuerjahr minus Jahr des AHV-Referenzalters, 0 im Jahr,
    /// in dem die Person es erreicht, negativ davor (Entscheidungsprotokoll vom 2026-12-12).
    /// </summary>
    [Fact]
    public void Person_ages_are_derived()
    {
        var age = AnswerModel.Find("person.age")!;
        var sinceReference = AnswerModel.Find("person.years_since_reference_age")!;
        var person = new PersonAnswers { BirthYear = Answer.Of(1961), ReferenceAgeYear = Answer.Of(2026) };

        Assert.Equal(["person.birth_year"], age.DependsOn);
        Assert.Equal(["person.reference_age_year"], sinceReference.DependsOn);
        Assert.Equal((Unit.Years, Unit.Years), (age.Unit, sinceReference.Unit));
        Assert.Equal(FieldValue.Number(65), age.Read(person, 2026));
        Assert.Equal(FieldValue.Number(-1), sinceReference.Read(person, 2025));
        Assert.Equal(FieldValue.Number(0), sinceReference.Read(person, 2026));
        Assert.Equal(FieldValue.Number(1), sinceReference.Read(person, 2027));
        Assert.Equal(FieldValue.Unknown, sinceReference.Read(person with { ReferenceAgeYear = Answer<int>.Unknown }, 2026));
        Assert.Equal(FieldValue.NotAsked, age.Read(new PersonAnswers(), 2026));
        Assert.Throws<InvalidOperationException>(() => sinceReference.Write(person, FieldValue.Number(0)));
    }

    /// <summary>Berechnete Felder hängen nur von Antworten desselben Teils ab, die ein Profil setzen kann.</summary>
    [Fact]
    public void Derived_fields_depend_on_answers_of_their_part()
    {
        Assert.Equal(["person.age", "person.years_since_reference_age", "child.age"], AnswerModel.Fields.Where(field => field.IsDerived).Select(field => field.Path));
        Assert.All(AnswerModel.Fields.Where(field => field.IsDerived), field =>
        {
            Assert.NotEmpty(field.DependsOn);
            Assert.All(field.DependsOn, path =>
            {
                var source = AnswerModel.Find(path);
                Assert.NotNull(source);
                Assert.Equal(field.Owner, source.Owner);
                Assert.True(IsWritable(source), path);
            });
        });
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

    private static bool IsWritable(FieldDefinition field) => !field.IsDerived && field.Kind != FieldKind.List;

    /// <summary>Ein gültiger Wert, der sich vom Standard unterscheidet.</summary>
    private static FieldValue Sample(FieldDefinition field) => field.Kind switch
    {
        FieldKind.YesNo => FieldValue.YesNo(true),
        FieldKind.Choice => FieldValue.Choice(field.Values[^1]),
        FieldKind.MultiChoice => FieldValue.MultiChoice([field.Values[0], field.Values[^1]]),
        _ => FieldValue.Number(field.Limits.Maximum ?? ((field.Limits.Minimum ?? 0) + 7)),
    };

    /// <summary>Zustand der Antwort hinter einem Feld, über den Namen der Eigenschaft; bei der Gesundheit im Teil Health.</summary>
    private static AnswerState StateOf(object entity, FieldDefinition field)
    {
        var name = PropertyName(field.Name);
        var owner = entity.GetType().GetProperty(name) is null
            ? entity.GetType().GetProperty(nameof(PersonAnswers.Health))!.GetValue(entity)!
            : entity;
        var answer = owner.GetType().GetProperty(name)!.GetValue(owner)!;
        return (AnswerState)answer.GetType().GetProperty(nameof(Answer<int>.State), BindingFlags.Public | BindingFlags.Instance)!.GetValue(answer)!;
    }

    /// <summary>Name der Eigenschaft zu einem Feld: der Pfad ohne Teil in PascalCase, z. B. pillar_3a_amount → Pillar3aAmount.</summary>
    private static string PropertyName(string name) =>
        string.Concat(name.Split('_').Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}
