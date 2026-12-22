using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// Beiträge einer Person an die Säule 3a im Steuerjahr (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom 2026-12-12,
/// Task 2.4): Berechtigung, Höchstbetrag und abziehbarer Betrag. Der Einkauf in die Säule 3a prüft damit die Berechtigung
/// und den vollen ordentlichen Beitrag.
/// </summary>
internal static class Pillar3a
{
    public const string MaxWithFund = "saeule3a.max_mit_pk";
    public const string MaxWithoutFund = "saeule3a.max_ohne_pk";
    public const string PercentWithoutFund = "saeule3a.prozent_ohne_pk";
    public const string YearsAfterReferenceAge = "saeule3a.jahre_nach_referenzalter";

    private const string WageNote = "hinweis_lohn_ohne_pensionskasse";
    private const string LossMessage = "bitte_pruefen_verlust";
    private const string DeadlineMessage = "bitte_pruefen_frist_referenzalter";
    private const string PensionerMessage = "bitte_pruefen_rente_vor_referenzalter";
    private const string SpouseBusinessMessage = "bitte_pruefen_mitarbeit_ehegatte";

    private const Employment Wage = Employment.EmployedMain | Employment.EmployedSide;
    private const Employment SelfEmployment = Employment.SelfEmployedMain | Employment.SelfEmployedSide;

    /// <summary>Die Felder, die <see cref="Contribution"/> liest.</summary>
    public static IReadOnlyList<string> InputFields { get; } =
    [
        "household.persons",
        "person.pillar_3a",
        "person.pillar_3a_amount",
        "person.employment",
        "person.replacement_income",
        "person.self_employment_income",
        "person.pension_fund",
        "person.pension_fund_change",
        "person.reference_age_year",
        "person.spouse_business",
        "person.spouse_business_wage",
    ];

    private enum Period
    {
        /// <summary>Vor dem Referenzalter oder im Jahr, in dem die Person es erreicht; auch «nicht gefragt».</summary>
        Before,

        /// <summary>Nach dem Jahr des Referenzalters, innerhalb der Frist.</summary>
        After,

        /// <summary>Das letzte Jahr der Frist nach dem Referenzalter.</summary>
        LastYear,

        /// <summary>Nach der Frist, oder der Parameter für die Frist hat keinen Wert.</summary>
        Over,

        Unknown,
    }

    /// <summary>
    /// Betrifft der Text für «Bitte prüfen» die Berechtigung? Nur die Rente der Pensionskasse vor dem Referenzalter betrifft
    /// allein den Höchstbetrag.
    /// </summary>
    public static bool ConcernsEntitlement(MessageRef message) => message.Key != PensionerMessage;

    /// <summary>Die Zeile der Säule 3a für eine Person bei einer Steuerhoheit.</summary>
    public static LineDraft Contribution(PersonContext context) =>
        Conditions.YesOrUnknown(context.Person.Pillar3a) ? Regular(context, context.Person.Pillar3a.IsUnknown) : LineDraft.NotApplicable;

    /// <summary>
    /// Ist die Person im Steuerjahr sicher zu Beiträgen berechtigt, gleich ob sie Beiträge geleistet hat? Berechtigt wie bei
    /// der Zeile, ohne offene Antwort, ohne «Bitte prüfen» zur Berechtigung und nicht nach dem Jahr, in dem sie das
    /// Referenzalter erreicht (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
    /// </summary>
    public static bool SurelyEntitled(PersonContext context)
    {
        var draft = Regular(context, contributionUnknown: false);
        return draft.Applies
            && draft.OpenAnswers.Count == 0
            && !draft.OpenQuestions.Any(ConcernsEntitlement)
            && PeriodOf(context) == Period.Before;
    }

    /// <summary>
    /// Hat die Person im Steuerjahr weniger als den vollen Beitrag einbezahlt, obwohl sie sicher berechtigt war? Ohne Beiträge
    /// immer; mit Beiträgen nur, wenn der Betrag unter einem bestimmten Höchstbetrag liegt (Entscheidungsprotokoll vom
    /// 2026-12-14, Task 4.1b). «Nicht gefragt» zählt wie «Nein».
    /// </summary>
    public static bool HasGap(PersonContext context)
    {
        var person = context.Person;
        if (person.Pillar3a.IsUnknown || !SurelyEntitled(context))
        {
            return false;
        }

        var paid = person.Pillar3aAmount;
        return person.Pillar3a.ValueOrNull != true
            || (paid.IsAnswered && Regular(context, contributionUnknown: false).Limit is { } full && paid.Value < full);
    }

