using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules.Berufskosten;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Zweiverdienerabzug (abzuege.md, Abschnitt G; Entscheidungsprotokoll vom 2026-12-12, Task 2.5): für Ehegatten, die beide
/// unabhängig voneinander ein Erwerbseinkommen erzielen oder bei denen eine Person im Beruf oder Betrieb der anderen
/// mitarbeitet. Beim Kanton ein Prozentsatz des Erwerbseinkommens beider bis zum Höchstbetrag und nicht mehr als das
/// kleinere massgebende Erwerbseinkommen; beim Bund ein Prozentsatz des niedrigeren massgebenden Erwerbseinkommens zwischen
/// Mindest- und Höchstbetrag. Die Steuerverwaltung gewährt ihn von Amtes wegen.
/// </summary>
internal sealed class ZweiverdienerabzugRule : HouseholdRule
{
    private const string Percent = "zweiverdienerabzug.prozent";
    private const string Minimum = "zweiverdienerabzug.min";
    private const string Maximum = "zweiverdienerabzug.max";
    private const string CooperationMessage = "bitte_pruefen_mitarbeit";
    private const string BuyInMessage = "bitte_pruefen_einkauf_kanton";

    public override string Id => "zweiverdienerabzug";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. new[] { "household.marital_status", "person.spouse_business", "person.spouse_business_wage" }
            .Concat(EarnedIncome.InputFields)
            .Distinct(),
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Percent),
        new(JurisdictionId.Be, Maximum),
        new(JurisdictionId.Ch, Percent),
        new(JurisdictionId.Ch, Minimum),
        new(JurisdictionId.Ch, Maximum),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;
        var married = Conditions.Is(profile.MaritalStatus, MaritalStatus.Married);
        if (married == false || profile.Persons.Count < 2)
        {
            return LineDraft.NotApplicable;
        }

        var persons = profile.Persons;
        bool?[] earns = [EarnedIncome.Earns(persons[0]), EarnedIncome.Earns(persons[1])];
        bool?[] cooperates = [Cooperates(persons[0]), Cooperates(persons[1])];
        var twoIncomes = Conditions.And(earns[0], earns[1]);
        var cooperation = Conditions.Or(cooperates[0], cooperates[1]);
        if (Conditions.Or(twoIncomes, cooperation) == false)
        {
            return LineDraft.NotApplicable;
        }

        // Mit Mitarbeit gilt beim Kanton die Grenze beim kleineren Erwerbseinkommen nicht, beim Bund erhält jeder Ehegatte die
        // Hälfte des gemeinsamen Einkommens aus selbständiger Erwerbstätigkeit (StG Art. 38 Abs. 2 Bst. b; DBG Art. 33 Abs. 2).
        var withCooperation = cooperation == true || (cooperation is null && twoIncomes == false);
        var income = EarnedIncome.Of(profile, household.Parameters);
        var draft = household.IsCanton
            ? Canton(household, income, withCooperation)
            : Federal(household, income, withCooperation);
        if (!draft.Applies)
        {
            return draft;
        }

        if (cooperation == true)
        {
            // TaxBear kann nicht beurteilen, ob die Mitarbeit regelmässig und beträchtlich ist; der Betrag bleibt.
            return Open(draft.Check(CooperationMessage, keepDeductible: true), married);
        }

        for (var index = 0; index < 2; index++)
        {
            var scope = Scope.Person(index + 1);
            var person = persons[index];
            if (twoIncomes is null && earns[index] is null)
            {
                draft = person.Employment.IsUnknown ? draft.Open("person.employment", scope) : draft;
                draft = person.ReplacementIncome.IsUnknown ? draft.Open("person.replacement_income", scope) : draft;
            }

            if (cooperation is null && cooperates[index] is null)
            {
                draft = person.SpouseBusiness.IsUnknown
                    ? draft.Open("person.spouse_business", scope)
                    : draft.Open("person.spouse_business_wage", scope);
            }
        }

        return Open(draft, married);
    }

    /// <summary>
    /// Arbeitet die Person ohne Lohn im Beruf, Geschäft oder Betrieb des Ehegatten mit, oder sind beide gemeinsam selbständig
    /// erwerbstätig? Mit Lohn ist es eine Anstellung.
    /// </summary>
    private static bool? Cooperates(PersonAnswers person) => person.SpouseBusiness.State switch
    {
        AnswerState.Unknown => null,
        AnswerState.Answered when person.SpouseBusiness.Value => person.SpouseBusinessWage.State switch
        {
            AnswerState.Unknown => null,
            AnswerState.Answered when person.SpouseBusinessWage.Value => false,
            _ => true,
        },
        _ => false,
    };

    private static LineDraft Open(LineDraft draft, bool? married) =>
        married is null ? draft.Open("household.marital_status", Scope.Household) : draft;

    private static LineDraft Canton(HouseholdContext household, EarnedIncome income, bool withCooperation)
    {
        var percent = household.Number(Percent);
        var maximum = household.Number(Maximum);
        if (percent is not { } p || maximum is not { } max)
        {
            return LineDraft.Automatic(maximum, null, null);
        }

        var total = income.Gross(0).Plus(income.Gross(1));
        var basis = total.Map(amount => Math.Min(amount * p / 100, max), max);
        var deduction = basis;
        var buyInMatters = false;
        if (!withCooperation)
        {
            // Nicht mehr als das kleinere massgebende Erwerbseinkommen (StG Art. 38 Abs. 2 Bst. a). Ob ein Einkauf in die
            // Pensionskasse davon abgeht, sagen die Quellen verschieden (Frage 30).
            var earned = new[] { Earned(income, 0), Earned(income, 1) };
            Interval[] amounts = [income.BuyIn(0, JurisdictionId.Be), income.BuyIn(1, JurisdictionId.Be)];
            deduction = Interval.Min(basis, Interval.Min(earned[0], earned[1]));
            var withBuyIn = Interval.Min(basis, Interval.Min(earned[0].Minus(amounts[0]), earned[1].Minus(amounts[1])));

            // Der Einkauf ändert den Abzug, wenn er grösser als 0 sein und das Erwerbseinkommen der Person unter den Abzug
            // senken kann. Die Grenzen mit und ohne Einkauf zu vergleichen reicht nicht: Sind Kosten ohne Höchstbetrag offen,
            // ist die untere Grenze schon offen (Plan 002, Entscheidungsprotokoll vom 2026-12-21, Task 002/4.5).
            for (var index = 0; index < amounts.Length; index++)
            {
                var lowest = earned[index].Minus(amounts[index]).Low;
                if (amounts[index].High is null or > 0 && (lowest is null || deduction.High is null || lowest < deduction.High))
                {
                    buyInMatters = true;
                }
            }

            if (buyInMatters)
            {
                deduction = new Interval(withBuyIn.Low, deduction.High);
            }
        }

        if (deduction.High is { } high && high <= 0)
        {
            return LineDraft.NotApplicable;
        }

        var value = deduction.Value;
        var calculation = (value, total.Value, basis.Value) switch
        {
            ({ } d, { } t, { } b) when d == b => Values.Calculation(
                "kanton",
                Values.Of("prozent", p, Unit.Percent),
                Values.Chf("einkommen", t),
                Values.Chf("maximum", max),
                Values.Chf("abzug", d)),
            ({ } d, { } t, _) => Values.Calculation(
                "kanton_kleineres",
                Values.Of("prozent", p, Unit.Percent),
                Values.Chf("einkommen", t),
                Values.Chf("maximum", max),
                Values.Chf("kleineres", d),
                Values.Chf("abzug", d)),
            _ => Values.Calculation(
                withCooperation ? "kanton_mitarbeit_berechnungsweise" : "kanton_berechnungsweise",
                Values.Of("prozent", p, Unit.Percent),
                Values.Chf("maximum", max)),
        };

        var draft = LineDraft.Automatic(max, value, calculation);
        if (!buyInMatters)
        {
            return draft;
        }

        bool?[] buyIns = [income.BuysIn(0), income.BuysIn(1)];
        if (buyIns.Contains(true))
        {
            return draft.Check(BuyInMessage);
        }

        // Ist offen, ob sich jemand eingekauft hat, bleibt die Antwort offen (Plan 002, Entscheidungsprotokoll vom 2026-12-21,
        // Task 002/4.5).
        for (var index = 0; index < buyIns.Length; index++)
        {
            if (buyIns[index] is null)
            {
                draft = draft.Open("person.pension_buy_in", Scope.Person(index + 1));
            }
        }

        return draft;
    }

    private static LineDraft Federal(HouseholdContext household, EarnedIncome income, bool withCooperation)
    {
        var percent = household.Number(Percent);
        var minimum = household.Number(Minimum);
        var maximum = household.Number(Maximum);
        if (percent is not { } p || minimum is not { } min || maximum is not { } max)
        {
            return LineDraft.Automatic(maximum, null, null);
        }

        var lower = Interval.Min(Federal(income, 0, withCooperation), Federal(income, 1, withCooperation));
        var deduction = lower.Map(amount => ProfessionalCosts.FlatRate(amount, p, min, max), max);
        if (deduction.High is { } high && high <= 0)
        {
            return LineDraft.NotApplicable;
        }

        var calculation = (lower.Value, deduction.Value) switch
        {
            ({ } l, { } d) when l < min => Values.Calculation(
                "bund_unter_minimum",
                Values.Chf("niedrigeres", l),
                Values.Chf("minimum", min),
                Values.Chf("abzug", d)),
            ({ } l, { } d) => Values.Calculation(
                "bund",
                Values.Of("prozent", p, Unit.Percent),
                Values.Chf("niedrigeres", l),
                Values.Chf("minimum", min),
                Values.Chf("maximum", max),
                Values.Chf("abzug", d)),
            _ => Values.Calculation(
                "bund_berechnungsweise",
                Values.Of("prozent", p, Unit.Percent),
                Values.Chf("minimum", min),
                Values.Chf("maximum", max)),
        };

        return LineDraft.Automatic(max, deduction.Value, calculation);
    }

    /// <summary>Massgebendes Erwerbseinkommen beim Kanton: ohne den Einkauf in die Pensionskasse.</summary>
    private static Interval Earned(EarnedIncome income, int index) =>
        income.Gross(index).Minus(income.Costs(index, JurisdictionId.Be));

    /// <summary>Massgebendes Erwerbseinkommen beim Bund, mit Mitarbeit mit der Hälfte des gemeinsamen Einkommens.</summary>
    private static Interval Federal(EarnedIncome income, int index, bool withCooperation)
    {
        var gross = withCooperation
            ? income.OtherThanSelfEmployment(index).Plus(income.SelfEmployment(0).Plus(income.SelfEmployment(1)).Times(0.5m))
            : income.Gross(index);
        return gross.Minus(income.Costs(index, JurisdictionId.Ch)).Minus(income.BuyIn(index, JurisdictionId.Ch));
    }
}
