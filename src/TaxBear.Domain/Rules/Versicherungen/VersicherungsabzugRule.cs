using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules.Familie;
using TaxBear.Domain.Rules.Vorsorge;

namespace TaxBear.Domain.Rules.Versicherungen;

/// <summary>
/// Versicherungsabzug: Prämien und Zinsen von Sparkapitalien (abzuege.md, Abschnitt C; Entscheidungsprotokoll vom 2026-12-13,
/// Task 2.7). Der Höchstbetrag hängt vom Zivilstand ab und davon, ob der Haushalt Beiträge an die 2. Säule oder die Säule 3a
/// leistet. Beim Kanton gilt mit Vorsorge ein fester Betrag, ohne Vorsorge zählen Prämien und Zinsen, mindestens der feste
/// Betrag (Frage 15); beim Bund zählen immer Prämien und Zinsen bis zum Höchstbetrag. Für Kinder gibt es Zuschläge nach dem
/// Anteil am Kinderabzug, beim Bund auch für unterstützte Personen und Kinder, für die der Unterstützungsabzug gilt
/// (Entscheidungsprotokoll vom 2026-12-13, Task 2.8).
/// </summary>
internal sealed class VersicherungsabzugRule : HouseholdRule
{
    private const string MarriedWith = "versicherungsabzug.verheiratet_mit_vorsorge";
    private const string MarriedWithout = "versicherungsabzug.verheiratet_ohne_vorsorge";
    private const string OthersWith = "versicherungsabzug.uebrige_mit_vorsorge";
    private const string OthersWithout = "versicherungsabzug.uebrige_ohne_vorsorge";
    private const string PerChild = "versicherungsabzug.zuschlag_kind";
    private const string PerSupportedPerson = "versicherungsabzug.zuschlag_unterstuetzte_person";
    private const string OneSpouseMessage = "bitte_pruefen_vorsorge_ein_ehegatte";
    private const string Pillar3aMessage = "bitte_pruefen_saeule_3a";
    private const string ChildDeductionMessage = "bitte_pruefen_kinderabzug";
    private const string SupportMessage = "bitte_pruefen_unterstuetzungsabzug";
    private const string AdultChildMessage = "bitte_pruefen_volljaehriges_kind_bund";
    private const string SupportedPersonMessage = "bitte_pruefen_unterstuetzte_person_bund";

