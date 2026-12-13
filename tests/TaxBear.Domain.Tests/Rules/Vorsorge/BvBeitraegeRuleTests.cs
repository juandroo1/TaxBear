using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Vorsorge;

/// <summary>Beiträge an die 2. Säule, die nicht im Lohnausweis stehen: ohne Parameter, ohne Höchstbetrag; Steuerjahr 2026.</summary>
public sealed class BvBeitraegeRuleTests
{
    /// <summary>Selbständig mit Personal, freiwillig in der Pensionskasse des Personals versichert; Arbeitnehmeranteil 9000.</summary>
    private static readonly PersonAnswers Payer = new()
    {
        Employment = Answer.Of(Employment.SelfEmployedMain),
        PensionFund = Answer.Of(PensionFund.Member),
        PensionContributions = Answer.Of(true),
        PensionContributionsAmount = Answer.Of(9000m),
    };

    private readonly RuleHarness harness = new("bv-beitraege");

    [Fact]
    public void Contributions_count_in_full_without_a_maximum()
    {
        Assert.Equal("be likely -/9000 | ch likely -/9000", harness.Both(Payer));
        Assert.Equal("be likely -/60000 | ch likely -/60000", harness.Both(Payer with { PensionContributionsAmount = Answer.Of(60000m) }));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(Payer, JurisdictionId.Be)));
        Assert.Empty(harness.Line(Payer, JurisdictionId.Be).UsedParameters);
        Assert.Empty(harness.Line(Payer, JurisdictionId.Ch).UsedParameters);
    }

    /// <summary>Die Antwort bestimmt nur den Betrag: Ohne Betrag fehlt der abziehbare Betrag, ohne «Bitte prüfen».</summary>
    [Fact]
    public void A_missing_or_unknown_amount_leaves_the_deductible_amount_empty()
    {
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Payer with { PensionContributionsAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Payer with { PensionContributionsAmount = Answer<decimal>.Unknown }));
    }

    [Fact]
    public void Without_contributions_there_is_no_deduction()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Payer with { PensionContributions = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Payer with { PensionContributions = Answer<bool>.NotAsked }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Payer with { PensionContributionsAmount = Answer.Of(0m) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(new PersonAnswers()));
    }

    [Fact]
    public void An_unknown_answer_needs_a_check()
    {
        const string Open = "be needs_check -/- [person.pension_contributions] | ch needs_check -/- [person.pension_contributions]";
        Assert.Equal(Open, harness.Both(Payer with { PensionContributions = Answer<bool>.Unknown }));
        Assert.Equal(Open, harness.Both(Payer with { PensionContributions = Answer<bool>.Unknown, PensionContributionsAmount = Answer<decimal>.NotAsked }));
    }

    /// <summary>Den Abzug gibt es für alle, die solche Beiträge leisten; die Erwerbssituation prüft die Regel nicht.</summary>
    [Fact]
    public void Employment_does_not_matter()
    {
        Assert.Equal("be likely -/9000 | ch likely -/9000", harness.Both(Payer with { Employment = Answer.Of(Employment.EmployedMain) }));
        Assert.Equal("be likely -/9000 | ch likely -/9000", harness.Both(Payer with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal("be likely -/9000 | ch likely -/9000", harness.Both(Payer with { Employment = Answer<Employment>.NotAsked }));
        Assert.Equal("be likely -/9000 | ch likely -/9000", harness.Both(Payer with { PensionFund = Answer<PensionFund>.NotAsked }));
    }

    [Fact]
    public void Each_person_has_a_line_at_the_canton_and_at_the_federal_level()
    {
        Assert.Equal(
            "be income person:1 likely -/9000 | be income person:2 likely -/4000 | "
            + "ch income person:1 likely -/9000 | ch income person:2 likely -/4000",
            harness.All(RuleHarness.Couple(Payer, Payer with { PensionContributionsAmount = Answer.Of(4000m) })));
        Assert.Equal(
            "be income person:1 likely -/9000 | be income person:2 not_applicable | "
            + "ch income person:1 likely -/9000 | ch income person:2 not_applicable",
            harness.All(RuleHarness.Couple(Payer, new PersonAnswers())));
    }
}
