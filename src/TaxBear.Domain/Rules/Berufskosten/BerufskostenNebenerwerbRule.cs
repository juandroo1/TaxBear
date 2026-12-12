using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Berufskosten Nebenerwerb (abzuege.md, Abschnitt A; Entscheidungsprotokoll vom 2026-12-12, Task 2.3): ein Prozentsatz
/// der Einkünfte aus dem unselbständigen Nebenerwerb, zwischen Mindest- und Höchstbetrag und nicht mehr als diese
/// Einkünfte (BKV Art. 13; EFD-VO Art. 10). Ob die Pauschale bei einem Nebenerwerb während eines Teils des Jahres gekürzt
/// wird, ist offen (Frage 29); TaxBear rechnet sie ungekürzt, die Karte nennt die Kürzung.
/// </summary>
internal sealed class BerufskostenNebenerwerbRule : PersonRule
{
    private const string Percent = "nebenerwerb.pauschale_prozent";
    private const string Minimum = "nebenerwerb.pauschale_min";
    private const string Maximum = "nebenerwerb.pauschale_max";

    public override string Id => "berufskosten-nebenerwerb";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.employment",
        "person.spouse_business",
        "person.spouse_business_wage",
        "person.side_net_wage",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Percent),
        new(JurisdictionId.Be, Minimum),
        new(JurisdictionId.Be, Maximum),
        new(JurisdictionId.Ch, Percent),
        new(JurisdictionId.Ch, Minimum),
        new(JurisdictionId.Ch, Maximum),
    ];

    protected override LineDraft Evaluate(PersonContext person) =>
        ProfessionalCosts.Employed(person, Employment.EmployedSide, () => SideIncome(person));

    private static LineDraft SideIncome(PersonContext context)
    {
        var percent = context.Number(Percent);
        var minimum = context.Number(Minimum);
        var maximum = context.Number(Maximum);
        if (context.Person.SideNetWage.ValueOrNull is not { } income || percent is not { } p || minimum is not { } min || maximum is not { } max)
        {
            return LineDraft.Likely(null, null, Values.Calculation(
                "berechnungsweise",
                Values.Of("prozent", percent, Unit.Percent),
                Values.Chf("minimum", minimum),
                Values.Chf("maximum", maximum)));
        }

        var flatRate = ProfessionalCosts.FlatRate(income, p, min, max);
        return LineDraft.Likely(flatRate, flatRate, Values.Calculation(
            "pauschale",
            Values.Of("prozent", p, Unit.Percent),
            Values.Chf("einkuenfte", income),
            Values.Chf("minimum", min),
            Values.Chf("maximum", max),
            Values.Chf("pauschale", flatRate)));
    }
}
