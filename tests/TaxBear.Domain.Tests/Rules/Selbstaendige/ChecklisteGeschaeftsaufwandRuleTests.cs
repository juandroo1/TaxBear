using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Selbstaendige;

/// <summary>
/// Checkliste Geschäftsaufwand: ohne Beträge; bei einer Personengesellschaft oder in der Land- und Forstwirtschaft nur ein
/// Hinweis als «Bitte prüfen». Die vier Parameter der Checkliste nennen nur die Texte.
/// </summary>
public sealed class ChecklisteGeschaeftsaufwandRuleTests
{
    /// <summary>Selbständig im Haupterwerb mit einem Einzelunternehmen, nicht in der Land- und Forstwirtschaft.</summary>
    private static readonly PersonAnswers Owner = new()
    {
        Employment = Answer.Of(Employment.SelfEmployedMain),
        SelfEmploymentForm = Answer.Of(SelfEmploymentForm.SoleProprietorship),
        Agriculture = Answer.Of(false),
    };

    private const string NotApplicable = "be not_applicable | ch not_applicable";

    private readonly RuleHarness harness = new("checkliste-geschaeftsaufwand");

    [Fact]
    public void A_sole_proprietorship_gets_the_checklist_without_amounts()
    {
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Owner));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(Owner, JurisdictionId.Be)));
        Assert.Empty(harness.Line(Owner, JurisdictionId.Be).UsedParameters);
        Assert.Empty(harness.Line(Owner, JurisdictionId.Ch).UsedParameters);

        // Auch im Nebenerwerb und neben einer Anstellung.
        Assert.Equal(
            "be likely -/- | ch likely -/-",
            harness.Both(Owner with { Employment = Answer.Of(Employment.EmployedMain | Employment.SelfEmployedSide) }));
    }

    /// <summary>«Nicht gefragt» ist nein, wie bei allen Regeln: ohne Angabe zur Form ein Einzelunternehmen.</summary>
    [Fact]
    public void Questions_not_asked_count_as_no()
    {
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Owner with { SelfEmploymentForm = Answer<SelfEmploymentForm>.NotAsked }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Owner with { Agriculture = Answer<bool>.NotAsked }));
        Assert.Equal(NotApplicable, harness.Both(Owner with { Employment = Answer<Employment>.NotAsked }));
    }

    /// <summary>Statt der Posten nur ein Hinweis (Entscheidungsprotokoll vom 2026-12-11 und vom 2026-12-13, Task 2.10).</summary>
    [Fact]
    public void Partnerships_and_agriculture_get_only_a_hint()
    {
        var partner = Owner with { SelfEmploymentForm = Answer.Of(SelfEmploymentForm.Partnership) };
        var farmer = Owner with { Agriculture = Answer.Of(true) };

        Assert.Equal(
            "be needs_check -/- {hinweis_personengesellschaft} | ch needs_check -/- {hinweis_personengesellschaft}",
            harness.Both(partner));
        Assert.Equal(
            "be needs_check -/- {hinweis_land_forstwirtschaft} | ch needs_check -/- {hinweis_land_forstwirtschaft}",
            harness.Both(farmer));
        Assert.Equal(
            "be needs_check -/- {hinweis_personengesellschaft, hinweis_land_forstwirtschaft} | "
            + "ch needs_check -/- {hinweis_personengesellschaft, hinweis_land_forstwirtschaft}",
            harness.Both(partner with { Agriculture = Answer.Of(true) }));

        // Offene Antworten kommen dazu.
        Assert.Equal(
            "be needs_check -/- [person.agriculture] {hinweis_personengesellschaft} | "
            + "ch needs_check -/- [person.agriculture] {hinweis_personengesellschaft}",
            harness.Both(partner with { Agriculture = Answer<bool>.Unknown }));
        Assert.Equal(
            "be needs_check -/- [person.employment] {hinweis_land_forstwirtschaft} | "
            + "ch needs_check -/- [person.employment] {hinweis_land_forstwirtschaft}",
            harness.Both(farmer with { Employment = Answer<Employment>.Unknown }));
    }

    [Fact]
    public void Without_self_employment_there_is_no_checklist()
    {
        Assert.Equal(NotApplicable, harness.Both(Owner with { Employment = Answer.Of(Employment.EmployedMain) }));
        Assert.Equal(NotApplicable, harness.Both(Owner with { Employment = Answer.Of(Employment.NotEmployed | Employment.Retired) }));
        Assert.Equal(NotApplicable, harness.Both(new PersonAnswers()));

        // Angaben zur Tätigkeit spielen dann keine Rolle.
        Assert.Equal(
            NotApplicable,
            harness.Both(new PersonAnswers
            {
                Employment = Answer.Of(Employment.EmployedMain),
                SelfEmploymentForm = Answer.Of(SelfEmploymentForm.Partnership),
                Agriculture = Answer<bool>.Unknown,
            }));
    }

    [Fact]
    public void Unknown_answers_need_a_check()
    {
        Assert.Equal(
            "be needs_check -/- [person.employment] | ch needs_check -/- [person.employment]",
            harness.Both(Owner with { Employment = Answer<Employment>.Unknown }));
        Assert.Equal(
            "be needs_check -/- [person.self_employment_form] | ch needs_check -/- [person.self_employment_form]",
            harness.Both(Owner with { SelfEmploymentForm = Answer<SelfEmploymentForm>.Unknown }));
        Assert.Equal(
            "be needs_check -/- [person.agriculture] | ch needs_check -/- [person.agriculture]",
            harness.Both(Owner with { Agriculture = Answer<bool>.Unknown }));
        Assert.Equal(
            "be needs_check -/- [person.employment, person.self_employment_form, person.agriculture] | "
            + "ch needs_check -/- [person.employment, person.self_employment_form, person.agriculture]",
            harness.Both(new PersonAnswers
            {
                Employment = Answer<Employment>.Unknown,
                SelfEmploymentForm = Answer<SelfEmploymentForm>.Unknown,
                Agriculture = Answer<bool>.Unknown,
            }));
    }

    [Fact]
    public void Each_person_has_a_line_at_the_canton_and_at_the_federal_level()
    {
        Assert.Equal(
            "be income person:1 likely -/- | be income person:2 not_applicable | "
            + "ch income person:1 likely -/- | ch income person:2 not_applicable",
            harness.All(RuleHarness.Couple(Owner, new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) })));
        Assert.Equal(
            "be income person:1 likely -/- | be income person:2 needs_check -/- {hinweis_personengesellschaft} | "
            + "ch income person:1 likely -/- | ch income person:2 needs_check -/- {hinweis_personengesellschaft}",
            harness.All(RuleHarness.Couple(Owner, Owner with { SelfEmploymentForm = Answer.Of(SelfEmploymentForm.Partnership) })));
    }
}
