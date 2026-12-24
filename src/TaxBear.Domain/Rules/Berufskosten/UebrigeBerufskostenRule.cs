using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Übrige Berufskosten (abzuege.md, Abschnitt A; Entscheidungsprotokoll vom 2026-12-12, Task 2.3): die Pauschale, ein
/// Prozentsatz des Nettolohns zwischen Mindest- und Höchstbetrag und nicht mehr als der Nettolohn, oder die höheren
/// tatsächlichen Kosten. Beim Kanton kommen die Beiträge an Berufsverbände dazu, beim Bund zählen sie zu den tatsächlichen
/// Kosten. Führt der Katalog die Meldung <c>bitte_pruefen_verbandsbeitraege_bund</c>, weil keine Quelle des Jahres das für den
/// Bund sagt, zeigt der Bund mit solchen Beiträgen keinen Betrag (Entscheidungsprotokoll vom 2026-12-23, Task 2.12). Ist
/// offen, ob es solche Beiträge gibt, nennt er dort die offene Frage (Entscheidungsprotokoll vom 2026-12-24, Task 2.13).
/// </summary>
internal sealed class UebrigeBerufskostenRule : PersonRule
{
    private const string Percent = "uebrige_berufskosten.pauschale_prozent";
    private const string Minimum = "uebrige_berufskosten.pauschale_min";
    private const string Maximum = "uebrige_berufskosten.pauschale_max";
    private const string FeesMessage = "bitte_pruefen_verbandsbeitraege_bund";

    public override string Id => "uebrige-berufskosten";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.employment",
        "person.spouse_business",
        "person.spouse_business_wage",
        "person.net_wage",
        "person.part_time",
        "person.other_professional_costs",
        "person.computer",
        "person.association_fees",
        "person.association_fees_amount",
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
        ProfessionalCosts.Employed(person, Employment.EmployedMain, () =>
        {
            var costs = Costs(person);
            if (!person.IsFederal || person.Parameters.Offer(Id)?.Messages.Contains(FeesMessage) != true)
            {
                return costs;
            }

            var fees = person.Person.AssociationFees;
            return Conditions.Holds(fees) == true ? costs.Check(FeesMessage)
                : fees.IsUnknown ? costs.Open("person.association_fees", person.Scope)
                : costs;
        });

    /// <summary>
    /// Eingetragene Kosten, mit denen die Zeile nicht rechnet, und was dafür fehlt. Bei Teilzeit und mit Computerkosten rechnet
    /// TaxBear nicht, auch nicht mit weiteren Angaben.
    /// </summary>
    private static PendingAmount? Pending(PersonContext context)
    {
        var person = context.Person;
        var computable = !Conditions.YesOrUnknown(person.PartTime) && !Conditions.YesOrUnknown(person.Computer);
        return PendingAmount.Of(
            [person.OtherProfessionalCosts, person.AssociationFeesAmount],
            (computable && !person.NetWage.IsAnswered, "person.net_wage", context.Scope),
            (computable && person.OtherProfessionalCosts.IsUnknown, "person.other_professional_costs", context.Scope),
            (computable && Conditions.Holds(person.AssociationFees) is null, "person.association_fees", context.Scope),
            (computable && Conditions.Holds(person.AssociationFees) == true && !person.AssociationFeesAmount.IsAnswered, "person.association_fees_amount", context.Scope));
    }

    private static LineDraft Costs(PersonContext context)
    {
        var person = context.Person;
        var percent = context.Number(Percent);
        var minimum = context.Number(Minimum);
        var maximum = context.Number(Maximum);
        var wage = person.NetWage.ValueOrNull;

        // Teilzeit oder nur ein Teil des Jahres: Die Pauschale wird angemessen gekürzt, um wie viel, sagt keine Quelle
        // (BKV Art. 6 Abs. 3; EFD-VO Art. 7 Abs. 2).
        if (Conditions.YesOrUnknown(person.PartTime) || wage is not { } w || percent is not { } p || minimum is not { } min || maximum is not { } max)
        {
            return LineDraft.Likely(null, null, Values.Calculation(
                "berechnungsweise",
                Values.Of("prozent", percent, Unit.Percent),
                Values.Chf("minimum", minimum),
                Values.Chf("maximum", maximum))) with
            {
                Pending = Pending(context),
            };
        }

        var flatRate = ProfessionalCosts.FlatRate(w, p, min, max);
        var flatRateValues = new[]
        {
            Values.Of("prozent", p, Unit.Percent),
            Values.Chf("nettolohn", w),
            Values.Chf("minimum", min),
            Values.Chf("maximum", max),
            Values.Chf("pauschale", flatRate),
        };

        // Tatsächliche Kosten: ohne Angabe die Pauschale. Mit Computerkosten rechnet TaxBear sie nicht aus, weil der
        // Privatanteil beim Kanton fehlt und beim Bund eine Spanne ist.
        var actual = person.OtherProfessionalCosts.State switch
        {
            AnswerState.NotAsked => 0,
            AnswerState.Answered => person.OtherProfessionalCosts.Value,
            _ => (decimal?)null,
        };
        if (Conditions.YesOrUnknown(person.Computer))
        {
            actual = null;
        }

        var fees = person.AssociationFees.State switch
        {
            AnswerState.NotAsked => 0,
            AnswerState.Answered when !person.AssociationFees.Value => 0,
            AnswerState.Answered => person.AssociationFeesAmount.ValueOrNull,
            _ => (decimal?)null,
        };

        // Beiträge an Berufsverbände: beim Kanton zusätzlich zur Pauschale (StG Art. 31 Abs. 1 Bst. e; BKV Art. 10), beim
        // Bund in der Pauschale enthalten (WL 2026, S. 183).
        var added = context.IsCanton ? fees : 0;
        if (context.IsFederal)
        {
            actual += fees;
        }

        if (actual is not { } costs || added is not { } feesAdded)
        {
            return LineDraft.Likely(null, null, Values.Calculation("pauschale_oder_effektiv", flatRateValues)) with { Pending = Pending(context) };
        }

        var basis = Math.Max(flatRate, costs);
        var total = basis + feesAdded;
        var calculation = (costs > flatRate, feesAdded > 0) switch
        {
            (false, false) => Values.Calculation("pauschale", flatRateValues),
            (true, false) => Values.Calculation("effektiv", Values.Chf("kosten", costs), Values.Chf("pauschale", flatRate)),
            (false, true) => Values.Calculation(
                "pauschale_und_verbandsbeitraege",
                [.. flatRateValues, Values.Chf("verbandsbeitraege", feesAdded), Values.Chf("summe", total)]),
            (true, true) => Values.Calculation(
                "effektiv_und_verbandsbeitraege",
                Values.Chf("kosten", costs),
                Values.Chf("pauschale", flatRate),
                Values.Chf("verbandsbeitraege", feesAdded),
                Values.Chf("summe", total)),
        };

        // Die Pauschale ist der Betrag dieser Person (K1); mit tatsächlichen Kosten oder Verbandsbeiträgen gibt es keinen.
        return LineDraft.Likely(total == flatRate ? flatRate : null, total, calculation);
    }
}
