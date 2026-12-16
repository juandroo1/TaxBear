using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Uebriges;

/// <summary>
/// Hinweis zu den Kosten für Grundstücke im Privatvermögen (spec.md, Abschnitt 7; abzuege.md, Abschnitt M;
/// Entscheidungsprotokoll vom 2026-12-16, Task 7.7): je Haushalt, ohne Beträge, weil TaxBear die Abzüge für Grundstücke
/// nicht berechnet. Nur für Haushalte, die privat ein Grundstück besitzen; Mieterinnen und Mieter brauchen ihn nicht.
/// </summary>
internal sealed class GrundstueckskostenRule : HouseholdRule
{
    private const string RealEstate = "household.real_estate";

    public override string Id => "grundstueckskosten";

    public override IReadOnlyCollection<string> InputFields { get; } = [RealEstate];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(HouseholdContext household) => Conditions.Holds(household.Profile.RealEstate) switch
    {
        true => LineDraft.Likely(null, null, null),
        false => LineDraft.NotApplicable,
        null => LineDraft.Likely(null, null, null).Open(RealEstate, Scope.Household),
    };
}
