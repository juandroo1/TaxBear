using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// Beiträge an die Säule 3a (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom 2026-12-12, Task 2.4): die Beiträge im
/// Steuerjahr bis zum Höchstbetrag, je Person (BVV 3 Art. 7; StG Art. 38 Abs. 1 Bst. e; DBG Art. 33 Abs. 1 Bst. e).
/// </summary>
internal sealed class Saeule3aRule : PersonRule
{
    public override string Id => "saeule-3a";

    public override IReadOnlyCollection<string> InputFields => Pillar3a.InputFields;

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Pillar3a.MaxWithFund),
        new(JurisdictionId.Be, Pillar3a.MaxWithoutFund),
        new(JurisdictionId.Be, Pillar3a.PercentWithoutFund),
        new(JurisdictionId.Be, Pillar3a.YearsAfterReferenceAge),
        new(JurisdictionId.Ch, Pillar3a.MaxWithFund),
        new(JurisdictionId.Ch, Pillar3a.MaxWithoutFund),
        new(JurisdictionId.Ch, Pillar3a.PercentWithoutFund),
        new(JurisdictionId.Ch, Pillar3a.YearsAfterReferenceAge),
    ];

    protected override LineDraft Evaluate(PersonContext person) => Pillar3a.Contribution(person);
}
