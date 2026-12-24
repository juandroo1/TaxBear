using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Uebriges;

/// <summary>
/// Allgemeiner Abzug ab 2027 mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): 4000 vom Einkommen und 8000 vom
/// Vermögen, dort nicht für Ehepaare (Entscheidungsprotokoll vom 2026-12-23, Task 2.12).
/// </summary>
public sealed class AllgemeinerAbzugRule2027Tests
{
    private readonly RuleHarness harness = new("allgemeiner-abzug", year: 2027);

    [Theory]
    [InlineData(MaritalStatus.Single)]
    [InlineData(MaritalStatus.Divorced)]
    [InlineData(MaritalStatus.Widowed)]
    public void Persons_taxed_alone_also_get_it_from_their_wealth(MaritalStatus status)
    {
        Assert.Equal(
            "be income household automatic 4000/4000 | be wealth household automatic 8000/8000 | ch income household not_offered",
            harness.All(new TaxpayerProfile { MaritalStatus = Answer.Of(status) }));
    }

    [Fact]
    public void Couples_have_the_deduction_for_married_persons_instead()
    {
        Assert.Equal(
            "be income household automatic 4000/4000 | be wealth household not_applicable | ch income household not_offered",
            harness.All(new TaxpayerProfile { MaritalStatus = Answer.Of(MaritalStatus.Married) }));
    }

    [Fact]
    public void An_unknown_marital_status_leaves_the_wealth_open()
    {
        Assert.Equal(
            "be income household automatic 4000/4000 | be wealth household needs_check 8000/- [household.marital_status] | ch income household not_offered",
            harness.All(new TaxpayerProfile { MaritalStatus = Answer<MaritalStatus>.Unknown }));
    }

    [Fact]
    public void Each_line_names_its_own_amount()
    {
        var profile = new TaxpayerProfile { MaritalStatus = Answer.Of(MaritalStatus.Single) };

        Assert.Equal(["be:allgemeiner_abzug.betrag"], Used(TaxKind.Income));
        Assert.Equal(["be:allgemeiner_abzug.vermoegen"], Used(TaxKind.Wealth));

        IEnumerable<string> Used(TaxKind kind) =>
            harness.Line(profile, JurisdictionId.Be, Scope.Household, kind).UsedParameters.Select(reference => reference.ToString());
    }
}
