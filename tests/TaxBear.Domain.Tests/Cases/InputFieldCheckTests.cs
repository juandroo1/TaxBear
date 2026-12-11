using TaxBear.Domain.Answers;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Jede Regel liest nur ihre InputFields (Entscheidungsprotokoll vom 2026-12-11).</summary>
public sealed class InputFieldCheckTests : IDisposable
{
    private static readonly TaxpayerProfile Profile = new()
    {
        ResidentInBern = Answer.Of(true),
        MaritalStatus = Answer.Of(MaritalStatus.Married),
        Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }, new PersonAnswers { Employment = Answer<Employment>.Unknown }],
        Children = [new ChildAnswers { BirthYear = Answer.Of(2090) }, new ChildAnswers { BirthYear = Answer<int>.Unknown }],
        SupportedPersons = [new SupportedPersonAnswers()],
    };

    private readonly CaseWorkspace workspace = CaseWorkspace.Create();

    public void Dispose() => workspace.Dispose();

    [Fact]
    public void Reduced_profile_keeps_only_the_input_fields()
    {
        var reduced = InputFieldCheck.Reduce(Profile, ["household.marital_status"]);

        Assert.Equal(Answer.Of(MaritalStatus.Married), reduced.MaritalStatus);
        Assert.True(reduced.ResidentInBern.IsNotAsked);
        Assert.Empty(reduced.Persons);
        Assert.Empty(reduced.Children);
        Assert.Empty(reduced.SupportedPersons);
    }

    /// <summary>Wer ein Feld der Einträge liest, bekommt die Liste; nicht gelesene Felder der Einträge sind «nicht gefragt».</summary>
    [Fact]
    public void Lists_stay_when_a_field_of_their_items_is_read()
    {
        var reduced = InputFieldCheck.Reduce(Profile, ["person.employment", "household.supported_persons"]);

        Assert.Equal([Answer.Of(Employment.EmployedMain), Answer<Employment>.Unknown], reduced.Persons.Select(person => person.Employment));
        Assert.Single(reduced.SupportedPersons);
        Assert.Empty(reduced.Children);
        Assert.True(reduced.MaritalStatus.IsNotAsked);
    }

    /// <summary>child.age entsteht aus child.birth_year; wer das Alter liest, braucht den Jahrgang.</summary>
    [Fact]
    public void Derived_field_brings_its_sources()
    {
        var reduced = InputFieldCheck.Reduce(Profile, ["child.age"]);

        Assert.Equal([Answer.Of(2090), Answer<int>.Unknown], reduced.Children.Select(child => child.BirthYear));
        Assert.Equal(Answer.Of(9), reduced.Children[0].AgeIn(2099));
    }

    [Fact]
    public void Rule_that_reads_only_its_input_fields_passes()
    {
        Assert.Empty(InputFieldCheck.Check(new TestRule(), [("profil", Profile)], workspace.Parameters()));
    }

    [Fact]
    public void Rule_that_reads_another_field_is_reported()
    {
        var testRule = new TestRule();
        var rule = new DelegateRule(
            testRule.Id,
            testRule.InputFields,
            testRule.Parameters,
            (profile, parameters) => profile.MaritalStatus == Answer.Of(MaritalStatus.Married)
                ? new RuleEvaluation(testRule.Id, [], [])
                : testRule.Evaluate(profile, parameters));

        var failure = Assert.Single(InputFieldCheck.Check(rule, [("profil", Profile)], workspace.Parameters()));

        Assert.StartsWith("profil, testabzug: Die Regel liest Felder ausserhalb von InputFields. Mit allen Antworten: testabzug {  }. Nur mit InputFields: testabzug { be income person:1: likely, Höchstbetrag 1000;", failure, StringComparison.Ordinal);
    }

    /// <summary>Wer die Einträge einer Liste durchgeht, nennt die Liste oder ein Feld ihrer Einträge.</summary>
    [Fact]
    public void Rule_that_goes_through_a_list_must_declare_it()
    {
        var testRule = new TestRule();
        var throughItems = new DelegateRule(testRule.Id, ["person.employment"], testRule.Parameters, testRule.Evaluate);
        var undeclared = new DelegateRule(testRule.Id, [], testRule.Parameters, testRule.Evaluate);

        Assert.Empty(InputFieldCheck.Check(throughItems, [("profil", Profile)], workspace.Parameters()));
        Assert.Single(InputFieldCheck.Check(undeclared, [("profil", Profile)], workspace.Parameters()));
    }
}
