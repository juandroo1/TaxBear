using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Zuwendungen;

/// <summary>
/// Parteibeiträge mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): höchstens 3000 je Person beim Kanton und 5000
/// je Steuererklärung beim Bund; Steuerjahr 2026.
/// </summary>
public sealed class ParteibeitraegeRuleTests
{
    /// <summary>Beiträge von 800.</summary>
    private static readonly PersonAnswers Member = new()
    {
        PartyContributions = Answer.Of(true),
        PartyContributionsAmount = Answer.Of(800m),
    };

    private static readonly PersonAnswers Nobody = new() { PartyContributions = Answer.Of(false) };

    private readonly RuleHarness harness = new("parteibeitraege");

    [Fact]
    public void Contributions_count_up_to_the_maximum()
    {
        Assert.Equal("be income person:1 likely 3000/800 | ch income household likely 5000/800", harness.All(RuleHarness.Single(Member)));
        Assert.Equal(
            "be income person:1 likely 3000/3000 | ch income household likely 5000/4000",
            harness.All(RuleHarness.Single(Member with { PartyContributionsAmount = Answer.Of(4000m) })));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(RuleHarness.Single(Member), JurisdictionId.Be)));
    }

    /// <summary>Beim Kanton gilt der Höchstbetrag je Person, beim Bund einmal je Steuererklärung (Entscheidungsprotokoll vom 2026-12-13).</summary>
    [Fact]
    public void Couples_have_a_maximum_each_at_the_canton_and_one_together_at_the_federal_level()
    {
        Assert.Equal(
            "be income person:1 likely 3000/2500 | be income person:2 likely 3000/3000 | ch income household likely 5000/5000",
            harness.All(RuleHarness.Couple(Member with { PartyContributionsAmount = Answer.Of(2500m) }, Member with { PartyContributionsAmount = Answer.Of(4000m) })));
        Assert.Equal(
            "be income person:1 likely 3000/1000 | be income person:2 likely 3000/1500 | ch income household likely 5000/2500",
            harness.All(RuleHarness.Couple(Member with { PartyContributionsAmount = Answer.Of(1000m) }, Member with { PartyContributionsAmount = Answer.Of(1500m) })));
        Assert.Equal(
            "be income person:1 likely 3000/800 | be income person:2 not_applicable | ch income household likely 5000/800",
            harness.All(RuleHarness.Couple(Member, Nobody)));
    }

    [Fact]
    public void Without_contributions_there_is_no_deduction()
    {
        const string None = "be income person:1 not_applicable | ch income household not_applicable";

        Assert.Equal(None, harness.All(RuleHarness.Single(Nobody)));
        Assert.Equal(None, harness.All(RuleHarness.Single(new PersonAnswers())));
        Assert.Equal(None, harness.All(RuleHarness.Single(Member with { PartyContributionsAmount = Answer.Of(0m) })));
        Assert.Equal("ch income household not_applicable", harness.All(new TaxpayerProfile()));
    }

    [Fact]
    public void Open_answers_leave_the_amount_open()
    {
        Assert.Equal(
            "be income person:1 needs_check 3000/- [person.party_contributions] | ch income household needs_check 5000/- [person.party_contributions]",
            harness.All(RuleHarness.Single(Member with { PartyContributions = Answer<bool>.Unknown })));

        // Beim Bund bleibt der Betrag offen, sobald eine Person offen ist; beim Kanton nur bei dieser Person.
        Assert.Equal(
            "be income person:1 likely 3000/800 | be income person:2 needs_check 3000/- [person.party_contributions] | ch income household needs_check 5000/- [person.party_contributions]",
            harness.All(RuleHarness.Couple(Member, Member with { PartyContributions = Answer<bool>.Unknown })));
    }

    /// <summary>Ein Betrag «weiss nicht» bestimmt nur den Betrag: Er fehlt wie ein nicht gefragter, ohne «Bitte prüfen».</summary>
    [Fact]
    public void An_unknown_amount_counts_as_a_missing_amount()
    {
        Assert.Equal(
            "be income person:1 likely 3000/- | ch income household likely 5000/-",
            harness.All(RuleHarness.Single(Member with { PartyContributionsAmount = Answer<decimal>.Unknown })));
        Assert.Equal(
            "be income person:1 likely 3000/- | ch income household likely 5000/-",
            harness.All(RuleHarness.Single(Member with { PartyContributionsAmount = Answer<decimal>.NotAsked })));

        // Beim Bund fehlt der Betrag, sobald er bei einer Person fehlt; beim Kanton nur bei dieser Person.
        Assert.Equal(
            "be income person:1 likely 3000/800 | be income person:2 likely 3000/- | ch income household likely 5000/-",
            harness.All(RuleHarness.Couple(Member, Member with { PartyContributionsAmount = Answer<decimal>.Unknown })));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount()
    {
        var withoutCanton = new RuleHarness("parteibeitraege", new Dictionary<string, decimal?> { ["be:parteibeitraege.max"] = null });
        var withoutFederal = new RuleHarness("parteibeitraege", new Dictionary<string, decimal?> { ["ch:parteibeitraege.max"] = null });

        Assert.Equal("be income person:1 likely -/- | ch income household likely 5000/800", withoutCanton.All(RuleHarness.Single(Member)));
        Assert.Equal("be income person:1 likely 3000/800 | ch income household likely -/-", withoutFederal.All(RuleHarness.Single(Member)));
    }
}
