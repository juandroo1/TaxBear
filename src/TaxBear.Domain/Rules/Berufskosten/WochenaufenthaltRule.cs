using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Auswärtiger Wochenaufenthalt (abzuege.md, Abschnitt A; Entscheidungsprotokoll vom 2026-12-12, Task 2.3): Verpflegung
/// je Arbeitstag am Arbeitsort bis zum Jahresbetrag, gekürzt bei verbilligter Verpflegung, dazu die Kosten eines Zimmers
/// und die Kosten für Heimkehr und Fahrten am Arbeitsort bis zum Höchstbetrag der Fahrkosten. Für die Summe gibt es keinen
/// Höchstbetrag (K1).
/// </summary>
internal sealed class WochenaufenthaltRule : PersonRule
{
    private const string Rate = "wochenaufenthalt.verpflegung_tag";
    private const string Cap = "wochenaufenthalt.verpflegung_jahr";
    private const string ReducedRate = "wochenaufenthalt.verpflegung_tag_gekuerzt";
    private const string ReducedCap = "wochenaufenthalt.verpflegung_jahr_gekuerzt";
    private const string TravelMax = "fahrkosten.max";

    public override string Id => "wochenaufenthalt";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.employment",
        "person.spouse_business",
        "person.spouse_business_wage",
        "person.weekly_stay",
        "person.workdays",
        "person.home_office_days",
        "person.meal_subsidy",
        "person.weekly_stay_accommodation",
        "person.weekly_stay_rent",
        "person.weekly_stay_kitchen",
        "person.weekly_stay_travel_costs",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Rate),
        new(JurisdictionId.Be, Cap),
        new(JurisdictionId.Be, ReducedRate),
        new(JurisdictionId.Be, ReducedCap),
        new(JurisdictionId.Be, TravelMax),
        new(JurisdictionId.Ch, Rate),
        new(JurisdictionId.Ch, Cap),
        new(JurisdictionId.Ch, ReducedRate),
        new(JurisdictionId.Ch, ReducedCap),
        new(JurisdictionId.Ch, TravelMax),
    ];

    protected override LineDraft Evaluate(PersonContext person) =>
        ProfessionalCosts.Employed(person, Employment.EmployedMain, () => Stay(person));

    private static LineDraft Stay(PersonContext context)
    {
        var person = context.Person;
        var scope = context.Scope;
        if (!Conditions.YesOrUnknown(person.WeeklyStay))
        {
            return LineDraft.NotApplicable;
        }

        // Verpflegung: Tage am Arbeitsort mal Ansatz, höchstens der Jahresbetrag; gekürzt, wenn eine Hauptmahlzeit verbilligt
        // ist (BKV Art. 12 Abs. 2; EFD-VO Art. 9 Abs. 2 und Anhang Ziffer 1 Bst. b).
        var reduced = person.MealSubsidy.ValueOrNull == true;
        var rate = context.Number(reduced ? ReducedRate : Rate);
        var cap = context.Number(reduced ? ReducedCap : Cap);
        var days = ProfessionalCosts.DaysAtWork(person);
        decimal? meals = person.MealSubsidy.IsUnknown ? null : days * rate;
        var mealsCapped = meals is { } m && cap is { } c ? Math.Min(m, c) : (decimal?)null;

        // Unterkunft: die Kosten eines Zimmers (BKV Art. 12 Abs. 3; EFD-VO Art. 9 Abs. 3).
        var lodging = person.WeeklyStayAccommodation.ValueOrNull == Accommodation.Room ? person.WeeklyStayRent.ValueOrNull : null;

        // Heimkehr und Fahrten am Arbeitsort, bis zum Höchstbetrag der Fahrkosten (BKV Art. 12 Abs. 4; EFD-VO Art. 9 Abs. 4).
        var travelMax = context.Number(TravelMax);
        var travel = person.WeeklyStayTravelCosts.ValueOrNull;
        var travelCapped = travel is { } t && travelMax is { } tm ? Math.Min(t, tm) : (decimal?)null;

        var sum = mealsCapped + lodging + travelCapped;
        var calculation = sum is { } total
            ? Values.Calculation(
                reduced ? "summe_gekuerzt" : "summe",
                Values.Of("tage", days, Unit.Days),
                Values.Of("ansatz", rate, Unit.ChfPerDay),
                Values.Chf("jahresbetrag", cap),
                Values.Chf("verpflegung", mealsCapped),
                Values.Chf("unterkunft", lodging),
                Values.Chf("heimkehr", travel),
                Values.Chf("hoechstbetrag_fahrkosten", travelMax),
                Values.Chf("kosten", total))
            : Values.Calculation(
                "berechnungsweise",
                Values.Of("ansatz", context.Number(Rate), Unit.ChfPerDay),
                Values.Chf("jahresbetrag", context.Number(Cap)),
                Values.Of("ansatz_gekuerzt", context.Number(ReducedRate), Unit.ChfPerDay),
                Values.Chf("jahresbetrag_gekuerzt", context.Number(ReducedCap)),
                Values.Chf("hoechstbetrag_fahrkosten", travelMax));
        var computable = !person.MealSubsidy.IsUnknown && person.WeeklyStayAccommodation.ValueOrNull == Accommodation.Room;
        var draft = LineDraft.Likely(null, sum, calculation) with
        {
            Pending = PendingAmount.Of(
                [person.WeeklyStayRent, person.WeeklyStayTravelCosts],
                (computable && days is null, "person.workdays", scope),
                (computable && !person.WeeklyStayRent.IsAnswered, "person.weekly_stay_rent", scope),
                (computable && !person.WeeklyStayTravelCosts.IsAnswered, "person.weekly_stay_travel_costs", scope)),
        };

        // Kanton: Die Wegleitung gewährt die Verpflegung nur ohne Kochgelegenheit (Frage 3) und nennt auch ein Studio oder eine
        // Einzimmerwohnung (Entscheidungsprotokoll vom 2026-12-10). Beides ergibt «Bitte prüfen» ohne abziehbaren Betrag (K3).
        if (context.IsCanton)
        {
            draft = person.WeeklyStayKitchen switch
            {
                { IsUnknown: true } => draft.Open("person.weekly_stay_kitchen", scope),
                var kitchen when kitchen.ValueOrNull == true => draft.Check("bitte_pruefen_kochgelegenheit"),
                _ => draft,
            };
            draft = person.WeeklyStayAccommodation switch
            {
                { IsUnknown: true } => draft.Open("person.weekly_stay_accommodation", scope),
                var accommodation when accommodation.ValueOrNull == Accommodation.Studio => draft.Check("bitte_pruefen_unterkunft"),
                _ => draft,
            };
        }

        return person.WeeklyStay.IsUnknown ? draft.Open("person.weekly_stay", scope) : draft;
    }
}
