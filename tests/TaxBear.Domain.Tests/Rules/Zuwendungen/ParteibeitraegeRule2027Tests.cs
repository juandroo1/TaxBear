using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Tests.Rules.Zuwendungen;

/// <summary>
/// Parteibeiträge 2027 mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): höchstens 3000 beim Kanton und 5000 beim
/// Bund. Ob das je Person oder je Steuererklärung gilt, sagt für 2027 keine Quelle; wo es bei einem Ehepaar etwas ändert,
/// weist die Zeile darauf hin (Entscheidungsprotokoll vom 2026-12-23, Task 2.12).
/// </summary>
public sealed class ParteibeitraegeRule2027Tests
{
    private const string Hint = "{bitte_pruefen_hoechstbetrag_ehepaar}";

    private readonly RuleHarness harness = new("parteibeitraege", year: 2027);

    [Fact]
    public void Couples_above_one_maximum_get_the_hint_and_keep_the_amount()
    {
        Assert.Equal(
            $"be income person:1 needs_check 3000/2500 {Hint} | be income person:2 needs_check 3000/3000 {Hint} | ch income household needs_check 5000/5000 {Hint}",
            harness.All(RuleHarness.Couple(Member(2500), Member(4000))));

        // Zusammen über dem Höchstbetrag des Kantons, aber nicht über dem des Bundes.
        Assert.Equal(
            $"be income person:1 needs_check 3000/2000 {Hint} | be income person:2 needs_check 3000/2000 {Hint} | ch income household likely 5000/4000",
            harness.All(RuleHarness.Couple(Member(2000), Member(2000))));
    }

    [Fact]
    public void Without_a_difference_there_is_no_hint()
    {
        Assert.Equal(
            "be income person:1 likely 3000/1000 | be income person:2 likely 3000/2000 | ch income household likely 5000/3000",
            harness.All(RuleHarness.Couple(Member(1000), Member(2000))));

        // Zahlt nur eine Person, gilt in beiden Lesarten derselbe Betrag.
        Assert.Equal(
            "be income person:1 likely 3000/3000 | be income person:2 not_applicable | ch income household likely 5000/5000",
            harness.All(RuleHarness.Couple(Member(6000), new PersonAnswers { PartyContributions = Answer.Of(false) })));
        Assert.Equal(
            "be income person:1 likely 3000/3000 | ch income household likely 5000/5000",
            harness.All(RuleHarness.Single(Member(6000))));
    }

    private static PersonAnswers Member(decimal amount) => new() { PartyContributions = Answer.Of(true), PartyContributionsAmount = Answer.Of(amount) };
}
