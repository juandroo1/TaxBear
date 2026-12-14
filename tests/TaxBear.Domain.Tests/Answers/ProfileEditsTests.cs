using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Tests.Answers;

/// <summary>Antworten lesen und setzen, ohne das Profil zu verändern (Task 3.2).</summary>
public sealed class ProfileEditsTests
{
    private static readonly FieldDefinition MaritalStatusField = AnswerModel.Find("household.marital_status")!;
    private static readonly FieldDefinition NetWage = AnswerModel.Find("person.net_wage")!;
    private static readonly FieldDefinition ChildBirthYear = AnswerModel.Find("child.birth_year")!;
    private static readonly FieldDefinition ChildAge = AnswerModel.Find("child.age")!;

    [Fact]
    public void Answers_of_the_household_and_of_entries_are_read()
    {
        var profile = new TaxpayerProfile
        {
            MaritalStatus = Answer.Of(MaritalStatus.Single),
            Persons = [new PersonAnswers { NetWage = Answer.Of(80000m) }],
            Children = [new ChildAnswers { BirthYear = Answer.Of(2015) }],
        };

        Assert.Equal(FieldValue.Choice("single"), ProfileEdits.Get(profile, Scope.Household, MaritalStatusField, 2026));
        Assert.Equal(FieldValue.Number(80000), ProfileEdits.Get(profile, Scope.Of(ScopeKind.Person, 1), NetWage, 2026));
        Assert.Equal(FieldValue.Number(11), ProfileEdits.Get(profile, Scope.Of(ScopeKind.Child, 1), ChildAge, 2026));
        Assert.Equal(FieldValue.NotAsked, ProfileEdits.Get(profile, Scope.Of(ScopeKind.Person, 2), NetWage, 2026));
        Assert.Equal(FieldValue.NotAsked, ProfileEdits.Get(profile, Scope.Of(ScopeKind.Child, 2), ChildBirthYear, 2026));
    }

    [Fact]
    public void Setting_an_answer_returns_a_new_profile()
    {
        var profile = new TaxpayerProfile { Persons = [new PersonAnswers()] };

        var married = ProfileEdits.Set(profile, Scope.Household, MaritalStatusField, FieldValue.Choice("married"));
        var wage = ProfileEdits.Set(married, Scope.Of(ScopeKind.Person, 1), NetWage, FieldValue.Unknown);

        Assert.Equal(Answer<MaritalStatus>.NotAsked, profile.MaritalStatus);
        Assert.Equal(Answer.Of(MaritalStatus.Married), wage.MaritalStatus);
        Assert.Equal(Answer<decimal>.NotAsked, married.Persons[0].NetWage);
        Assert.Equal(Answer<decimal>.Unknown, wage.Persons[0].NetWage);
    }

    /// <summary>Fehlt der Eintrag, kommen leere Einträge dazu, bis es ihn gibt; die übrigen Einträge bleiben, wie sie sind.</summary>
    [Fact]
    public void Setting_an_answer_of_a_missing_entry_adds_empty_entries()
    {
        var first = new ChildAnswers { BirthYear = Answer.Of(2010) };
        var profile = new TaxpayerProfile { Persons = [new PersonAnswers()], Children = [first] };

        var changed = ProfileEdits.Set(profile, Scope.Of(ScopeKind.Child, 3), ChildBirthYear, FieldValue.Number(2020));

        Assert.Single(profile.Children);
        Assert.Equal(3, changed.Children.Count);
        Assert.Same(first, changed.Children[0]);
        Assert.Equal(new ChildAnswers(), changed.Children[1]);
        Assert.Equal(Answer.Of(2020), changed.Children[2].BirthYear);
    }

    [Fact]
    public void Resizing_keeps_the_answers_of_remaining_entries()
    {
        var first = new ChildAnswers { BirthYear = Answer.Of(2010) };
        var profile = new TaxpayerProfile { Children = [first, new ChildAnswers { BirthYear = Answer.Of(2012) }] };

        var shorter = ProfileEdits.Resize(profile, ScopeKind.Child, 1);
        var longer = ProfileEdits.Resize(shorter, ScopeKind.Child, 3);

        Assert.Equal([first], shorter.Children);
        Assert.Equal([first, new ChildAnswers(), new ChildAnswers()], longer.Children);
        Assert.Same(profile, ProfileEdits.Resize(profile, ScopeKind.Child, 2));
        Assert.Empty(ProfileEdits.Resize(profile, ScopeKind.SupportedPerson, 0).SupportedPersons);
    }

    [Fact]
    public void Field_and_scope_must_match()
    {
        var profile = new TaxpayerProfile { Persons = [new PersonAnswers()] };

        Assert.Throws<ArgumentException>(() => ProfileEdits.Set(profile, Scope.Household, NetWage, FieldValue.Number(1)));
        Assert.Throws<ArgumentException>(() => ProfileEdits.Get(profile, Scope.Of(ScopeKind.Child, 1), NetWage, 2026));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProfileEdits.Resize(profile, ScopeKind.Household, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProfileEdits.Resize(profile, ScopeKind.Child, -1));
    }
}