    public override string Id => "versicherungsabzug";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. new[]
        {
            "household.marital_status",
            "household.persons",
            "household.supported_persons",
            "household.insurance_premiums",
            "household.premium_reduction",
            "household.premium_reduction_amount",
            "household.pillar_3b_premiums",
            "household.savings_interest",
            "person.pension_fund",
            "person.pension_buy_in",
            "person.pension_contributions",
        }
            .Concat(Pillar3a.InputFields)
            .Concat(KinderabzugRule.ShareInputs)
            .Concat(SupportDeduction.SupportedPersonFields)
            .Concat(SupportDeduction.ChildFields)
            .Distinct(),
    ];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel die Berechtigung zur Säule 3a, den Anteil am Kinderabzug und den
    /// Unterstützungsabzug bestimmt; sie stehen deshalb auch bei diesem Abzug im Katalog (Entscheidungsprotokoll vom
    /// 2026-12-13, Tasks 2.7 und 2.8).
    /// </summary>
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        .. new[] { JurisdictionId.Be, JurisdictionId.Ch }.SelectMany(jurisdiction => new[]
        {
            MarriedWith,
            MarriedWithout,
            OthersWith,
            OthersWithout,
            PerChild,
            Pillar3a.MaxWithFund,
            Pillar3a.MaxWithoutFund,
            Pillar3a.PercentWithoutFund,
            Pillar3a.YearsAfterReferenceAge,
            ChildAllocation.MajorityAge,
            ChildAllocation.IncomeLimit,
            ChildAllocation.WealthLimit,
        }.Concat(SupportDeduction.Keys).Select(key => new ParameterRef(jurisdiction, key))),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        new(JurisdictionId.Ch, PerSupportedPerson),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;
        var costs = Costs(profile);

        // Beim Bund zählen nur die tatsächlichen Kosten; ohne Kosten gibt es keinen Abzug.
        if (household.IsFederal && costs == 0)
        {
            return LineDraft.NotApplicable;
        }

        var married = Conditions.Is(profile.MaritalStatus, MaritalStatus.Married);
        var provisionFindings = new ChildFindings();
        var provision = Provision(household, provisionFindings, out var oneSpouse);
        var surchargeFindings = new ChildFindings();
        var (children, supported) = Surcharges(household, surchargeFindings);
        var childSurcharges = children > 0 ? household.Number(PerChild) * children : 0;
        var supportedSurcharges = supported > 0 ? household.Number(PerSupportedPerson) * supported : 0;

        // Höchstbetrag ohne Zuschläge nach Zivilstand und Vorsorge; offen, wenn eines davon offen ist (K3). Ohne Vorsorge gilt
        // beim Kanton der feste Betrag als Mindestbetrag (Frage 15).
        decimal? cap = null;
        decimal? floor = null;
        if (married is { } isMarried && provision is { } withProvision)
        {
            cap = household.Number(isMarried
                ? withProvision ? MarriedWith : MarriedWithout
                : withProvision ? OthersWith : OthersWithout);
            floor = household.IsCanton && !withProvision ? household.Number(isMarried ? MarriedWith : OthersWith) : null;
        }

        var limit = cap + childSurcharges + supportedSurcharges;
        decimal? deductible;
        if (household.IsCanton)
        {
            deductible = provision == true
                ? limit
                : costs is { } paid && floor is { } minimum && cap is { } maximum ? Math.Min(Math.Max(paid, minimum), maximum) + childSurcharges : null;
        }
        else
        {
            deductible = costs is { } paid && limit is { } maximum ? Math.Min(paid, maximum) : null;
        }

        var draft = LineDraft.Likely(limit, deductible, null) with
        {
            Pending = PendingAmount.Of(
                [profile.InsurancePremiums, profile.PremiumReductionAmount, profile.Pillar3bPremiums, profile.SavingsInterest],
                (!profile.InsurancePremiums.IsAnswered, "household.insurance_premiums", Scope.Household),
                (Conditions.Holds(profile.PremiumReduction) is null, "household.premium_reduction", Scope.Household),
                (Conditions.Holds(profile.PremiumReduction) == true && !profile.PremiumReductionAmount.IsAnswered, "household.premium_reduction_amount", Scope.Household),
                (!profile.Pillar3bPremiums.IsAnswered, "household.pillar_3b_premiums", Scope.Household),
                (!profile.SavingsInterest.IsAnswered, "household.savings_interest", Scope.Household)),
        };

        // Ist offen, ob die Beträge mit Vorsorge gelten, oder zieht nur ein Ehegatte Vorsorgebeiträge ab, behält der Kanton den
        // festen Betrag (Frage 5); beim Bund hängt der abziehbare Betrag davon ab.
        var keep = household.IsCanton && provision == true;
        draft = provisionFindings.ApplyTo(draft, keep);
        if (oneSpouse)
        {
            draft = draft.Check(OneSpouseMessage, keep);
        }

        draft = surchargeFindings.ApplyTo(draft);
        if (married is null)
        {
            draft = draft.Open("household.marital_status", Scope.Household);
        }

        var zuschlaege = children > 0 || supported > 0 ? Values.Chf("zuschlaege", childSurcharges + supportedSurcharges) : null;
        return draft with
        {
            Calculation = Explain(household.IsCanton, provision, costs, floor, cap, zuschlaege, children > 0, supported > 0, draft.Deductible),
        };
    }

    /// <summary>
    /// Leistet der Haushalt Beiträge an die 2. Säule oder die Säule 3a? Ja, sobald eine Person es tut; nein, wenn keine es tut;
    /// sonst offen. <paramref name="oneSpouse"/>: Eine Person leistet welche, eine andere nicht (Frage 5).
    /// </summary>
    private static bool? Provision(HouseholdContext household, ChildFindings findings, out bool oneSpouse)
    {
        var profile = household.Profile;
        var with = false;
        var without = false;
        var unclear = false;
        for (var index = 0; index < profile.Persons.Count; index++)
        {
            var person = new PersonContext(profile, profile.Persons[index], Scope.Person(index + 1), household.Jurisdiction, household.Parameters);
            var result = WithProvision(person, findings);
            household.Include(person);
            with |= result == true;
            without |= result == false;
            unclear |= result is null;
        }

        oneSpouse = with && without;
        return with ? true : unclear ? null : false;
    }

    /// <summary>
    /// Leistet die Person Beiträge an die 2. Säule oder die Säule 3a: versichert in einer Pensionskasse, Einkauf, eigene
    /// Beiträge oder Säule 3a mit Berechtigung? Wer nur eine Rente der Pensionskasse bezieht, leistet keine. Ist es offen,
    /// sammelt <paramref name="findings"/> die Antworten «weiss nicht» und den Verweis auf die Säule 3a.
    /// </summary>
    private static bool? WithProvision(PersonContext person, ChildFindings findings)
    {
        var answers = person.Person;
        var member = Conditions.Is(answers.PensionFund, PensionFund.Member);
        var buyIn = Conditions.Holds(answers.PensionBuyIn);
        var contributions = Conditions.Holds(answers.PensionContributions);
        var pillar3a = Pillar3a.Contribution(person);
        var entitlementOpen = pillar3a.OpenAnswers.Count > 0 || pillar3a.OpenQuestions.Any(Pillar3a.ConcernsEntitlement);
        bool? thirdPillar = !pillar3a.Applies ? false : entitlementOpen ? null : true;
        var result = Conditions.Or(Conditions.Or(Conditions.Or(member, buyIn), contributions), thirdPillar);
        if (result is not null)
        {
            return result;
        }

        if (member is null)
        {
            findings.Open("person.pension_fund", person.Scope);
        }

        if (buyIn is null)
        {
            findings.Open("person.pension_buy_in", person.Scope);
        }

        if (contributions is null)
        {
            findings.Open("person.pension_contributions", person.Scope);
        }

        if (thirdPillar is null)
        {
            foreach (var answer in pillar3a.OpenAnswers)
            {
                findings.Open(answer.Field, answer.Scope);
            }

            if (pillar3a.OpenQuestions.Any(Pillar3a.ConcernsEntitlement))
            {
                findings.Check(Pillar3aMessage);
            }
        }

        return null;
    }

    /// <summary>
    /// Prämien abzüglich Prämienverbilligung, Prämien der Säule 3b und Zinsen von Sparkapitalien; <c>null</c>, wenn eine der
    /// Angaben fehlt. Eine Prämienverbilligung «nicht gefragt» zählt als keine; ist sie höher als die Prämien, zählen die
    /// Prämien als null. Antworten, die nur den Betrag bestimmen, machen die Zeile nicht zu «Bitte prüfen»
    /// (Entscheidungsprotokoll vom 2026-12-12, Task 2.3).
    /// </summary>
    private static decimal? Costs(TaxpayerProfile profile)
    {
        decimal? reduction = Conditions.Holds(profile.PremiumReduction) switch
        {
            true => profile.PremiumReductionAmount.ValueOrNull,
            false => 0,
            null => null,
        };
        var premiums = profile.InsurancePremiums.ValueOrNull - reduction;
        return premiums is { } borne ? Math.Max(borne, 0) + profile.Pillar3bPremiums.ValueOrNull + profile.SavingsInterest.ValueOrNull : null;
    }

    /// <summary>
    /// Zuschläge in Einheiten von <c>zuschlag_kind</c> und <c>zuschlag_unterstuetzte_person</c>: je Kind nach dem Anteil am
    /// Kinderabzug der Steuerhoheit, beim Bund auch je unterstützte Person und je Kind, für die der Unterstützungsabzug gilt
    /// (DBG Art. 33 Abs. 1bis Bst. b). Wo der Zuschlag offen ist, zählt der höchstmögliche, und <paramref name="findings"/>
    /// sammelt die Hinweise.
    /// </summary>
    private static (decimal Children, int Supported) Surcharges(HouseholdContext household, ChildFindings findings)
    {
        var profile = household.Profile;
        decimal children = 0;
        var supported = 0;
        for (var index = 0; index < profile.Children.Count; index++)
        {
            var context = new ChildContext(profile, profile.Children[index], Scope.Child(index + 1), household.Jurisdiction, TaxKind.Income, household.Parameters);
            var allocation = new ChildFindings();
            var share = KinderabzugRule.Share(context, allocation);
            var both = ChildAllocation.BothContribute(context);
            household.Include(context);
            if (share == 0)
            {
                // Ohne Kinderabzug zählt der Unterstützungsabzug: Beim Kanton gibt er für ein volljähriges Kind, für das beide
                // Eltern Beiträge leisten, den halben Zuschlag (StG Art. 40 Abs. 9), beim Bund den Zuschlag für unterstützte
                // Personen, für ein gemeinsames volljähriges Kind mit dem Nachweis der Prämien (KS 30, Ziffer 14.10.2).
                if ((household.IsCanton && !both) || SupportDeduction.ForChild(household, index) is not { Applies: true } support)
                {
                    continue;
                }

                var open = support.Status == Applicability.NeedsCheck;
                if (household.IsCanton)
                {
                    if (open)
                    {
                        findings.Check(SupportMessage);
                    }

                    children += 0.5m;
                    continue;
                }

                if (both)
                {
                    findings.Check(AdultChildMessage);
                }

                if (open)
                {
                    findings.Check(SupportedPersonMessage);
                }

                supported++;
                continue;
            }

            findings.Add(allocation, _ => ChildDeductionMessage);
            if (share is null)
            {
                findings.Check(ChildDeductionMessage);
            }

            if (both)
            {
                // Hat der andere Elternteil den Unterstützungsabzug, beim Kanton je der halbe Zuschlag (StG Art. 40 Abs. 9);
                // ob er ihn hat, ist offen, also höchstens der ganze. Beim Bund erhalten beide Eltern den Zuschlag, wenn sie
                // die Prämien für das Kind nachweisen (KS 30, Ziffer 14.10.2).
                findings.Check(household.IsCanton ? SupportMessage : AdultChildMessage);
            }

            children += share ?? 1;
        }

        // Unterstützte Personen erhöhen den Abzug nur beim Bund, wenn der Unterstützungsabzug für sie gilt.
        if (household.IsFederal)
        {
            for (var index = 0; index < profile.SupportedPersons.Count; index++)
            {
                var support = SupportDeduction.ForSupportedPerson(household, index);
                if (!support.Applies)
                {
                    continue;
                }

                if (support.Status == Applicability.NeedsCheck)
                {
                    findings.Check(SupportedPersonMessage);
                }

                supported++;
            }
        }

        return (children, supported);
    }

    /// <summary>
    /// Der Berechnungsweg; ohne abziehbaren Betrag nur die Berechnungsweise, die es mit Vorsorge beim Kanton nicht gibt.
    /// </summary>
    private static Calculation? Explain(bool canton, bool? provision, decimal? costs, decimal? floor, decimal? cap, CalculationValue? zuschlaege, bool withChildren, bool withSupported, decimal? deductible)
    {
        var values = new List<CalculationValue?>();
        string key;
        if (canton && provision == true)
        {
            if (deductible is null)
            {
                return null;
            }

            key = "fest";
        }
        else
        {
            key = canton
                ? deductible is null ? "ohne_vorsorge_berechnungsweise" : "ohne_vorsorge"
                : deductible is null ? "berechnungsweise" : "kosten";
            if (deductible is not null)
            {
                values.Add(Values.Chf("kosten", costs));
            }

            if (canton)
            {
                values.Add(Values.Chf("mindestbetrag", floor));
            }

            values.Add(Values.Chf("hoechstbetrag", cap));
        }

        if (withChildren || withSupported)
        {
            values.Add(zuschlaege);
        }

        if (deductible is not null)
        {
            values.Add(Values.Chf("abzug", deductible));
        }

        key += withChildren ? "_kinder" : string.Empty;
        key += withSupported ? "_unterstuetzte" : string.Empty;
        return Values.Calculation(key, [.. values]);
    }
}
