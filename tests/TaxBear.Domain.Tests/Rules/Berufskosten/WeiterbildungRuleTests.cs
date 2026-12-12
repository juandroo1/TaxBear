using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>
/// Berufsorientierte Aus- und Weiterbildung mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Höchstbetrag 10000
/// beim Kanton, 11000 beim Bund, Mindestalter 22; Steuerjahr 2026.
/// </summary>
public sealed class WeiterbildungRuleTests
{
    /// <summary>Kosten 4000, mit erstem Abschluss auf Sekundarstufe II.</summary>
    private static readonly PersonAnswers Learner = new()
    {
        FurtherEducation = Answer.Of(true),
        FurtherEducationAmount = Answer.Of(4000m),
        UpperSecondaryDegree = Answer.Of(true),
    };

    private readonly RuleHarness harness = new("weiterbildung");

    [Fact]
    public void Costs_count_up_to_the_maximum()
    {
        Assert.Equal("be likely 10000/4000 | ch likely 11000/4000", harness.Both(Learner));
        Assert.Equal("be likely 10000/10000 | ch likely 11000/11000", harness.Both(Learner with { FurtherEducationAmount = Answer.Of(12000m) }));
        Assert.Equal("be likely 10000/- | ch likely 11000/-", harness.Both(Learner with { FurtherEducationAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(Learner, JurisdictionId.Be)));
    }

    /// <summary>Der Abzug setzt keine Erwerbstätigkeit voraus.</summary>
    [Fact]
    public void Employment_does_not_matter()
    {
        Assert.Equal("be likely 10000/4000 | ch likely 11000/4000", harness.Both(Learner with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal("be likely 10000/4000 | ch likely 11000/4000", harness.Both(Learner with { SpouseBusiness = Answer.Of(true) }));
    }

    [Fact]
    public void Further_education_decides_whether_the_deduction_applies()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Learner with { FurtherEducation = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Learner with { FurtherEducation = Answer<bool>.NotAsked }));
        Assert.Equal(
            "be needs_check 10000/- [person.further_education] | ch needs_check 11000/- [person.further_education]",
            harness.Both(Learner with { FurtherEducation = Answer<bool>.Unknown }));
    }

    /// <summary>Ohne Abschluss zählt das Alter: vollendet vor dem Steuerjahr; erreicht im Steuerjahr «Bitte prüfen».</summary>
    [Theory]
    [InlineData(2003, "be likely 10000/4000 | ch likely 11000/4000")]
    [InlineData(2004, "be needs_check 10000/- {bitte_pruefen_mindestalter} | ch needs_check 11000/- {bitte_pruefen_mindestalter}")]
    [InlineData(2005, "be not_applicable | ch not_applicable")]
    public void Without_degree_the_age_decides(int birthYear, string expected)
    {
        Assert.Equal(expected, harness.Both(Learner with { UpperSecondaryDegree = Answer.Of(false), BirthYear = Answer.Of(birthYear) }));
        Assert.Equal(expected, harness.Both(Learner with { UpperSecondaryDegree = Answer<bool>.NotAsked, BirthYear = Answer.Of(birthYear) }));
    }

    [Fact]
    public void Without_degree_an_unknown_or_missing_birth_year()
    {
        var noDegree = Learner with { UpperSecondaryDegree = Answer.Of(false) };

        Assert.Equal(
            "be needs_check 10000/- [person.birth_year] | ch needs_check 11000/- [person.birth_year]",
            harness.Both(noDegree with { BirthYear = Answer<int>.Unknown }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(noDegree));
    }

    [Theory]
    [InlineData(2003, "be likely 10000/4000 | ch likely 11000/4000")]
    [InlineData(2004, "be needs_check 10000/- [person.upper_secondary_degree] | ch needs_check 11000/- [person.upper_secondary_degree]")]
    [InlineData(2010, "be needs_check 10000/- [person.upper_secondary_degree] | ch needs_check 11000/- [person.upper_secondary_degree]")]
    public void Unknown_degree_is_open_unless_the_age_is_enough(int birthYear, string expected)
    {
        Assert.Equal(expected, harness.Both(Learner with { UpperSecondaryDegree = Answer<bool>.Unknown, BirthYear = Answer.Of(birthYear) }));
    }

    [Fact]
    public void Unknown_degree_and_birth_year_are_both_open()
    {
        var person = Learner with { UpperSecondaryDegree = Answer<bool>.Unknown, BirthYear = Answer<int>.Unknown };

        Assert.Equal(
            "be needs_check 10000/- [person.upper_secondary_degree, person.birth_year] | ch needs_check 11000/- [person.upper_secondary_degree, person.birth_year]",
            harness.Both(person));
    }

    /// <summary>Ohne Wert für das Mindestalter gilt die Bedingung ohne Abschluss als nicht erfüllt.</summary>
    [Fact]
    public void Missing_minimum_age_needs_a_degree()
    {
        var withoutAge = new RuleHarness("weiterbildung", new Dictionary<string, decimal?> { ["be:weiterbildung.mindestalter"] = null });

        Assert.Equal(
            "be not_applicable | ch likely 11000/4000",
            withoutAge.Both(Learner with { UpperSecondaryDegree = Answer.Of(false), BirthYear = Answer.Of(1990) }));
        Assert.Equal("be likely 10000/4000 | ch likely 11000/4000", withoutAge.Both(Learner));
    }

    /// <summary>Kanton: Haben beide Ehegatten Kosten, «Bitte prüfen» mit den Beträgen (Frage 2).</summary>
    [Fact]
    public void Couple_with_costs_on_both_sides_needs_a_check_at_the_canton()
    {
        var both = RuleHarness.Couple(Learner, Learner with { FurtherEducationAmount = Answer.Of(2000m) });

        Assert.Equal("be needs_check 10000/4000 {bitte_pruefen_beide_ehegatten} | ch likely 11000/4000", harness.Both(both, person: 1));
        Assert.Equal("be needs_check 10000/2000 {bitte_pruefen_beide_ehegatten} | ch likely 11000/2000", harness.Both(both, person: 2));

        var one = RuleHarness.Couple(Learner, Learner with { FurtherEducation = Answer.Of(false) });
        Assert.Equal("be likely 10000/4000 | ch likely 11000/4000", harness.Both(one, person: 1));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(one, person: 2));

        var open = RuleHarness.Couple(Learner, Learner with { UpperSecondaryDegree = Answer.Of(false), BirthYear = Answer<int>.Unknown });
        Assert.Equal(
            "be needs_check 10000/- [person.birth_year] {bitte_pruefen_beide_ehegatten} | ch needs_check 11000/- [person.birth_year]",
            harness.Both(open, person: 2));
    }
}
