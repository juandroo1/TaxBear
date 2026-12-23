using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Kosten der Kinderdrittbetreuung (abzuege.md, Abschnitte I und J; Entscheidungsprotokoll vom 2026-12-13, Task 2.6): je Kind
/// unter der Altersgrenze, das bei der Person lebt oder abwechselnd bei beiden Eltern, die selbst getragenen Kosten der
/// Drittbetreuung samt den Anteilen der Ferienbetreuung und einer Nanny bzw. eines Au-pairs, bis zum Höchstbetrag.
/// Erwerbstätig, in Ausbildung oder erwerbsunfähig sein müssen die Person, bei Ehepaaren beide und im Konkubinat mit einem
/// gemeinsamen Kind auch die Partnerin oder der Partner. Teilen sich die Eltern die Kosten, zeigt die Zeile beim Kanton den
/// Höchstbetrag ohne abziehbaren Betrag (Frage 25) und beim Bund «Bitte prüfen» ohne Beträge (Frage 12).
/// </summary>
internal sealed class KinderdrittbetreuungRule : ChildRule
{
    private const string Max = "kinderdrittbetreuung.max";
    private const string AgeLimit = "kinderdrittbetreuung.alter_unter";
    private const string NannyPercent = "kinderdrittbetreuung.nanny_anteil";
    private const string HolidayPercent = "kinderdrittbetreuung.ferien_anteil_prozent";
    private const string HolidayPerWeek = "kinderdrittbetreuung.ferien_max_woche";
    private const string HolidayPerDay = "kinderdrittbetreuung.ferien_max_tag";

    private const string AgeMessage = "bitte_pruefen_altersgrenze";
    private const string SplitMessage = "bitte_pruefen_aufteilung_bund";
    private const string CustodyMessage = "bitte_pruefen_konkubinat_sorge_bund";
    private const string UnemployedMessage = "bitte_pruefen_arbeitslos_weiterbildung_bund";
    private const string NannyMessage = "bitte_pruefen_nanny_mehrere_kinder";

    private static readonly string[] Keys = [Max, AgeLimit, NannyPercent, HolidayPercent, HolidayPerWeek, HolidayPerDay];

