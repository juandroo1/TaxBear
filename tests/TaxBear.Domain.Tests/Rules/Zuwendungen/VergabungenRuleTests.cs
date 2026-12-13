using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Zuwendungen;

/// <summary>
/// Vergabungen mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Mindestbetrag 200 beim Kanton und 300 beim Bund,
/// höchstens 10 bzw. 15 Prozent des Reineinkommens; Steuerjahr 2026.
/// </summary>
public sealed class VergabungenRuleTests
{
    private const string None = "be income household not_applicable | ch income household not_applicable";

    /// <summary>Spenden von 1000, Reineinkommen 50000 beim Kanton und 60000 beim Bund.</summary>
    private static readonly TaxpayerProfile Donor = new()
    {
        Donations = Answer.Of(true),
        DonationsAmount = Answer.Of(1000m),
        NetIncomeBe = Answer.Of(50000m),
        NetIncomeCh = Answer.Of(60000m),
    };

    private readonly RuleHarness harness = new("vergabungen");

    [Fact]
    public void Donations_count_up_to_the_percentage_of_the_net_income()
    {
        Assert.Equal("be income household likely 5000/1000 | ch income household likely 9000/1000", harness.All(Donor));
        Assert.Equal("prozent: spenden=1000 prozent=10 reineinkommen=50000 hoechstbetrag=5000 abzug=1000", Calculation(Donor, JurisdictionId.Be));
        Assert.Equal(
            "be income household likely 5000/5000 | ch income household likely 9000/7000",
            harness.All(Donor with { DonationsAmount = Answer.Of(7000m) }));
    }

    [Fact]
    public void Donations_below_the_minimum_are_not_deductible()
    {
        Assert.Equal(
            "be income household likely 5000/250 | ch income household not_applicable",
            harness.All(Donor with { DonationsAmount = Answer.Of(250m) }));
        Assert.Equal(
            "be income household likely 5000/300 | ch income household likely 9000/300",
            harness.All(Donor with { DonationsAmount = Answer.Of(300m) }));
        Assert.Equal(None, harness.All(Donor with { DonationsAmount = Answer.Of(199m) }));
    }

    [Fact]
    public void Without_donations_there_is_no_deduction()
    {
        Assert.Equal(None, harness.All(Donor with { Donations = Answer.Of(false) }));
        Assert.Equal(None, harness.All(Donor with { Donations = Answer<bool>.NotAsked }));
    }

    [Fact]
    public void Open_answers_leave_the_amount_open()
    {
        Assert.Equal(
            "be income household needs_check 5000/- [household.donations] | ch income household needs_check 9000/- [household.donations]",
            harness.All(Donor with { Donations = Answer<bool>.Unknown }));
        Assert.Equal(
            "be income household needs_check 5000/- [household.donations_amount] | ch income household needs_check 9000/- [household.donations_amount]",
            harness.All(Donor with { DonationsAmount = Answer<decimal>.Unknown }));

        // Fehlt der Betrag, steht der Mindestbetrag als Bedingung auf der Karte.
        var withoutAmount = Donor with { DonationsAmount = Answer<decimal>.NotAsked };
        Assert.Equal("be income household likely 5000/- | ch income household likely 9000/-", harness.All(withoutAmount));
        Assert.Equal("berechnungsweise: prozent=10", Calculation(withoutAmount, JurisdictionId.Be));
    }

    /// <summary>Das Reineinkommen bestimmt nur den Höchstbetrag; ohne es fehlt er, ohne offene Antwort (Entscheidungsprotokoll vom 2026-12-12).</summary>
    [Fact]
    public void Without_net_income_there_is_no_maximum()
    {
        var profile = Donor with { NetIncomeBe = Answer<decimal>.NotAsked, NetIncomeCh = Answer<decimal>.Unknown };

        Assert.Equal("be income household likely -/- | ch income household likely -/-", harness.All(profile));
        Assert.Equal("berechnungsweise: prozent=15", Calculation(profile, JurisdictionId.Ch));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount_or_no_deduction()
    {
        var withoutMinimum = new RuleHarness("vergabungen", new Dictionary<string, decimal?> { ["be:vergabungen.min"] = null });
        var withoutPercent = new RuleHarness("vergabungen", new Dictionary<string, decimal?> { ["ch:vergabungen.max_prozent"] = null });

        Assert.Equal("be income household not_applicable | ch income household likely 9000/1000", withoutMinimum.All(Donor));
        Assert.Equal("be income household likely 5000/1000 | ch income household likely -/-", withoutPercent.All(Donor));
    }

    private string Calculation(TaxpayerProfile profile, JurisdictionId jurisdiction) =>
        RuleHarness.Calculation(harness.Line(profile, jurisdiction, Scope.Household));
}
