using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>Unterhaltsbeiträge an den geschiedenen oder getrennt lebenden Ehegatten: ohne Parameter, beim Kanton und beim Bund.</summary>
public sealed class UnterhaltEhegatteRuleTests
{
    private static readonly PersonAnswers Paying = new()
    {
        SpouseMaintenance = Answer.Of(true),
        SpouseMaintenanceAmount = Answer.Of(18000m),
    };

    private readonly RuleHarness harness = new("unterhalt-ehegatte");

    [Fact]
    public void The_paid_amount_counts_without_maximum()
    {
        Assert.Equal("be likely -/18000 | ch likely -/18000", harness.Both(Paying));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Paying with { SpouseMaintenanceAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Paying with { SpouseMaintenanceAmount = Answer<decimal>.Unknown }));
        Assert.Equal("be likely -/0 | ch likely -/0", harness.Both(Paying with { SpouseMaintenanceAmount = Answer.Of(0m) }));

        var line = harness.Line(Paying, JurisdictionId.Be);
        Assert.Null(line.Calculation);
        Assert.Empty(line.UsedParameters);
    }

    [Fact]
    public void Without_payments_there_is_no_deduction()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Paying with { SpouseMaintenance = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(new PersonAnswers()));
        Assert.Equal(
            "be needs_check -/- [person.spouse_maintenance] | ch needs_check -/- [person.spouse_maintenance]",
            harness.Both(Paying with { SpouseMaintenance = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Each_person_gets_its_line_whatever_the_marital_status()
    {
        // Auch eine wieder verheiratete Person kann einem früheren Ehegatten Unterhalt zahlen.
        var profile = RuleHarness.Couple(new PersonAnswers { SpouseMaintenance = Answer.Of(false) }, Paying);

        Assert.Equal(
            "be income person:1 not_applicable | be income person:2 likely -/18000 | ch income person:1 not_applicable | ch income person:2 likely -/18000",
            harness.All(profile));

        var line = harness.Line(RuleHarness.Couple(new PersonAnswers(), Paying with { SpouseMaintenance = Answer<bool>.Unknown }), JurisdictionId.Ch, 2);
        Assert.Equal(new OpenAnswer("person.spouse_maintenance", Scope.Person(2)), Assert.Single(line.OpenAnswers));
    }
}
