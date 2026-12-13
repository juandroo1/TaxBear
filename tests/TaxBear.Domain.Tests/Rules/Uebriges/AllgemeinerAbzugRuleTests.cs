using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Uebriges;

/// <summary>
/// Allgemeiner Abzug mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): 4000, nur beim Kanton; Steuerjahr 2026.
/// </summary>
public sealed class AllgemeinerAbzugRuleTests
{
    private const string Granted = "be income household automatic 4000/4000 | ch income household not_offered";

    private readonly RuleHarness harness = new("allgemeiner-abzug");

    [Fact]
    public void The_canton_grants_it_to_everyone()
    {
        Assert.Equal(Granted, harness.All(new TaxpayerProfile()));
        Assert.Equal(Granted, harness.All(new TaxpayerProfile { MaritalStatus = Answer.Of(MaritalStatus.Married) }));
        Assert.Equal(Granted, harness.All(new TaxpayerProfile { MaritalStatus = Answer<MaritalStatus>.Unknown }));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(new TaxpayerProfile(), JurisdictionId.Be, Scope.Household)));
    }

    [Fact]
    public void The_line_names_the_amount()
    {
        Assert.Equal(
            ["be:allgemeiner_abzug.betrag"],
            harness.Line(new TaxpayerProfile(), JurisdictionId.Be, Scope.Household).UsedParameters.Select(reference => reference.ToString()));
    }

    [Fact]
    public void Without_parameter_value_there_is_no_amount()
    {
        var withoutAmount = new RuleHarness("allgemeiner-abzug", new Dictionary<string, decimal?> { ["be:allgemeiner_abzug.betrag"] = null });

        Assert.Equal("be income household automatic -/- | ch income household not_offered", withoutAmount.All(new TaxpayerProfile()));
    }
}
