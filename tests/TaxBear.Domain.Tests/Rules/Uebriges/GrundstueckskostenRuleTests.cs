using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Uebriges;

/// <summary>Hinweis zu den Kosten für Grundstücke im Privatvermögen: ohne Beträge und Parameter, je Haushalt.</summary>
public sealed class GrundstueckskostenRuleTests
{
    private const string Hint = "be income household likely -/- | ch income household likely -/-";

    private const string None = "be income household not_applicable | ch income household not_applicable";

    private static readonly TaxpayerProfile Owner = new() { RealEstate = Answer.Of(true) };

    private readonly RuleHarness harness = new("grundstueckskosten");

    [Fact]
    public void Owners_get_the_hint_without_amounts()
    {
        Assert.Equal(Hint, harness.All(Owner));
        var line = harness.Line(Owner, JurisdictionId.Be, Scope.Household);
        Assert.Equal("-", RuleHarness.Calculation(line));
        Assert.Empty(line.UsedParameters);
        Assert.Empty(harness.Line(Owner, JurisdictionId.Ch, Scope.Household).UsedParameters);
    }

    /// <summary>Mieterinnen und Mieter brauchen den Hinweis nicht; «nicht gefragt» ist nein, wie bei allen Regeln.</summary>
    [Fact]
    public void Without_real_estate_there_is_no_hint()
    {
        Assert.Equal(None, harness.All(Owner with { RealEstate = Answer.Of(false) }));
        Assert.Equal(None, harness.All(Owner with { RealEstate = Answer<bool>.NotAsked }));
        Assert.Equal(None, harness.All(new TaxpayerProfile()));
    }

    /// <summary>Die Frage kennt kein «Weiss nicht»; kommt es trotzdem, bleibt die Frage offen.</summary>
    [Fact]
    public void An_open_answer_needs_a_check()
    {
        Assert.Equal(
            "be income household needs_check -/- [household.real_estate] | ch income household needs_check -/- [household.real_estate]",
            harness.All(Owner with { RealEstate = Answer<bool>.Unknown }));
    }

    /// <summary>Der Hinweis hängt nur vom Grundstück ab, nicht von Schuldzinsen oder Vermögenserträgen.</summary>
    [Fact]
    public void Other_answers_do_not_matter()
    {
        var borrower = Owner with
        {
            DebtInterest = Answer.Of(true),
            DebtInterestAmount = Answer.Of(9000m),
            InvestmentIncomeBe = Answer.Of(15000m),
        };

        Assert.Equal(Hint, harness.All(borrower));
        Assert.Equal(None, harness.All(borrower with { RealEstate = Answer.Of(false) }));
    }
}
