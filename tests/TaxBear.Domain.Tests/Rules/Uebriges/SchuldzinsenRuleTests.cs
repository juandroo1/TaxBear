using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Uebriges;

/// <summary>
/// Private Schuldzinsen mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): abziehbar bis zu den Vermögenserträgen
/// plus 40000 beim Kanton und plus 30000 beim Bund; Steuerjahr 2026.
/// </summary>
public sealed class SchuldzinsenRuleTests
{
    private const string None = "be income household not_applicable | ch income household not_applicable";

    /// <summary>Schuldzinsen von 9000, Vermögenserträge 15000 beim Kanton und 17000 beim Bund.</summary>
    private static readonly TaxpayerProfile Borrower = new()
    {
        DebtInterest = Answer.Of(true),
        DebtInterestAmount = Answer.Of(9000m),
        InvestmentIncomeBe = Answer.Of(15000m),
        InvestmentIncomeCh = Answer.Of(17000m),
    };

    private readonly RuleHarness harness = new("schuldzinsen");

    [Fact]
    public void Interest_counts_up_to_the_investment_income_plus_the_surcharge()
    {
        Assert.Equal("be income household likely 55000/9000 | ch income household likely 47000/9000", harness.All(Borrower));
        Assert.Equal("ertraege: zinsen=9000 ertraege=15000 zuschlag=40000 hoechstbetrag=55000 abzug=9000", Calculation(Borrower, JurisdictionId.Be));
        Assert.Equal(
            "be income household likely 55000/55000 | ch income household likely 47000/47000",
            harness.All(Borrower with { DebtInterestAmount = Answer.Of(60000m) }));
    }

    /// <summary>Ohne Vermögenserträge sind Zinsen bis zum Zuschlag ganz abziehbar; darüber fehlt der Betrag (K3).</summary>
    [Fact]
    public void Without_investment_income_interest_up_to_the_surcharge_counts()
    {
        var withoutIncome = Borrower with { InvestmentIncomeBe = Answer<decimal>.NotAsked, InvestmentIncomeCh = Answer<decimal>.Unknown };

        Assert.Equal("be income household likely -/9000 | ch income household likely -/9000", harness.All(withoutIncome));
        Assert.Equal("unter_zuschlag: zinsen=9000 zuschlag=40000 abzug=9000", Calculation(withoutIncome, JurisdictionId.Be));

        Assert.Equal(
            "be income household likely -/30000 | ch income household likely -/30000",
            harness.All(withoutIncome with { DebtInterestAmount = Answer.Of(30000m) }));

        var above = withoutIncome with { DebtInterestAmount = Answer.Of(35000m) };
        Assert.Equal("be income household likely -/35000 | ch income household likely -/-", harness.All(above));
        Assert.Equal("berechnungsweise: zuschlag=30000", Calculation(above, JurisdictionId.Ch));
    }

    [Fact]
    public void Without_interest_there_is_no_deduction()
    {
        Assert.Equal(None, harness.All(Borrower with { DebtInterest = Answer.Of(false) }));
        Assert.Equal(None, harness.All(Borrower with { DebtInterest = Answer<bool>.NotAsked }));
        Assert.Equal(None, harness.All(Borrower with { DebtInterestAmount = Answer.Of(0m) }));
    }

    [Fact]
    public void An_open_answer_leaves_the_amount_open()
    {
        Assert.Equal(
            "be income household needs_check 55000/- [household.debt_interest] | ch income household needs_check 47000/- [household.debt_interest]",
            harness.All(Borrower with { DebtInterest = Answer<bool>.Unknown }));
    }

    /// <summary>Ein Betrag «weiss nicht» bestimmt nur den Betrag: Er fehlt wie ein nicht gefragter, ohne «Bitte prüfen».</summary>
    [Fact]
    public void An_unknown_amount_counts_as_a_missing_amount()
    {
        foreach (var amount in new[] { Answer<decimal>.Unknown, Answer<decimal>.NotAsked })
        {
            var withoutAmount = Borrower with { DebtInterestAmount = amount };
            Assert.Equal("be income household likely 55000/- | ch income household likely 47000/-", harness.All(withoutAmount));
            Assert.Equal("berechnungsweise: zuschlag=40000", Calculation(withoutAmount, JurisdictionId.Be));
        }
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount()
    {
        var withoutSurcharge = new RuleHarness("schuldzinsen", new Dictionary<string, decimal?> { ["be:schuldzinsen.zuschlag"] = null });

        Assert.Equal("be income household likely -/- | ch income household likely 47000/9000", withoutSurcharge.All(Borrower));
        Assert.Equal(
            "be income household likely -/- | ch income household likely -/9000",
            withoutSurcharge.All(Borrower with { InvestmentIncomeBe = Answer<decimal>.NotAsked, InvestmentIncomeCh = Answer<decimal>.NotAsked }));
    }

    private string Calculation(TaxpayerProfile profile, JurisdictionId jurisdiction) =>
        RuleHarness.Calculation(harness.Line(profile, jurisdiction, Scope.Household));
}
