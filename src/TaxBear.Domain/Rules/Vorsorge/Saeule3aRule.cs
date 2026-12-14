using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// Beiträge an die Säule 3a (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom 2026-12-12, Task 2.4): die Beiträge im
/// Steuerjahr bis zum Höchstbetrag, je Person (BVV 3 Art. 7; StG Art. 38 Abs. 1 Bst. e; DBG Art. 33 Abs. 1 Bst. e). Tipp
/// fürs nächste Jahr, wenn die Person sicher berechtigt ist und keine Beiträge geleistet hat (KS 18a, Ziffern 3 und 5.1;
/// Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
/// </summary>
internal sealed class Saeule3aRule : PersonRule
{
    private const string PayInTip = "einzahlen";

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

    protected override IEnumerable<string> Tips(PersonContext person) =>
        person.Person.Pillar3a.ValueOrNull != true && !person.Person.Pillar3a.IsUnknown && Pillar3a.SurelyEntitled(person) ? [PayInTip] : [];
}
