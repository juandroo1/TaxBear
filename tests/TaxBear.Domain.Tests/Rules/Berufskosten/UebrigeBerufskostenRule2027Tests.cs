using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>
/// Übrige Berufskosten 2027 mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Wie Beiträge an Berufsverbände beim
/// Bund zählen, sagt für 2027 keine Quelle (Entscheidungsprotokoll vom 2026-12-23, Task 2.12).
/// </summary>
public sealed class UebrigeBerufskostenRule2027Tests
{
    private static readonly PersonAnswers Employee = new() { Employment = Answer.Of(Employment.EmployedMain), NetWage = Answer.Of(80000m) };

    private readonly RuleHarness harness = new("uebrige-berufskosten", year: 2027);

    [Fact]
    public void Association_fees_leave_the_federal_amount_open()
    {
        Assert.Equal(
            "be likely -/1900 | ch needs_check 3200/- {bitte_pruefen_verbandsbeitraege_bund}",
            harness.Both(Employee with { AssociationFees = Answer.Of(true), AssociationFeesAmount = Answer.Of(300m) }));
        Assert.Equal("be likely 1600/1600 | ch likely 3200/3200", harness.Both(Employee with { AssociationFees = Answer.Of(false) }));
    }
}