    /// <summary>Die Zeile, wie wenn die Person Beiträge geleistet hätte; <paramref name="contributionUnknown"/>: Beiträge «weiss nicht».</summary>
    private static LineDraft Regular(PersonContext context, bool contributionUnknown)
    {
        var person = context.Person;
        var period = PeriodOf(context);
        if (period == Period.Over)
        {
            return LineDraft.NotApplicable;
        }

        // Erwerbstätigkeit oder Erwerbsersatzeinkommen; ab dem Jahr nach dem Referenzalter zählt nur die Erwerbstätigkeit.
        var afterReferenceAge = period is Period.After or Period.LastYear;
        var work = Conditions.Includes(person.Employment, Wage | SelfEmployment);
        var replacement = afterReferenceAge ? false : Conditions.Holds(person.ReplacementIncome);
        var entitled = Conditions.Or(work, replacement);
        if (entitled == false)
        {
            return LineDraft.NotApplicable;
        }

        // Ein Verlust aus selbständiger Erwerbstätigkeit schliesst den Abzug nur aus, wenn kein weiteres Einkommen dazukommt.
        var selfEmployed = Conditions.Includes(person.Employment, SelfEmployment);
        var wage = Conditions.Includes(person.Employment, Wage);
        var income = person.SelfEmploymentIncome;
        var loss = selfEmployed == true && income.IsAnswered && income.Value < 0;
        var otherIncome = Conditions.Or(wage, replacement);
        if (loss && otherIncome == false)
        {
            return LineDraft.NotApplicable;
        }

        var (limit, calculation, pensionerCheck) = Limit(context, period, selfEmployed, wage);
        var paid = person.Pillar3aAmount.ValueOrNull;
        var byPercentage = !Conditions.YesOrUnknown(person.PensionFundChange)
            && person.PensionFund.ValueOrNull is PensionFund.None or PensionFund.Pensioner;
        var onlySelfEmployed = selfEmployed == true && wage == false && Conditions.Holds(person.ReplacementIncome) == false;
        var draft = LineDraft.Likely(limit, paid is { } amount && limit is { } cap ? Math.Min(amount, cap) : null, calculation) with
        {
            // Mit einem Lohn kennt TaxBear das massgebende Einkommen nicht und sagt das (Task 6.4d).
            Notes = limit is null && byPercentage && wage == true ? [new MessageRef(WageNote)] : [],
            Pending = PendingAmount.Of(
                [person.Pillar3aAmount],
                (byPercentage && onlySelfEmployed && !income.IsAnswered, "person.self_employment_income", context.Scope)),
        };
        if (contributionUnknown)
        {
            draft = draft.Open("person.pillar_3a", context.Scope);
        }

        if (work is null && entitled is null)
        {
            draft = draft.Open("person.employment", context.Scope);
        }

        if (replacement is null && (entitled is null || (loss && otherIncome is null)))
        {
            draft = draft.Open("person.replacement_income", context.Scope);
        }

        if (selfEmployed == true && income.IsUnknown)
        {
            draft = draft.Open("person.self_employment_income", context.Scope);
        }

        if (period == Period.Unknown)
        {
            draft = draft.Open("person.reference_age_year", context.Scope);
        }

        if (loss)
        {
            draft = draft.Check(LossMessage);
        }

        if (period == Period.LastYear)
        {
            draft = draft.Check(DeadlineMessage);
        }

        if (pensionerCheck)
        {
            draft = draft.Check(PensionerMessage);
        }

        // Die Bedingung zur Mitarbeit im Geschäft des Ehegatten nennt nur das KS 18a (beim Kanton einseitig).
        return context.IsFederal ? Conditions.SpouseBusiness(context, draft, SpouseBusinessMessage) : draft;
    }

