using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Vorsorge;

/// <summary>Einkauf in die Pensionskasse: ohne Parameter, ohne festen Höchstbetrag; Steuerjahr 2026.</summary>
public sealed class PkEinkaufRuleTests
{
    /// <summary>Einkauf von 30000, der nicht im Lohnausweis steht.</summary>
    private static readonly PersonAnswers Buyer = new()
    {
        PensionBuyIn = Answer.Of(true),
        PensionBuyInAmount = Answer.Of(30000m),
    };

    private readonly RuleHarness harness = new("pk-einkauf");

    [Fact]
    public void Buy_in_counts_without_a_fixed_maximum()
    {
        Assert.Equal("be likely -/30000 | ch likely -/30000", harness.Both(Buyer));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Buyer with { PensionBuyInAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(Buyer, JurisdictionId.Be)));
        Assert.Empty(harness.Line(Buyer, JurisdictionId.Ch).UsedParameters);
    }

    [Fact]
    public void Buy_in_answer_decides_whether_the_deduction_applies()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { PensionBuyIn = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { PensionBuyIn = Answer<bool>.NotAsked }));
        Assert.Equal(
            "be needs_check -/- [person.pension_buy_in] | ch needs_check -/- [person.pension_buy_in]",
            harness.Both(Buyer with { PensionBuyIn = Answer<bool>.Unknown, PensionBuyInAmount = Answer<decimal>.NotAsked }));
    }

    /// <summary>Die übrigen Bedingungen stehen auf der Karte; die Regel prüft sie nicht.</summary>
    [Fact]
    public void Employment_and_pension_fund_do_not_matter()
    {
        Assert.Equal(
            "be likely -/30000 | ch likely -/30000",
            harness.Both(Buyer with { Employment = Answer.Of(Employment.NotEmployed), PensionFund = Answer.Of(PensionFund.None) }));
    }
}
