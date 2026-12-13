using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Vorsorge;

/// <summary>AHV/IV/EO-Beiträge Nichterwerbstätiger: ohne Parameter, ohne Höchstbetrag; Steuerjahr 2026.</summary>
public sealed class AhvNichterwerbstaetigeRuleTests
{
    /// <summary>Frühpensioniert, bezahlt 2400 an AHV, IV und EO als nichterwerbstätige Person.</summary>
    private static readonly PersonAnswers Payer = new()
    {
        Employment = Answer.Of(Employment.Retired),
        AhvNonEmployed = Answer.Of(true),
        AhvNonEmployedAmount = Answer.Of(2400m),
    };

    private readonly RuleHarness harness = new("ahv-nichterwerbstaetige");

    [Fact]
    public void Contributions_count_in_full_without_a_maximum()
    {
        Assert.Equal("be likely -/2400 | ch likely -/2400", harness.Both(Payer));
        Assert.Equal("be likely -/25000 | ch likely -/25000", harness.Both(Payer with { AhvNonEmployedAmount = Answer.Of(25000m) }));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(Payer, JurisdictionId.Be)));
        Assert.Empty(harness.Line(Payer, JurisdictionId.Be).UsedParameters);
        Assert.Empty(harness.Line(Payer, JurisdictionId.Ch).UsedParameters);
    }

    /// <summary>Die Antwort bestimmt nur den Betrag: Ohne Betrag fehlt der abziehbare Betrag, ohne «Bitte prüfen».</summary>
    [Fact]
    public void A_missing_or_unknown_amount_leaves_the_deductible_amount_empty()
    {
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Payer with { AhvNonEmployedAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Payer with { AhvNonEmployedAmount = Answer<decimal>.Unknown }));
    }

    [Fact]
    public void Without_contributions_there_is_no_deduction()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Payer with { AhvNonEmployed = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Payer with { AhvNonEmployed = Answer<bool>.NotAsked }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Payer with { AhvNonEmployedAmount = Answer.Of(0m) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(new PersonAnswers()));
    }

    [Fact]
    public void An_unknown_answer_needs_a_check()
    {
        Assert.Equal(
            "be needs_check -/- [person.ahv_non_employed] | ch needs_check -/- [person.ahv_non_employed]",
            harness.Both(Payer with { AhvNonEmployed = Answer<bool>.Unknown }));
        Assert.Equal(
            "be needs_check -/- [person.ahv_non_employed] | ch needs_check -/- [person.ahv_non_employed]",
            harness.Both(Payer with { AhvNonEmployed = Answer<bool>.Unknown, AhvNonEmployedAmount = Answer<decimal>.NotAsked }));
    }

    /// <summary>Die Bedingungen zur Erwerbssituation stehen auf der Karte; die Regel prüft sie nicht.</summary>
    [Fact]
    public void Employment_does_not_matter()
    {
        Assert.Equal("be likely -/2400 | ch likely -/2400", harness.Both(Payer with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal("be likely -/2400 | ch likely -/2400", harness.Both(Payer with { Employment = Answer.Of(Employment.EmployedMain) }));
        Assert.Equal("be likely -/2400 | ch likely -/2400", harness.Both(Payer with { Employment = Answer<Employment>.NotAsked }));
    }

    [Fact]
    public void Each_person_has_a_line_at_the_canton_and_at_the_federal_level()
    {
        Assert.Equal(
            "be income person:1 likely -/2400 | be income person:2 likely -/1800 | "
            + "ch income person:1 likely -/2400 | ch income person:2 likely -/1800",
            harness.All(RuleHarness.Couple(Payer, Payer with { AhvNonEmployedAmount = Answer.Of(1800m) })));
        Assert.Equal(
            "be income person:1 likely -/2400 | be income person:2 not_applicable | "
            + "ch income person:1 likely -/2400 | ch income person:2 not_applicable",
            harness.All(RuleHarness.Couple(Payer, new PersonAnswers())));
    }
}
