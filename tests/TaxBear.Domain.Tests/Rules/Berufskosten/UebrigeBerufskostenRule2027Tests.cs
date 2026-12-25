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

    /// <summary>
    /// Ist offen, ob es Beiträge gibt, steht der Bund unter «Bitte prüfen» wie später mit «Ja» (Spec 002, AK-4.4;
    /// Entscheidungsprotokoll vom 2026-12-24, Task 2.13). 2026 führt der Katalog die Meldung nicht; dort ändert sich nichts.
    /// </summary>
    [Fact]
    public void Open_association_fees_leave_the_federal_line_open()
    {
        var open = Employee with { AssociationFees = Answer<bool>.Unknown };

        Assert.EndsWith("| ch needs_check -/- [person.association_fees]", harness.Both(open), StringComparison.Ordinal);
        Assert.DoesNotContain("needs_check", new RuleHarness("uebrige-berufskosten", year: 2026).Both(open), StringComparison.Ordinal);
        Assert.Equal("be likely 1600/1600 | ch likely 3200/3200", harness.Both(Employee with { AssociationFees = Answer<bool>.NotAsked }));
    }
}
