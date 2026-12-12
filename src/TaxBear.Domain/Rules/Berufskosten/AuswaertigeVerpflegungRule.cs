using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Auswärtige Verpflegung, inkl. Schicht- und Nachtarbeit (abzuege.md, Abschnitt A; Entscheidungsprotokoll vom 2026-12-12,
/// Task 2.3): Pauschale je Arbeitstag am Arbeitsort, höchstens der Jahresbetrag; bei verbilligter Verpflegung die halben
/// Ansätze.
/// </summary>
internal sealed class AuswaertigeVerpflegungRule : PersonRule
{
    private const string Rate = "verpflegung.pauschale_tag";
    private const string Cap = "verpflegung.pauschale_jahr";
    private const string ReducedRate = "verpflegung.pauschale_tag_verbilligt";
    private const string ReducedCap = "verpflegung.pauschale_jahr_verbilligt";
    private const string PriceLimit = "verpflegung.preisgrenze_mahlzeit";

    public override string Id => "auswaertige-verpflegung";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.employment",
        "person.spouse_business",
        "person.spouse_business_wage",
        "person.weekly_stay",
        "person.workdays",
        "person.home_office_days",
        "person.meals_away",
        "person.shift_work",
        "person.staggered_hours",
        "person.meal_subsidy",
        "person.meal_price",
        "person.meal_expenses_paid",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Rate),
        new(JurisdictionId.Be, Cap),
        new(JurisdictionId.Be, ReducedRate),
        new(JurisdictionId.Be, ReducedCap),
        new(JurisdictionId.Ch, Rate),
        new(JurisdictionId.Ch, Cap),
        new(JurisdictionId.Ch, ReducedRate),
        new(JurisdictionId.Ch, ReducedCap),
        new(JurisdictionId.Ch, PriceLimit),
    ];

    protected override LineDraft Evaluate(PersonContext person) =>
        ProfessionalCosts.Employed(person, Employment.EmployedMain, () => Meals(person));

    private static LineDraft Meals(PersonContext context)
    {
        var person = context.Person;
        var scope = context.Scope;

        // Nicht zusätzlich zum Wochenaufenthalt (BKV Art. 12 Abs. 2; EFD-VO Art. 6 Abs. 6); kein Abzug, wenn Spesen die
        // Kosten abgelten (WL 2025, S. 180).
        if (person.WeeklyStay.ValueOrNull == true || person.MealExpensesPaid.ValueOrNull == true)
        {
            return LineDraft.NotApplicable;
        }

        // Eine Hauptmahlzeit nicht zu Hause, durchgehende Schicht- oder Nachtarbeit oder gestaffelte Arbeitszeit mit beiden
        // Hauptmahlzeiten (BKV Art. 8 Abs. 1 und 5; EFD-VO Art. 6 Abs. 1 und 4).
        var fulfilled = person.MealsAway.ValueOrNull == true
            || person.ShiftWork.ValueOrNull == true
            || person.StaggeredHours.ValueOrNull == StaggeredHours.BothMeals;
        var unknown = new[]
        {
            (Field: "person.meals_away", person.MealsAway.IsUnknown),
            (Field: "person.shift_work", person.ShiftWork.IsUnknown),
            (Field: "person.staggered_hours", person.StaggeredHours.IsUnknown),
        }.Where(answer => answer.IsUnknown).Select(answer => answer.Field).ToList();

        // Gestaffelte Arbeitszeit mit nur einer Hauptmahlzeit: Die Wegleitung des Kantons lässt sie genügen, die
        // Verordnungen nicht (Entscheidungsprotokoll vom 2026-12-10).
        var oneMeal = context.IsCanton && person.StaggeredHours.ValueOrNull == StaggeredHours.OneMeal;
        if (!fulfilled && unknown.Count == 0 && !oneMeal)
        {
            return LineDraft.NotApplicable;
        }

        // Bund: kein Abzug, wenn die Hauptmahlzeit höchstens die Preisgrenze der Wegleitung 2a kostet (Ziffer 10).
        var price = person.MealPrice.ValueOrNull;
        if (context.IsFederal && price is { } federalPrice && federalPrice <= context.Number(PriceLimit))
        {
            return LineDraft.NotApplicable;
        }

        var draft = Amount(context);
        if (!fulfilled)
        {
            draft = unknown.Count > 0
                ? unknown.Aggregate(draft, (line, field) => line.Open(field, scope))
                : draft.Check("bitte_pruefen_unregelmaessige_arbeitszeit");
        }

        // Kanton: Seine Quellen nennen keinen Preis; die Grenze des Bundes führt zu «Bitte prüfen» (Entscheidungsprotokoll vom
        // 2026-12-12). Der Parameter des Bundes erscheint nicht unter den genutzten Parametern der Zeile des Kantons.
        if (context.IsCanton && price is { } cantonPrice && cantonPrice <= context.Parameters.Number(new ParameterRef(JurisdictionId.Ch, PriceLimit)))
        {
            draft = draft.Check("bitte_pruefen_preis_mahlzeit");
        }

        // Ohne Preis ist offen, ob die Grenze greift: beim Bund als Bedingung, beim Kanton für den Hinweis.
        if (person.MealPrice.IsUnknown)
        {
            draft = draft.Open("person.meal_price", scope);
        }

        if (person.MealExpensesPaid.IsUnknown)
        {
            draft = draft.Open("person.meal_expenses_paid", scope);
        }

        return person.WeeklyStay.IsUnknown ? draft.Open("person.weekly_stay", scope) : draft;
    }

    /// <summary>Tage am Arbeitsort mal Ansatz, höchstens der Jahresbetrag; ohne Tage oder bei offener Verbilligung ohne Betrag.</summary>
    private static LineDraft Amount(PersonContext context)
    {
        var subsidy = context.Person.MealSubsidy;
        var reduced = subsidy.ValueOrNull == true;
        var rate = context.Number(reduced ? ReducedRate : Rate);
        var cap = context.Number(reduced ? ReducedCap : Cap);
        var days = ProfessionalCosts.DaysAtWork(context.Person);
        if (subsidy.IsUnknown || days is not { } d || rate is not { } r || cap is not { } c)
        {
            return LineDraft.Likely(null, null, MethodOf(context));
        }

        var amount = Math.Min(d * r, c);
        return LineDraft.Likely(amount, amount, Values.Calculation(
            reduced ? "tage_verbilligt" : "tage",
            Values.Of("tage", d, Unit.Days),
            Values.Of("ansatz", r, Unit.ChfPerDay),
            Values.Chf("betrag", d * r),
            Values.Chf("jahresbetrag", c)));
    }

    private static Calculation? MethodOf(PersonContext context) => Values.Calculation(
        "berechnungsweise",
        Values.Of("ansatz", context.Number(Rate), Unit.ChfPerDay),
        Values.Chf("jahresbetrag", context.Number(Cap)),
        Values.Of("ansatz_verbilligt", context.Number(ReducedRate), Unit.ChfPerDay),
        Values.Chf("jahresbetrag_verbilligt", context.Number(ReducedCap)));
}
