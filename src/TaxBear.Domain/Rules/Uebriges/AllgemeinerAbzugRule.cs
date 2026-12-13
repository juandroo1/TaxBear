using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Uebriges;

/// <summary>
/// Allgemeiner Abzug (abzuege.md, Abschnitt G; Entscheidungsprotokoll vom 2026-12-13, Task 2.8), nur beim Kanton: ein fester
/// Betrag, den die Steuerverwaltung jeder selbständig veranlagten Person von Amtes wegen gewährt, ohne Bedingung.
/// </summary>
internal sealed class AllgemeinerAbzugRule : HouseholdRule
{
    private const string Amount = "allgemeiner_abzug.betrag";

    public override string Id => "allgemeiner-abzug";

    public override IReadOnlyCollection<string> InputFields { get; } = [];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [new(JurisdictionId.Be, Amount)];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var amount = household.Number(Amount);
        return LineDraft.Automatic(amount, amount, null);
    }
}