    /// <summary>
    /// Zeitraum zum Referenzalter: Beiträge sind höchstens bis zur Frist nach dem Referenzalter möglich (BVV 3 Art. 7 Abs. 3).
    /// Ohne Wert des Parameters gilt die Frist als abgelaufen, wie ein Mindestalter ohne Wert als nicht erreicht.
    /// </summary>
    private static Period PeriodOf(PersonContext context)
    {
        var years = context.Person.YearsSinceReferenceAgeIn(context.TaxYear);
        if (years.IsUnknown)
        {
            return Period.Unknown;
        }

        if (years.IsNotAsked || years.Value <= 0)
        {
            return Period.Before;
        }

        if (context.Number(YearsAfterReferenceAge) is not { } deadline || years.Value > deadline)
        {
            return Period.Over;
        }

        return years.Value == deadline ? Period.LastYear : Period.After;
    }

    /// <summary>
    /// Höchstbetrag und Berechnungsweg: mit Pensionskasse der kleine Höchstbetrag, ohne Pensionskasse und mit Rente der
    /// Pensionskasse ein Prozentsatz des Erwerbseinkommens bis zum grossen Höchstbetrag (BVV 3 Art. 7 Abs. 1; KS 18a,
    /// Ziffern 5.4, 5.5 und 5.7 Bst. f; TaxInfo «Säule 3a», Ziffer 4.1). Ohne Antwort zur Pensionskasse und bei einem
    /// Wechsel zwischen einer Tätigkeit mit und ohne Pensionskasse nur die Berechnungsweise. Bezieht die Person vor dem
    /// Referenzalter eine Rente der Pensionskasse, sagen die Quellen des Bundes nicht, welcher Höchstbetrag gilt.
    /// </summary>
    private static (decimal? Limit, Calculation? Calculation, bool PensionerCheck) Limit(PersonContext context, Period period, bool? selfEmployed, bool? wage)
    {
        var person = context.Person;
        if (Conditions.YesOrUnknown(person.PensionFundChange))
        {
            return (null, Method(context), false);
        }

        switch (person.PensionFund.ValueOrNull)
        {
            case PensionFund.Member:
                var max = context.Number(MaxWithFund);
                return (max, Values.Calculation("mit_pk", Values.Chf("hoechstbetrag", max)), false);
            case PensionFund.None:
                return Percentage(context, selfEmployed, wage, "ohne_pk");
            case PensionFund.Pensioner when context.IsFederal && period is (Period.Before or Period.Unknown):
                return (null, Method(context), period == Period.Before);
            case PensionFund.Pensioner:
                return Percentage(context, selfEmployed, wage, "rente_pk");
            default:
                return (null, Method(context), false);
        }
    }

    /// <summary>
    /// Prozentsatz des Erwerbseinkommens, höchstens der grosse Höchstbetrag. Bestimmt nur für Selbständige ohne Lohn und ohne
    /// Erwerbsersatzeinkommen: Bei einem Lohn zählt der Bruttolohn nach Abzug der Beiträge an AHV, IV, EO und ALV (KS 18a,
    /// Ziffer 5.5; WL 2026, S. 192), den TaxBear nicht kennt.
    /// </summary>
    private static (decimal? Limit, Calculation? Calculation, bool PensionerCheck) Percentage(PersonContext context, bool? selfEmployed, bool? wage, string textKey)
    {
        var person = context.Person;
        var percent = context.Number(PercentWithoutFund);
        var max = context.Number(MaxWithoutFund);
        var income = person.SelfEmploymentIncome;
        var onlySelfEmployed = selfEmployed == true && wage == false && Conditions.Holds(person.ReplacementIncome) == false;
        if (onlySelfEmployed && income.IsAnswered && income.Value >= 0 && percent is { } p && max is { } m)
        {
            var limit = Math.Min(income.Value * p / 100, m);
            return (limit, Values.Calculation(
                textKey,
                Values.Of("prozent", p, Unit.Percent),
                Values.Chf("einkommen", income.Value),
                Values.Chf("maximum", m),
                Values.Chf("hoechstbetrag", limit)), false);
        }

        return (null, Values.Calculation($"{textKey}_berechnungsweise", Values.Of("prozent", percent, Unit.Percent), Values.Chf("maximum", max)), false);
    }

    /// <summary>Beide Höchstbeträge, wenn offen ist, welcher gilt.</summary>
    private static Calculation? Method(PersonContext context) => Values.Calculation(
        "berechnungsweise",
        Values.Chf("max_mit_pk", context.Number(MaxWithFund)),
        Values.Of("prozent", context.Number(PercentWithoutFund), Unit.Percent),
        Values.Chf("max_ohne_pk", context.Number(MaxWithoutFund)));
}
