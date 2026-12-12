using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>
/// Übrige Berufskosten mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Pauschale beim Kanton 2 Prozent, mindestens
/// 1000, höchstens 3000; beim Bund 4 Prozent, mindestens 1500, höchstens 3500.
/// </summary>
public sealed class UebrigeBerufskostenRuleTests
{
    private static readonly PersonAnswers Employee = new()
    {
        Employment = Answer.Of(Employment.EmployedMain),
        NetWage = Answer.Of(80000m),
    };

    private readonly RuleHarness harness = new("uebrige-berufskosten");

    [Fact]
    public void Flat_rate_is_a_percentage_of_the_net_wage()
    {
        Assert.Equal("be likely 1600/1600 | ch likely 3200/3200", harness.Both(Employee));
        Assert.Equal(
            "pauschale: prozent=2 nettolohn=80000 minimum=1000 maximum=3000 pauschale=1600",
            RuleHarness.Calculation(harness.Line(Employee, JurisdictionId.Be)));
    }

    [Theory]
    [InlineData(30000, "be likely 1000/1000 | ch likely 1500/1500")]
    [InlineData(200000, "be likely 3000/3000 | ch likely 3500/3500")]
    [InlineData(800, "be likely 800/800 | ch likely 800/800")]
    public void Flat_rate_has_a_minimum_a_maximum_and_never_exceeds_the_wage(int wage, string expected)
    {
        Assert.Equal(expected, harness.Both(Employee with { NetWage = Answer.Of((decimal)wage) }));
    }

    /// <summary>Teilzeit oder nur ein Teil des Jahres: Die Pauschale wird gekürzt, um wie viel, sagt keine Quelle.</summary>
    [Fact]
    public void Part_time_or_missing_wage_shows_only_the_method()
    {
        foreach (var person in new[]
        {
            Employee with { PartTime = Answer.Of(true) },
            Employee with { PartTime = Answer<bool>.Unknown },
            Employee with { NetWage = Answer<decimal>.NotAsked },
            Employee with { NetWage = Answer<decimal>.Unknown },
        })
        {
            Assert.Equal("be likely -/- | ch likely -/-", harness.Both(person));
            Assert.Equal("berechnungsweise: prozent=2 minimum=1000 maximum=3000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
        }

        Assert.Equal("be likely 1600/1600 | ch likely 3200/3200", harness.Both(Employee with { PartTime = Answer.Of(false) }));
    }

    [Fact]
    public void Higher_actual_costs_replace_the_flat_rate()
    {
        var person = Employee with { OtherProfessionalCosts = Answer.Of(2500m) };

        Assert.Equal("be likely -/2500 | ch likely 3200/3200", harness.Both(person));
        Assert.Equal("effektiv: kosten=2500 pauschale=1600", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
        Assert.StartsWith("pauschale:", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Ch)), StringComparison.Ordinal);
    }

    /// <summary>Mit Computerkosten rechnet TaxBear die tatsächlichen Kosten nicht aus, weil der Privatanteil offen ist.</summary>
    [Fact]
    public void Unknown_actual_costs_show_the_flat_rate_as_an_option()
    {
        foreach (var person in new[]
        {
            Employee with { OtherProfessionalCosts = Answer<decimal>.Unknown },
            Employee with { Computer = Answer.Of(true), OtherProfessionalCosts = Answer.Of(500m) },
            Employee with { Computer = Answer<bool>.Unknown },
        })
        {
            Assert.Equal("be likely -/- | ch likely -/-", harness.Both(person));
            Assert.Equal(
                "pauschale_oder_effektiv: prozent=2 nettolohn=80000 minimum=1000 maximum=3000 pauschale=1600",
                RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
        }
    }

    /// <summary>Beiträge an Berufsverbände: beim Kanton zusätzlich zur Pauschale, beim Bund Teil der tatsächlichen Kosten.</summary>
    [Fact]
    public void Association_fees_are_added_at_the_canton_and_part_of_the_costs_at_the_confederation()
    {
        var fees = Employee with { AssociationFees = Answer.Of(true), AssociationFeesAmount = Answer.Of(300m) };

        Assert.Equal("be likely -/1900 | ch likely 3200/3200", harness.Both(fees));
        Assert.Equal(
            "pauschale_und_verbandsbeitraege: prozent=2 nettolohn=80000 minimum=1000 maximum=3000 pauschale=1600 verbandsbeitraege=300 summe=1900",
            RuleHarness.Calculation(harness.Line(fees, JurisdictionId.Be)));

        var costsAndFees = fees with { OtherProfessionalCosts = Answer.Of(2500m) };
        Assert.Equal("be likely -/2800 | ch likely 3200/3200", harness.Both(costsAndFees));
        Assert.Equal(
            "effektiv_und_verbandsbeitraege: kosten=2500 pauschale=1600 verbandsbeitraege=300 summe=2800",
            RuleHarness.Calculation(harness.Line(costsAndFees, JurisdictionId.Be)));

        var lowWage = costsAndFees with { NetWage = Answer.Of(30000m), OtherProfessionalCosts = Answer.Of(1000m), AssociationFeesAmount = Answer.Of(600m) };
        Assert.Equal("be likely -/1600 | ch likely -/1600", harness.Both(lowWage));
        Assert.Equal("effektiv: kosten=1600 pauschale=1500", RuleHarness.Calculation(harness.Line(lowWage, JurisdictionId.Ch)));
    }

    [Fact]
    public void Unknown_association_fees_leave_the_amount_open()
    {
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Employee with { AssociationFees = Answer<bool>.Unknown }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Employee with { AssociationFees = Answer.Of(true) }));
        Assert.Equal("be likely 1600/1600 | ch likely 3200/3200", harness.Both(Employee with { AssociationFees = Answer.Of(false) }));
    }

    [Fact]
    public void Only_main_employment_and_spouses_with_wage()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Employee with { Employment = Answer.Of(Employment.EmployedSide) }));
        Assert.Equal(
            "be needs_check 1600/- [person.employment] | ch needs_check 3200/- [person.employment]",
            harness.Both(Employee with { Employment = Answer<Employment>.Unknown }));
        Assert.Equal(
            "be needs_check 1600/- {bitte_pruefen_mitarbeit_ehegatte} | ch needs_check 3200/- {bitte_pruefen_mitarbeit_ehegatte}",
            harness.Both(Employee with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(false) }));
    }

    [Fact]
    public void Missing_parameter_value_leaves_all_amounts_open()
    {
        var withoutPercent = new RuleHarness("uebrige-berufskosten", new Dictionary<string, decimal?> { ["be:uebrige_berufskosten.pauschale_prozent"] = null });
        var line = withoutPercent.Line(Employee, JurisdictionId.Be);

        Assert.Equal("likely -/-", RuleHarness.Describe(line));
        Assert.Equal("-", RuleHarness.Calculation(line));
    }
}
