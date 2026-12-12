using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>
/// Berufskosten Nebenerwerb mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): beim Kanton 10 Prozent, mindestens
/// 500, höchstens 2000; beim Bund 15 Prozent, mindestens 600, höchstens 2100.
/// </summary>
public sealed class BerufskostenNebenerwerbRuleTests
{
    private static readonly PersonAnswers SideJob = new()
    {
        Employment = Answer.Of(Employment.EmployedMain | Employment.EmployedSide),
        SideNetWage = Answer.Of(8000m),
    };

    private readonly RuleHarness harness = new("berufskosten-nebenerwerb");

    [Fact]
    public void Flat_rate_is_a_percentage_of_the_side_income()
    {
        Assert.Equal("be likely 800/800 | ch likely 1200/1200", harness.Both(SideJob));
        Assert.Equal(
            "pauschale: prozent=10 einkuenfte=8000 minimum=500 maximum=2000 pauschale=800",
            RuleHarness.Calculation(harness.Line(SideJob, JurisdictionId.Be)));
    }

    [Theory]
    [InlineData(3000, "be likely 500/500 | ch likely 600/600")]
    [InlineData(30000, "be likely 2000/2000 | ch likely 2100/2100")]
    [InlineData(400, "be likely 400/400 | ch likely 400/400")]
    public void Flat_rate_has_a_minimum_a_maximum_and_never_exceeds_the_income(int income, string expected)
    {
        Assert.Equal(expected, harness.Both(SideJob with { SideNetWage = Answer.Of((decimal)income) }));
    }

    [Theory]
    [InlineData(Employment.EmployedSide, "be likely 800/800 | ch likely 1200/1200")]
    [InlineData(Employment.EmployedMain, "be not_applicable | ch not_applicable")]
    [InlineData(Employment.SelfEmployedSide, "be not_applicable | ch not_applicable")]
    public void Only_employed_side_income_counts(Employment employment, string expected)
    {
        Assert.Equal(expected, harness.Both(SideJob with { Employment = Answer.Of(employment) }));
    }

    [Fact]
    public void Employment_not_asked_or_unknown()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(SideJob with { Employment = Answer<Employment>.NotAsked }));
        Assert.Equal(
            "be needs_check 800/- [person.employment] | ch needs_check 1200/- [person.employment]",
            harness.Both(SideJob with { Employment = Answer<Employment>.Unknown }));
    }

    [Fact]
    public void Without_income_only_the_method_is_shown()
    {
        var person = SideJob with { SideNetWage = Answer<decimal>.NotAsked };

        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(person));
        Assert.Equal("berechnungsweise: prozent=10 minimum=500 maximum=2000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    /// <summary>Ob die Pauschale bei einem Nebenerwerb während eines Teils des Jahres gekürzt wird, ist offen (Frage 29).</summary>
    [Fact]
    public void Part_time_does_not_change_the_flat_rate()
    {
        Assert.Equal("be likely 800/800 | ch likely 1200/1200", harness.Both(SideJob with { PartTime = Answer.Of(true) }));
    }

    [Fact]
    public void Spouse_business_without_wage_needs_a_check()
    {
        Assert.Equal(
            "be needs_check 800/- {bitte_pruefen_mitarbeit_ehegatte} | ch needs_check 1200/- {bitte_pruefen_mitarbeit_ehegatte}",
            harness.Both(SideJob with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(false) }));
    }
}