    public override string Id => "kinderdrittbetreuung";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "household.children",
        "household.living_arrangement",
        "household.partner_situation",
        "household.nanny",
        "household.nanny_net_wage",
        "person.employment",
        "person.in_education",
        "person.unemployed",
        "person.unable_to_work",
        "person.unable_to_care",
        "child.birth_year",
        "child.other_parent",
        "child.custody",
        "child.lives_with",
        "child.maintenance",
        "child.childcare",
        "child.childcare_amount",
        "child.holiday_care",
        "child.holiday_care_amount",
        "child.holiday_care_weeks",
        "child.holiday_care_days",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        .. Keys.Select(key => new ParameterRef(JurisdictionId.Be, key)),
        .. Keys.Select(key => new ParameterRef(JurisdictionId.Ch, key)),
    ];

    protected override LineDraft Evaluate(ChildContext context)
    {
        var child = context.Child;
        var scope = context.Scope;
        var findings = new ChildFindings();

        if (context.Number(AgeLimit) is not { } ageLimit || !Young(context, ageLimit, findings) || !AtHome(child, scope, findings))
        {
            return LineDraft.NotApplicable;
        }

        // Kosten der Drittbetreuung oder der Ferienbetreuung.
        var care = Conditions.Holds(child.Childcare);
        var holiday = Conditions.Holds(child.HolidayCare);
        switch (Conditions.Or(care, holiday))
        {
            case false:
                return LineDraft.NotApplicable;
            case null:
                Open(findings, care, "child.childcare", scope);
                Open(findings, holiday, "child.holiday_care", scope);
                break;
        }

        // «Nicht gefragt» heisst: kein anderer Elternteil, mit dem die Person die Kosten teilt (Entscheidungsprotokoll vom
        // 2026-12-12, Zuordnung, Einzelheiten 1).
        OtherParent? other = child.OtherParent.State switch
        {
            AnswerState.Answered => child.OtherParent.Value,
            AnswerState.Unknown => null,
            _ => OtherParent.None,
        };
        if (other is null)
        {
            findings.Open("child.other_parent", scope);
        }

        var notCommon = other is OtherParent.SeparateHousehold or OtherParent.None;
        if ((notCommon && !WithCustody(context, findings)) || !Parents(context, other == OtherParent.Partner, findings))
        {
            return LineDraft.NotApplicable;
        }

        // Die Nanny bzw. das Au-pair zählt zur Drittbetreuung. Betreut sie mehrere Kinder, für die der Abzug in Frage kommt,
        // ist ihr Anteil je Kind offen (Frage 32). Ist offen, ob es sie gibt, und kommen mehrere Kinder in Frage, bleibt die
        // Antwort offen (Plan 002, Entscheidungsprotokoll vom 2026-12-21, Task 002/4.5).
        var nanny = care == true ? Conditions.Holds(context.Profile.Nanny) : false;
        var (sure, possible) = nanny != false ? NannyChildren(context, ageLimit) : (0, 0);
        if (nanny == true && sure > 1)
        {
            findings.Check(NannyMessage);
        }
        else if (nanny is null && sure + possible > 1)
        {
            findings.Open("household.nanny", Scope.Household);
        }

        var shared = Shared(context, other, findings);
        var draft = findings.ApplyTo(shared ?? Whole(context, care, holiday, nanny, sure + possible > 1));

        // Der Berechnungsweg endet mit dem abziehbaren Betrag; bei «Bitte prüfen» zeigt die Zeile ihn nicht (K3). Der Hinweis
        // zur Aufteilung nennt keinen und bleibt.
        return draft.Status == Applicability.NeedsCheck && shared is null ? draft with { Calculation = null } : draft;
    }

    /// <summary>
    /// Unter der Altersgrenze; im Jahr, in dem das Kind sie erreicht, «Bitte prüfen» (Frage 14). Jahrgang «nicht gefragt» gilt
    /// als minderjährig, hier also als unter der Altersgrenze.
    /// </summary>
    private static bool Young(ChildContext context, decimal ageLimit, ChildFindings findings)
    {
        var age = context.Child.AgeIn(context.TaxYear);
        if (age.IsUnknown)
        {
            findings.Open("child.birth_year", context.Scope);
            return true;
        }

        if (!age.IsAnswered || age.Value < ageLimit)
        {
            return true;
        }

        if (age.Value > ageLimit)
        {
            return false;
        }

        findings.Check(AgeMessage);
        return true;
    }

    /// <summary>Das Kind lebt bei der Person oder abwechselnd bei beiden Eltern; «nicht gefragt» heisst bei der Person.</summary>
    private static bool AtHome(ChildAnswers child, Scope scope, ChildFindings findings)
    {
        if (child.LivesWith.IsUnknown)
        {
            findings.Open("child.lives_with", scope);
            return true;
        }

        return !child.LivesWith.IsAnswered || child.LivesWith.Value is LivesWith.Me or LivesWith.Alternating;
    }

    /// <summary>
    /// Im Konkubinat mit einem Kind, das nicht gemeinsam ist, nur mit elterlicher Sorge, allein oder gemeinsam (TaxInfo
    /// «Kinderdrittbetreuungskosten», Ziffer 3.3; KS 30, Ziffer 8.4.3). Elterliche Sorge «nicht gefragt» gilt als gemeinsam.
    /// </summary>
    private static bool WithCustody(ChildContext context, ChildFindings findings)
    {
        var custody = context.Child.Custody;
        var concubinage = Conditions.Is(context.Profile.LivingArrangement, LivingArrangement.Concubinage);
        bool? withoutCustody = custody.State switch
        {
            AnswerState.Answered => custody.Value == Custody.OtherParent,
            AnswerState.Unknown => null,
            _ => false,
        };

        switch (Conditions.And(concubinage, withoutCustody))
        {
            case true:
                return false;
            case null:
                Open(findings, concubinage, "household.living_arrangement", Scope.Household);
                Open(findings, withoutCustody, "child.custody", context.Scope);
                break;
        }

        return true;
    }

    /// <summary>
    /// Erwerbstätig, in Ausbildung oder erwerbsunfähig sein müssen die Person, bei Ehepaaren beide und im Konkubinat mit einem
    /// gemeinsamen Kind auch die Partnerin oder der Partner (TaxInfo «Kinderdrittbetreuungskosten», Ziffern 1, 3.1 und 3.3;
    /// KS 30, Ziffern 8.3, 8.4.2 und 8.4.3). Wer nur arbeitslos ist, erfüllt die Bedingung beim Kanton nicht; beim Bund
    /// «Bitte prüfen» (Frage 12).
    /// </summary>
    private static bool Parents(ChildContext context, bool partner, ChildFindings findings)
    {
        var profile = context.Profile;
        if (profile.Persons.Count == 0)
        {
            return false;
        }

        var statuses = profile.Persons
            .Select((person, index) => PersonStatus(context, person, Scope.Person(index + 1), findings))
            .ToList();
        if (partner)
        {
            statuses.Add(PartnerStatus(context, findings));
        }

        if (statuses.Contains(Status.NotFulfilled))
        {
            return false;
        }

        if (statuses.Contains(Status.Unemployed))
        {
            findings.Check(UnemployedMessage);
        }

        return true;
    }

    /// <summary>
    /// Erwerbstätig, in Ausbildung oder erwerbsunfähig; beim Bund zählt die Erwerbsunfähigkeit nur, wenn die Person das Kind
    /// deshalb auch nicht betreuen kann (KS 30, Ziffer 8.3).
    /// </summary>
    private static Status PersonStatus(ChildContext context, PersonAnswers person, Scope scope, ChildFindings findings)
    {
        var work = Conditions.Includes(person.Employment, EarnedIncome.Work);
        var education = Conditions.Holds(person.InEducation);
        var unableToWork = Conditions.Holds(person.UnableToWork);
        var unableToCare = Conditions.Holds(person.UnableToCare);
        var unable = context.IsFederal ? Conditions.And(unableToWork, unableToCare) : unableToWork;

        switch (Conditions.Or(Conditions.Or(work, education), unable))
        {
            case true:
                return Status.Fulfilled;
            case null:
                Open(findings, work, "person.employment", scope);
                Open(findings, education, "person.in_education", scope);
                if (unable is null)
                {
                    Open(findings, unableToWork, "person.unable_to_work", scope);
                    Open(findings, context.IsFederal ? unableToCare : false, "person.unable_to_care", scope);
                }

                return Status.Unclear;
        }

        if (context.IsCanton)
        {
            return Status.NotFulfilled;
        }

        switch (Conditions.Holds(person.Unemployed))
        {
            case true:
                return Status.Unemployed;
            case false:
                return Status.NotFulfilled;
            default:
                findings.Open("person.unemployed", scope);
                return Status.Unclear;
        }
    }

    private static Status PartnerStatus(ChildContext context, ChildFindings findings)
    {
        var situation = context.Profile.PartnerSituation;
        if (situation.IsUnknown)
        {
            findings.Open("household.partner_situation", Scope.Household);
            return Status.Unclear;
        }

        var flags = situation.IsAnswered ? situation.Value : PartnerSituation.None;
        var unable = Has(flags, PartnerSituation.UnableToWork) && (context.IsCanton || Has(flags, PartnerSituation.UnableToCare));
        if (Has(flags, PartnerSituation.Employed | PartnerSituation.InEducation) || unable)
        {
            return Status.Fulfilled;
        }

        return context.IsFederal && Has(flags, PartnerSituation.Unemployed) ? Status.Unemployed : Status.NotFulfilled;
    }

    /// <summary>
    /// Teilen sich die Eltern die Kosten (getrennte Haushalte, das Kind lebt abwechselnd bei beiden; Konkubinat mit einem
    /// gemeinsamen Kind), ist der abziehbare Betrag offen: Beim Kanton kann jeder Elternteil die Hälfte der Kosten abziehen,
    /// zusammen höchstens den Höchstbetrag (Frage 25 a); beim Bund weicht das KS 30 ab (Frage 12). Sonst <c>null</c>.
    /// </summary>
    private static LineDraft? Shared(ChildContext context, OtherParent? other, ChildFindings findings)
    {
        var alternating = context.Child.LivesWith.ValueOrNull == LivesWith.Alternating;
        if (!(other == OtherParent.Partner || (other == OtherParent.SeparateHousehold && alternating)))
        {
            return null;
        }

        if (context.IsCanton)
        {
            // Jeder Elternteil kann die Hälfte der Kosten abziehen, beide zusammen höchstens den Höchstbetrag (TaxInfo
            // «Kinderdrittbetreuungskosten», Ziffern 3.2 und 3.3). Der Höchstbetrag steht deshalb nur im Berechnungsweg, nicht
            // als Betrag dieser Person (Entscheidungsprotokoll vom 2026-12-22, Task 6.4d).
            return LineDraft.Likely(null, null, Values.Calculation("aufteilung", Values.Chf("hoechstbetrag", context.Number(Max)))) with
            {
                Pending = PendingAmount.Of([context.Child.ChildcareAmount, context.Child.HolidayCareAmount]),
            };
        }

        if (other == OtherParent.Partner)
        {
            CohabitingFederal(context, findings);
        }
        else
        {
            findings.Check(SplitMessage);
        }

        return LineDraft.Likely(null, null, null);
    }

    /// <summary>
    /// Bund, Konkubinat mit einem gemeinsamen Kind: Mit gemeinsamer elterlicher Sorge oder Kinderalimenten teilt das KS 30 die
    /// Kosten anders als MB 12 und TaxInfo; mit alleiniger elterlicher Sorge ohne Kinderalimente kann nur der Elternteil mit
    /// der Sorge sie abziehen (KS 30, Ziffern 8.4.3 und 8.4.4). Sorge «nicht gefragt» gilt als gemeinsam, Unterhalt als keiner.
    /// </summary>
    private static void CohabitingFederal(ChildContext context, ChildFindings findings)
    {
        var child = context.Child;
        bool? joint = child.Custody.State switch
        {
            AnswerState.Answered => child.Custody.Value == Custody.Joint,
            AnswerState.Unknown => null,
            _ => true,
        };
        bool? alimony = child.Maintenance.State switch
        {
            AnswerState.Answered => child.Maintenance.Value is Maintenance.ByMe or Maintenance.ToMe,
            AnswerState.Unknown => null,
            _ => false,
        };

        switch (Conditions.Or(joint, alimony))
        {
            case true:
                findings.Check(SplitMessage);
                break;
            case false:
                findings.Check(CustodyMessage);
                break;
            default:
                Open(findings, joint, "child.custody", context.Scope);
                Open(findings, alimony, "child.maintenance", context.Scope);
                break;
        }
    }

    /// <summary>
    /// Die Kosten trägt die Person allein: Drittbetreuung, Anteil der Ferienbetreuung und Anteil der Nanny bzw. des Au-pairs,
    /// abziehbar bis zum Höchstbetrag (TaxInfo «Kinderdrittbetreuungskosten», Ziffern 4.1 und 4.2). Mit Ferienbetreuung oder
    /// Nanny zeigt die Zeile den Berechnungsweg.
    /// </summary>
    private static LineDraft Whole(ChildContext context, bool? care, bool? holiday, bool? nanny, bool sharedNanny)
    {
        var child = context.Child;
        var max = context.Number(Max);
        decimal? childcare = care switch
        {
            true => child.ChildcareAmount.ValueOrNull,
            false => 0,
            null => null,
        };
        decimal? holidayPart = holiday switch
        {
            true => HolidayPart(context),
            false => 0,
            null => null,
        };
        decimal? nannyPart = nanny switch
        {
            true when !sharedNanny => context.Profile.NannyNetWage.ValueOrNull * context.Number(NannyPercent) / 100,
            false => 0,
            _ => null,
        };

        var costs = childcare + holidayPart + nannyPart;
        var deductible = costs is { } total && max is { } cap ? Math.Min(total, cap) : (decimal?)null;
        var calculation = holiday == true || nanny == true
            ? Values.Calculation(
                "anteile",
                Values.Chf("betreuung", childcare),
                Values.Chf("ferien", holidayPart),
                Values.Chf("nanny", nannyPart),
                Values.Chf("kosten", costs),
                Values.Chf("hoechstbetrag", max),
                Values.Chf("abzug", deductible))
            : null;

        // Betreut eine Nanny vielleicht mehrere Kinder, ist ihr Anteil je Kind offen; dann rechnet TaxBear auch mit weiteren
        // Beträgen nicht.
        var solvable = !(nanny == true && sharedNanny);
        return LineDraft.Likely(max, deductible, calculation) with
        {
            Pending = PendingAmount.Of(
                [child.ChildcareAmount, child.HolidayCareAmount],
                (solvable && care is null, "child.childcare", context.Scope),
                (solvable && holiday is null, "child.holiday_care", context.Scope),
                (solvable && care == true && !child.ChildcareAmount.IsAnswered, "child.childcare_amount", context.Scope),
                (solvable && holiday == true && !child.HolidayCareAmount.IsAnswered, "child.holiday_care_amount", context.Scope),
                (solvable && holiday == true && (child.HolidayCareWeeks.IsUnknown || (child.HolidayCareWeeks.IsNotAsked && child.HolidayCareDays.IsNotAsked)), "child.holiday_care_weeks", context.Scope),
                (solvable && holiday == true && child.HolidayCareDays.IsUnknown, "child.holiday_care_days", context.Scope),
                (solvable && nanny is null, "household.nanny", Scope.Household),
                (solvable && nanny == true && !context.Profile.NannyNetWage.IsAnswered, "household.nanny_net_wage", Scope.Household)),
        };
    }

    /// <summary>
    /// Anteil der Ferienbetreuung: ein Prozentsatz der Kosten, höchstens ein Betrag je Woche und je einzelnen Wochentag
    /// (TaxInfo «Kinderdrittbetreuungskosten», Ziffer 4.2). Wochen oder Tage «nicht gefragt» zählen als keine; sind beide
    /// nicht gefragt oder ist eine Antwort «weiss nicht», ist der Anteil offen.
    /// </summary>
    private static decimal? HolidayPart(ChildContext context)
    {
        var child = context.Child;
        var percent = context.Number(HolidayPercent);
        var perWeek = context.Number(HolidayPerWeek);
        var perDay = context.Number(HolidayPerDay);
        var weeks = child.HolidayCareWeeks;
        var days = child.HolidayCareDays;
        if (!child.HolidayCareAmount.IsAnswered || weeks.IsUnknown || days.IsUnknown || (weeks.IsNotAsked && days.IsNotAsked))
        {
            return null;
        }

        var cap = ((weeks.ValueOrNull ?? 0) * perWeek) + ((days.ValueOrNull ?? 0) * perDay);
        return child.HolidayCareAmount.Value * percent / 100 is { } share && cap is { } limit ? Math.Min(share, limit) : null;
    }

    /// <summary>
    /// Kinder mit Drittbetreuung, für die der Abzug in Frage kommt: nicht über der Altersgrenze und nicht nur beim anderen
    /// Elternteil oder anderswo lebend. <c>Possible</c> zählt die Kinder, bei denen die Drittbetreuung «weiss nicht» ist.
    /// </summary>
    private static (int Sure, int Possible) NannyChildren(ChildContext context, decimal ageLimit)
    {
        var sure = 0;
        var possible = 0;
        foreach (var child in context.Profile.Children)
        {
            var age = child.AgeIn(context.TaxYear);
            if ((age.IsAnswered && age.Value > ageLimit) || child.LivesWith.ValueOrNull is LivesWith.OtherParent or LivesWith.Elsewhere)
            {
                continue;
            }

            switch (Conditions.Holds(child.Childcare))
            {
                case true:
                    sure++;
                    break;
                case null:
                    possible++;
                    break;
            }
        }

        return (sure, possible);
    }

    private static bool Has(PartnerSituation flags, PartnerSituation any) => (flags & any) != 0;

    /// <summary>Eine Bedingung ist «weiss nicht»: die Antwort bleibt offen.</summary>
    private static void Open(ChildFindings findings, bool? condition, string field, Scope scope)
    {
        if (condition is null)
        {
            findings.Open(field, scope);
        }
    }

    /// <summary>Wer die Bedingung zur Erwerbstätigkeit erfüllt.</summary>
    private enum Status
    {
        Fulfilled,

        /// <summary>Nur arbeitslos: beim Bund «Bitte prüfen».</summary>
        Unemployed,

        NotFulfilled,

        /// <summary>Offen wegen «weiss nicht»; die offenen Antworten stehen schon in den Funden.</summary>
        Unclear,
    }
}
