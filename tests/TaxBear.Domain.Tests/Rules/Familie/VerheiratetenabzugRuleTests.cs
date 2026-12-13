using TaxBear.Domain.Answers;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Abzug für Verheiratete mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): beim Kanton 3000 vom Einkommen und
/// 20000 vom Vermögen, beim Bund 2000.
/// </summary>
public sealed class VerheiratetenabzugRuleTests
{
    private readonly RuleHarness harness = new("verheiratetenabzug");

    [Theory]
    [InlineData(LivingArrangement.WithSpouse)]
    [InlineData(LivingArrangement.SeparateHouseholds)]
    public void Married_couples_get_it_automatically(LivingArrangement living)
    {
        var profile = Profile(Answer.Of(MaritalStatus.Married)) with { LivingArrangement = Answer.Of(living) };

        Assert.Equal(
            "be income household automatic 3000/3000 | be wealth household automatic 20000/20000 | ch income household automatic 2000/2000",
            harness.All(profile));
        Assert.All(harness.Evaluate(profile).Lines, line => Assert.Null(line.Calculation));
    }

    [Theory]
    [InlineData(MaritalStatus.Single)]
    [InlineData(MaritalStatus.Separated)]
    [InlineData(MaritalStatus.Divorced)]
    [InlineData(MaritalStatus.Widowed)]
    public void Others_do_not_get_it(MaritalStatus status)
    {
        Assert.Equal(
            "be income household not_applicable | be wealth household not_applicable | ch income household not_applicable",
            harness.All(Profile(Answer.Of(status))));
    }

    [Fact]
    public void Without_an_answer_it_does_not_apply_and_with_unknown_it_needs_a_check()
    {
        Assert.Equal(
            "be income household not_applicable | be wealth household not_applicable | ch income household not_applicable",
            harness.All(Profile(Answer<MaritalStatus>.NotAsked)));
        Assert.Equal(
            "be income household needs_check 3000/- [household.marital_status] | be wealth household needs_check 20000/- [household.marital_status]"
            + " | ch income household needs_check 2000/- [household.marital_status]",
            harness.All(Profile(Answer<MaritalStatus>.Unknown)));
    }

    [Fact]
    public void Each_line_names_only_its_own_parameter()
    {
        var lines = harness.Evaluate(Profile(Answer.Of(MaritalStatus.Married))).Lines;

        Assert.Equal(
            ["be:verheiratetenabzug.einkommen", "be:verheiratetenabzug.vermoegen", "ch:verheiratetenabzug.einkommen"],
            [.. lines.Select(line => Assert.Single(line.UsedParameters).ToString())]);
    }

    private static TaxpayerProfile Profile(Answer<MaritalStatus> status) => new()
    {
        MaritalStatus = status,
        Persons = [new PersonAnswers(), new PersonAnswers()],
    };
}
