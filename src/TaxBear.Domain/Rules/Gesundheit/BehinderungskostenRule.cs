using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules.Familie;

namespace TaxBear.Domain.Rules.Gesundheit;

/// <summary>
/// Behinderungsbedingte Kosten (abzuege.md, Abschnitt D; Entscheidungsprotokoll vom 2026-12-13, Task 2.7): je Person mit
/// Behinderung und je Kind mit Kinderabzug die Pauschale oder die tatsächlichen Kosten, je nachdem, was höher ist; ohne
/// Selbstbehalt und ohne Höchstbetrag. Zu den tatsächlichen Kosten zählen die Heimkosten abzüglich einer Pauschale für die
/// Lebenshaltungskosten. Für unterstützte Personen zählen die Kosten, soweit sie den Unterstützungsabzug übersteigen
/// (Entscheidungsprotokoll vom 2026-12-13, Task 2.8). Wo die Quellen den Betrag offen lassen, «Bitte prüfen» ohne Betrag.
/// <para>
/// Ab 2027 gilt beim Bund das KS 11a (Entscheidungsprotokoll vom 2026-12-23, Task 2.12): andere Merkmale, die Pauschalen nur
/// noch mit Hilflosenentschädigung, ohne sie je eine für Dolmetschdienste und für Transporte, und kein Betrag für die
/// Lebenshaltungskosten im Heim. Der Kanton rechnet weiter nach TaxInfo, mit einem Hinweis, wo das KS 11a zu einem anderen
/// Ergebnis führt. Die Regel erkennt es am Parameter der Sehschärfe.
/// </para>
/// </summary>
internal sealed class BehinderungskostenRule : HouseholdRule
{
    private const string Minutes = "behinderung.pflegeminuten_tag";
    private const string Hearing = "behinderung.hoerverlust_db";
    private const string Vision = "behinderung.sehrest_prozent";
    private const string LivingOne = "behinderung.heim_lebenshaltung_eine_person";
    private const string LivingBoth = "behinderung.heim_lebenshaltung_beide_ehegatten";
    private const string HelplessLight = "behinderung.pauschale_he_leicht";
    private const string HelplessMedium = "behinderung.pauschale_he_mittel";
    private const string HelplessSevere = "behinderung.pauschale_he_schwer";
    private const string DialysisFlat = "behinderung.pauschale_dialyse";
    private const string DeafFlat = "behinderung.pauschale_gehoerlos";
    private const string DeafDecibel = "behinderung.gehoerlos_db";
    private const string BlindFlat = "behinderung.pauschale_blind";
    private const string BlindVision = "behinderung.blind_sehrest_prozent";
    private const string VisualAcuity = "behinderung.visus_unter";
    private const string VisualField = "behinderung.gesichtsfeld_grad";
    private const string InterpreterFlat = "behinderung.pauschale_dolmetscher";
    private const string TransportFlat = "behinderung.pauschale_transport";
    private const string LevelMessage = "bitte_pruefen_pflegestufe";
    private const string BlindMessage = "bitte_pruefen_blind_bund";
    private const string AdultChildMessage = "bitte_pruefen_pauschale_volljaehriges_kind_bund";
    private const string DisabilityMessage = "bitte_pruefen_behinderung";
    private const string SeveralMessage = "bitte_pruefen_mehrere_pauschalen";
    private const string HomeChildMessage = "bitte_pruefen_heim_kind";
    private const string SupportedMessage = "bitte_pruefen_unterstuetzte_person";
    private const string HigherSupportMessage = "bitte_pruefen_leistungen_hoeher";
    private const string ChildDeductionMessage = "bitte_pruefen_kinderabzug";
    private const string HalfMessage = "bitte_pruefen_pauschale_halber_kinderabzug";
    private const string HomeFederalMessage = "bitte_pruefen_heim_bund";
    private const string FlatAndCostsMessage = "bitte_pruefen_pauschale_und_kosten_bund";
    private const string BothFlatsMessage = "bitte_pruefen_dolmetsch_und_transport_bund";
    private const string CircularMessage = "bitte_pruefen_kreisschreiben_11a";

    /// <summary>Prozent Sehrest je Visus: 5 Prozent entsprechen 0.05 (TaxInfo «Behinderungsbedingte Kosten», Ziffer 2.1); kein Wert des Steuerrechts.</summary>
    private const decimal PercentPerVisus = 100;

    /// <summary>Felder, die nur das KS 11a braucht.</summary>
    private static readonly string[] CircularFields = ["visual_field", "interpreter_services", "medical_visits"];

    private static readonly string[] HealthFields =
    [
        "disability_benefits",
        "helplessness_allowance",
        "care",
        "care_level",
        "care_minutes",
        "hearing_loss",
        "residual_vision",
        "dialysis",
        "disability_costs",
        "disability_costs_amount",
        "nursing_home_costs",
        "nursing_home_disability",
    ];

    /// <summary>Parameter, die der Bund nur nach KS 11 nutzt (2026), der Kanton immer.</summary>
    private static readonly string[] TaxInfoKeys = [Vision, LivingOne, LivingBoth, DialysisFlat, DeafFlat, BlindFlat, BlindVision];

    /// <summary>Parameter, die der Bund nur nach KS 11a nutzt (ab 2027).</summary>
    private static readonly string[] CircularKeys = [VisualAcuity, VisualField, InterpreterFlat, TransportFlat];

    private static readonly string[] Keys =
    [
        Minutes,
        KrankheitskostenRule.LevelWithoutDisability,
        Hearing,
        HelplessLight,
        HelplessMedium,
        HelplessSevere,
        DeafDecibel,
        .. TaxInfoKeys,
        ChildAllocation.MajorityAge,
        ChildAllocation.IncomeLimit,
        ChildAllocation.WealthLimit,
    ];

    public override string Id => "behinderungskosten";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. new[] { "household.persons", "household.supported_persons", "supported_person.disability_costs_amount" }
            .Concat(HealthFields.Concat(CircularFields).Select(field => "person." + field))
            .Concat(HealthFields.Concat(CircularFields).Select(field => "child." + field))
            .Concat(KinderabzugRule.ShareInputs)
            .Concat(SupportDeduction.SupportedPersonFields)
            .Distinct(),
    ];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel den Anteil am Kinderabzug und den Unterstützungsabzug bestimmt; sie stehen
    /// deshalb auch bei diesem Abzug im Katalog (Entscheidungsprotokoll vom 2026-12-13, Tasks 2.7 und 2.8).
    /// </summary>
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        .. new[] { JurisdictionId.Be, JurisdictionId.Ch }.SelectMany(jurisdiction => Keys.Concat(SupportDeduction.Keys).Select(key => new ParameterRef(jurisdiction, key))),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        .. CircularKeys.Select(key => new ParameterRef(JurisdictionId.Ch, key)),
    ];

    /// <summary>Beim Bund die Merkmale und Pauschalen nach KS 11 (2026) oder nach KS 11a (ab 2027).</summary>
    public override IReadOnlyCollection<RuleVariant> Variants { get; } =
    [
        new(new(JurisdictionId.Ch, Vision), [], [.. TaxInfoKeys.Select(key => new ParameterRef(JurisdictionId.Ch, key))]),
        new(
            new(JurisdictionId.Ch, VisualAcuity),
            [.. CircularFields.SelectMany(field => new[] { "person." + field, "child." + field })],
            [.. CircularKeys.Select(key => new ParameterRef(JurisdictionId.Ch, key))]),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var circular = new Circular11A(household.Offers(Id, new(JurisdictionId.Ch, VisualAcuity)));
        var draft = Evaluate(household, circular);
        if (!circular.CantonDiffers)
        {
            return draft;
        }

        // Auch ohne Abzug nach TaxInfo: Das KS 11a käme zu einem, z. B. mit der Pauschale für Transporte.
        return (draft.Applies ? draft : LineDraft.Likely(null, null, Values.Calculation("berechnungsweise"))).Advise(CircularMessage);
    }

    private static LineDraft Evaluate(HouseholdContext household, Circular11A circular)
    {
        var profile = household.Profile;
        var findings = new ChildFindings();
        var people = new List<Share>();
        var amounts = new List<Answer<decimal>>();
        var missing = new List<(bool IsMissing, string Field, Scope Scope)>();
        for (var index = 0; index < profile.Persons.Count; index++)
        {
            var person = Assess(household, profile.Persons[index].Health, "person", Scope.Person(index + 1), false, null, 1, circular, findings);
            if (person is { } relevant)
            {
                people.Add(relevant);
                Collect(profile.Persons[index].Health, "person", Scope.Person(index + 1), relevant);
            }
        }

        for (var index = 0; index < profile.Children.Count; index++)
        {
            var child = profile.Children[index];
            var context = new ChildContext(profile, child, Scope.Child(index + 1), household.Jurisdiction, TaxKind.Income, household.Parameters);
            var allocation = new ChildFindings();
            var share = KinderabzugRule.Share(context, allocation);
            ChildAllocation.Eligible(context, new ChildFindings(), out var stage);
            household.Include(context);

            // Kinder ohne Kinderabzug zählen nicht (KS 11, Ziffer 5.2.1).
            if (share == 0)
            {
                continue;
            }

            var own = new ChildFindings();
            if (Assess(household, child.Health, "child", context.Scope, true, stage, share, circular, own) is not { } relevant)
            {
                continue;
            }

            findings.Add(allocation, _ => ChildDeductionMessage);
            if (share is null)
            {
                findings.Check(ChildDeductionMessage);
            }

            findings.Add(own, message => message);
            people.Add(relevant);
            Collect(child.Health, "child", context.Scope, relevant);
        }

        // Eingetragene Kosten und die Beträge, die für die Berechnung noch fehlen; die Heimkosten eines Kindes rechnet TaxBear nie.
        void Collect(HealthAnswers health, string kind, Scope scope, Share share)
        {
            amounts.Add(health.DisabilityCostsAmount);
            amounts.Add(health.NursingHomeCosts);
            missing.Add((share.Costs is null && Conditions.Holds(health.DisabilityCosts) == true && !health.DisabilityCostsAmount.IsAnswered, $"{kind}.disability_costs_amount", scope));
            missing.Add((share.Home is null && kind == "person" && Conditions.Is(health.Care, CareSetting.NursingHome) == true && !health.NursingHomeCosts.IsAnswered, "person.nursing_home_costs", scope));
        }

        var supported = Supported(household, findings);
        if (people.Count == 0 && !supported.Relevant && !circular.IsOpen)
        {
            return LineDraft.NotApplicable;
        }

        var method = Values.Calculation("berechnungsweise");
        var homes = people.Where(person => person.Home > 0).ToList();
        var living = homes.Count switch
        {
            0 => 0,
            1 => household.Number(LivingOne),
            _ => household.Number(LivingBoth),
        };
        if (!findings.IsClear || living is null || supported.Total is null
            || people.Any(person => person.Flat is null || person.Costs is null || person.Home is null))
        {
            return findings.ApplyTo(LineDraft.Likely(null, null, method) with { Pending = PendingAmount.Of(amounts, missing) });
        }

        var others = people.Count == 0 ? LineDraft.NotApplicable : Amount(people, homes, living.Value);
        if (supported.Total is not > 0)
        {
            return others;
        }

        // Unterstützte Personen: nur tatsächliche Kosten, also ohne Höchstbetrag (K1).
        var abzug = (others.Deductible ?? 0) + supported.Total.Value;
        return LineDraft.Likely(null, abzug, others.Applies
            ? Values.Calculation(
                "mit_unterstuetzten",
                Values.Chf("uebrige", others.Deductible),
                Values.Chf("unterstuetzte", supported.Total),
                Values.Chf("abzug", abzug))
            : Values.Calculation(
                "unterstuetzte",
                Values.Chf("kosten", supported.Costs),
                Values.Chf("unterstuetzungsabzug", supported.Deductions),
                Values.Chf("abzug", abzug)));
    }

    /// <summary>
    /// Behinderungsbedingte Kosten unterstützter Personen, soweit sie den Unterstützungsabzug der Steuerhoheit übersteigen
    /// (TaxInfo «Behinderungsbedingte Kosten», Ziffer 2.2), wenn die Leistungen nicht höher sind als die Kosten oder fehlen;
    /// sind sie höher, «Bitte prüfen» (Frage 39). Gilt der Unterstützungsabzug nicht, zählen die Kosten nicht; ist er offen,
    /// «Bitte prüfen». <c>Costs</c> und <c>Deductions</c> summieren nur Personen, deren Kosten den Abzug übersteigen.
    /// </summary>
    private static SupportedCosts Supported(HouseholdContext household, ChildFindings findings)
    {
        var profile = household.Profile;
        var relevant = false;
        decimal costs = 0;
        decimal deductions = 0;
        decimal? total = 0;
        for (var index = 0; index < profile.SupportedPersons.Count; index++)
        {
            var person = profile.SupportedPersons[index];
            var amount = person.DisabilityCostsAmount;
            if (!amount.IsUnknown && amount.ValueOrNull is not > 0)
            {
                continue;
            }

            var support = SupportDeduction.ForSupportedPerson(household, index);
            if (!support.Applies)
            {
                continue;
            }

            relevant = true;
            if (support.Status == Applicability.NeedsCheck)
            {
                findings.Check(SupportedMessage);
                continue;
            }

            if (amount.IsUnknown)
            {
                findings.Open("supported_person.disability_costs_amount", Scope.SupportedPerson(index + 1));
                continue;
            }

            if (person.Support.IsAnswered && person.Support.Value > amount.Value)
            {
                findings.Check(HigherSupportMessage);
                continue;
            }

            if (support.Limit is not { } deduction)
            {
                total = null;
                continue;
            }

            if (amount.Value > deduction)
            {
                costs += amount.Value;
                deductions += deduction;
                total += amount.Value - deduction;
            }
        }

        return new SupportedCosts(relevant, costs, deductions, total);
    }

    /// <summary>
    /// Je Person die Pauschale oder die tatsächlichen Kosten, je nachdem, was höher ist. Sind beide Ehegatten mit Behinderung
    /// im Heim, gilt die Pauschale für Lebenshaltungskosten für beide zusammen (TaxInfo «Aufenthalt in einem Alters- oder
    /// Pflegeheim», Ziffer 3); dann vergleicht TaxBear die Summen der beiden.
    /// </summary>
    private static LineDraft Amount(List<Share> people, List<Share> homes, decimal living)
    {
        var flats = people.Sum(person => person.Flat!.Value);
        var costs = people.Sum(person => person.Costs!.Value);
        var homeCosts = homes.Sum(person => person.Home!.Value);
        var deductedLiving = Math.Min(living, homeCosts);
        decimal total;
        if (homes.Count > 1)
        {
            var couple = Math.Max(homes.Sum(person => person.Flat!.Value), homes.Sum(person => person.Costs!.Value) + homeCosts - deductedLiving);
            total = couple + people.Where(person => person.Home == 0).Sum(person => Math.Max(person.Flat!.Value, person.Costs!.Value));
        }
        else
        {
            total = people.Sum(person => Math.Max(
                person.Flat!.Value,
                person.Costs!.Value + (person.Home > 0 ? person.Home.Value - deductedLiving : 0)));
        }

        if (total <= 0)
        {
            return LineDraft.NotApplicable;
        }

        // Nur Pauschalen: Sie sind der Höchstbetrag (K1); mit tatsächlichen Kosten gibt es keinen.
        var actual = costs + homeCosts - deductedLiving;
        var abzug = Values.Chf("abzug", total);
        if (costs == 0 && homeCosts == 0)
        {
            return LineDraft.Likely(total, total, Values.Calculation("pauschale", abzug));
        }

        var calculation = flats > 0
            ? Values.Calculation("pauschale_kosten", Values.Chf("pauschalen", flats), Values.Chf("kosten", actual), abzug)
            : homeCosts == 0
                ? Values.Calculation("kosten", abzug)
                : costs == 0
                    ? Values.Calculation("heim", Values.Chf("heimkosten", homeCosts), Values.Chf("lebenshaltung", deductedLiving), abzug)
                    : Values.Calculation("kosten_heim", Values.Chf("kosten", costs), Values.Chf("heimkosten", homeCosts), Values.Chf("lebenshaltung", deductedLiving), abzug);
        return LineDraft.Likely(null, total, calculation);
    }

    /// <summary>
    /// Pauschale, tatsächliche Kosten und Heimkosten einer Person oder eines Kindes; <c>null</c>, wenn es nichts abzuziehen und
    /// nichts zu prüfen gibt. <paramref name="stage"/> ist die Altersstufe eines Kindes, <c>null</c>, wenn sie offen ist;
    /// <paramref name="share"/> der Anteil am Kinderabzug, bei Personen 1. Hinweise kommen nur zu <paramref name="findings"/>,
    /// wenn es etwas abzuziehen oder zu prüfen gibt.
    /// </summary>
    private static Share? Assess(HouseholdContext household, HealthAnswers health, string kind, Scope scope, bool isChild, ChildStage? stage, decimal? share, Circular11A circular, ChildFindings findings)
    {
        var local = new ChildFindings();
        var federal11A = circular.Applies && household.IsFederal;

        // Merkmale, mit denen eine Person in jedem Fall als behindert gilt (KS 11, Ziffer 4.1; WL 2026, S. 205 und 206; TaxInfo
        // «Behinderungsbedingte Kosten», Ziffer 2.1); im Heim zählt die Pflegestufe (Frage 6).
        var allowance = health.HelplessnessAllowance;
        bool? helpless = allowance.State switch
        {
            AnswerState.Answered => allowance.Value != HelplessnessAllowance.None,
            AnswerState.Unknown => null,
            _ => false,
        };
        var minutes = household.Number(Minutes);
        var bySpitex = Conditions.Is(health.Care, CareSetting.Spitex);
        var moreMinutes = Conditions.And(bySpitex, Conditions.MoreThan(health.CareMinutes, minutes));
        var spitex = federal11A ? moreMinutes : Conditions.And(bySpitex, Conditions.AtLeast(health.CareMinutes, minutes));
        var inHome = Conditions.Is(health.Care, CareSetting.NursingHome);
        var threshold = household.Number(KrankheitskostenRule.LevelWithoutDisability);
        bool? aboveLevel = inHome != true ? inHome
            : health.CareLevel.IsAnswered && threshold is { } level ? health.CareLevel.Value > level
            : null;
        var hearing = Conditions.AtLeast(health.HearingLoss, household.Number(Hearing));
        var vision = federal11A
            ? VisionBelow(health, household.Number(VisualAcuity), household.Number(VisualField))
            : Conditions.AtMost(health.ResidualVision, household.Number(Vision));

        // Die Dialyse nennt nur das KS 11, bei den Pauschalen; nach KS 11a gilt sie nicht in jedem Fall als Behinderung.
        var dialysis = federal11A ? false : Conditions.Holds(health.Dialysis);
        var disabled = new[] { Conditions.Holds(health.DisabilityBenefits), helpless, spitex, aboveLevel, hearing, vision, dialysis }
            .Aggregate((bool?)false, Conditions.Or);

        // Heimkosten zählen über der Pflegestufe ohne Behinderung, darunter nur, wenn der Aufenthalt direkt auf eine
        // Behinderung zurückgeht (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 3).
        bool? homeCounts = inHome == true && aboveLevel == false ? Conditions.Holds(health.NursingHomeDisability) : aboveLevel;
        if (inHome == true && aboveLevel is null)
        {
            local.Check(LevelMessage);
        }

        var hasCosts = Conditions.Holds(health.DisabilityCosts);
        decimal? costs = hasCosts switch
        {
            true => health.DisabilityCostsAmount.ValueOrNull,
            false => 0,
            null => null,
        };
        bool anyFlat;
        var flat = federal11A
            ? CircularFlat(household, health, kind, scope, isChild, stage, share, hasCosts, local, out anyFlat)
            : Flat(household, health, isChild, stage, share, local, out anyFlat);
        var canton11A = circular.Applies && household.IsCanton;
        if (canton11A && FlatDiffers(household, health) && !(isChild && stage is ChildStage.MajorityYear or ChildStage.Adult))
        {
            circular.CantonDiffers = true;
        }

        // Ist die Antwort offen, kann der Hinweis auf das KS 11a noch dazukommen, auch ohne Abzug nach TaxInfo.
        if (canton11A && HelplessFlat(health.HelplessnessAllowance.ValueOrNull ?? HelplessnessAllowance.None) is null)
        {
            if (health.InterpreterServices.IsUnknown)
            {
                findings.Open($"{kind}.interpreter_services", scope);
                circular.IsOpen = true;
            }

            if (health.MedicalVisits.IsUnknown)
            {
                findings.Open($"{kind}.medical_visits", scope);
                circular.IsOpen = true;
            }
        }

        // Ohne Merkmal, aber mit Kosten: Ob die Person als behindert gilt, kann TaxBear nicht sagen.
        if (disabled == false)
        {
            if (hasCosts != true && homeCounts != true && !(federal11A && anyFlat))
            {
                if (hasCosts == false)
                {
                    return null;
                }

                // Offen nur vor dem Ende des Fragebogens; mit «Ja» wäre zu prüfen, ob die Person als behindert gilt.
                findings.Open($"{kind}.disability_costs", scope);
                return new Share(null, null, null);
            }

            CompareFeatures();
            local.Check(DisabilityMessage);
            findings.Add(local, message => message);
            return new Share(null, null, null);
        }

        if (!anyFlat && hasCosts == false && homeCounts == false)
        {
            return null;
        }

        CompareFeatures();

        if (disabled is null)
        {
            OpenFeatures(health, kind, scope, federal11A, local);
        }
        else if (inHome is null)
        {
            // Ob Heimkosten zählen, hängt vom Heimaufenthalt ab.
            local.Open($"{kind}.care", scope);
        }

        if (hasCosts is null)
        {
            local.Open($"{kind}.disability_costs", scope);
        }

        if (inHome == true && aboveLevel == false && health.NursingHomeDisability.IsUnknown)
        {
            local.Open($"{kind}.nursing_home_disability", scope);
        }

        // Für die Heimkosten eines Kindes nennen die Quellen keine Pauschale für die Lebenshaltungskosten.
        decimal? home = homeCounts switch
        {
            false => 0,
            true when !isChild && !federal11A => health.NursingHomeCosts.ValueOrNull,
            _ => null,
        };
        if (isChild && inHome == true && homeCounts != false)
        {
            local.Check(HomeChildMessage);
        }
        else if (federal11A && inHome == true && homeCounts != false)
        {
            // Die Lebenshaltungskosten richten sich nach dem Existenzminimum oder kantonalen Richtlinien (KS 11a, Ziffer 4.3.4).
            local.Check(HomeFederalMessage);
        }

        findings.Add(local, message => message);
        return disabled == true ? new Share(flat, costs, home) : new Share(null, null, null);

        // Beim Kanton: Gilt die Person nur nach einer der beiden Quellen als behindert, weil ihre Schwellen abweichen?
        void CompareFeatures()
        {
            if (!canton11A)
            {
                return;
            }

            var others = new[] { Conditions.Holds(health.DisabilityBenefits), helpless, aboveLevel, hearing, dialysis }
                .Aggregate((bool?)false, Conditions.Or);
            var ownVision = VisionBelow(health, Federal(household, VisualAcuity), Federal(household, VisualField));
            var byTaxInfo = Conditions.Or(spitex, vision);
            var byCircular = Conditions.Or(moreMinutes, ownVision);
            circular.CantonDiffers |= others != true && byTaxInfo is { } first && byCircular is { } second && first != second;
        }
    }

    private static decimal? Federal(HouseholdContext household, string key) => household.Parameters.Number(new(JurisdictionId.Ch, key));

    /// <summary>
    /// Sehbehinderung nach KS 11a, Ziffer 4.1: Sehschärfe unter dem Visus oder Gesichtsfeld höchstens so viele Grad. Den Sehrest
    /// in Prozent rechnet die Regel in den Visus um (Entscheidungsprotokoll vom 2026-12-23).
    /// </summary>
    private static bool? VisionBelow(HealthAnswers health, decimal? visus, decimal? degrees) =>
        Conditions.Or(Conditions.LessThan(health.ResidualVision, visus * PercentPerVisus), Conditions.AtMost(health.VisualField, degrees));

    /// <summary>
    /// Beim Kanton: Das KS 11a kennt die Pauschale nicht, nennt einen anderen Betrag oder kennt eine, die TaxInfo nicht nennt.
    /// </summary>
    private static bool FlatDiffers(HouseholdContext household, HealthAnswers health)
    {
        var grade = health.HelplessnessAllowance.ValueOrNull is { } allowance ? HelplessFlat(allowance) : null;
        return (grade is not null && household.Number(grade) != Federal(household, grade))
            || Conditions.Holds(health.Dialysis) == true
            || Conditions.AtLeast(health.HearingLoss, household.Number(DeafDecibel)) == true
            || Conditions.AtMost(health.ResidualVision, household.Number(BlindVision)) == true
            || (grade is null && (Conditions.Holds(health.InterpreterServices) == true || Conditions.Holds(health.MedicalVisits) == true));
    }

    private static string? HelplessFlat(HelplessnessAllowance allowance) => allowance switch
    {
        HelplessnessAllowance.Light => HelplessLight,
        HelplessnessAllowance.Medium => HelplessMedium,
        HelplessnessAllowance.Severe => HelplessSevere,
        _ => null,
    };

    /// <summary>
    /// Die Pauschale beim Bund nach KS 11a, 0 ohne Pauschale, <c>null</c>, wenn sie offen ist: mit Hilflosenentschädigung nach
    /// dem Grad (Ziffer 4.4), sonst für Dolmetschdienste (Ziffer 4.3.1) oder Transporte (Ziffer 4.3.6). Diese ersetzen nur ihre
    /// eigenen Kosten; mit weiteren Kosten kennt TaxBear den Betrag nicht.
    /// </summary>
    private static decimal? CircularFlat(HouseholdContext household, HealthAnswers health, string kind, Scope scope, bool isChild, ChildStage? stage, decimal? share, bool? hasCosts, ChildFindings findings, out bool any)
    {
        var grade = health.HelplessnessAllowance.ValueOrNull is { } allowance ? HelplessFlat(allowance) : null;
        var interpreter = grade is null ? Conditions.Holds(health.InterpreterServices) : false;
        var transport = grade is null ? Conditions.Holds(health.MedicalVisits) : false;
        any = grade is not null || interpreter != false || transport != false;
        if (!any)
        {
            return 0;
        }

        var open = share is null || (isChild && stage is null);
        if (interpreter is null)
        {
            findings.Open($"{kind}.interpreter_services", scope);
            open = true;
        }

        if (transport is null)
        {
            findings.Open($"{kind}.medical_visits", scope);
            open = true;
        }

        if (interpreter == true && transport == true)
        {
            findings.Check(BothFlatsMessage);
            open = true;
        }

        if ((interpreter == true || transport == true) && hasCosts == true)
        {
            findings.Check(FlatAndCostsMessage);
            open = true;
        }

        if (stage is ChildStage.MajorityYear or ChildStage.Adult)
        {
            findings.Check(AdultChildMessage);
            open = true;
        }

        if (share == 0.5m)
        {
            findings.Check(HalfMessage);
            open = true;
        }

        return open ? null : household.Number(grade ?? (interpreter == true ? InterpreterFlat : TransportFlat));
    }

    /// <summary>
    /// Die Pauschale nach der Art der Behinderung, 0 ohne Pauschale, <c>null</c>, wenn sie offen ist (Fragen 10, 11, 34 und
    /// 35); <paramref name="any"/>: Es kommt eine Pauschale in Frage. Beim Kanton gibt es sie nur für minderjährige Kinder,
    /// das Jahr der Volljährigkeit zählt wie volljährig.
    /// </summary>
    private static decimal? Flat(HouseholdContext household, HealthAnswers health, bool isChild, ChildStage? stage, decimal? share, ChildFindings findings, out bool any)
    {
        var keys = new List<string>();
        if (health.HelplessnessAllowance.ValueOrNull is { } allowance && HelplessFlat(allowance) is { } grade)
        {
            keys.Add(grade);
        }

        if (Conditions.Holds(health.Dialysis) == true)
        {
            keys.Add(DialysisFlat);
        }

        if (Conditions.AtLeast(health.HearingLoss, household.Number(DeafDecibel)) == true)
        {
            keys.Add(DeafFlat);
        }

        var blind = Conditions.AtMost(health.ResidualVision, household.Number(BlindVision)) == true;
        if (blind)
        {
            keys.Add(BlindFlat);
        }

        var adultChild = stage is ChildStage.MajorityYear or ChildStage.Adult;
        any = keys.Count > 0 && !(adultChild && household.IsCanton);
        if (!any)
        {
            return 0;
        }

        // Ist das Alter eines Kindes oder sein Anteil am Kinderabzug offen, verweist die Zeile auf den Kinderabzug.
        var open = share is null || (isChild && stage is null);
        if (adultChild)
        {
            findings.Check(AdultChildMessage);
            open = true;
        }

        if (share == 0.5m)
        {
            findings.Check(HalfMessage);
            open = true;
        }

        if (keys.Count > 1)
        {
            findings.Check(SeveralMessage);
            open = true;
        }

        if (blind && household.IsFederal)
        {
            findings.Check(BlindMessage);
            open = true;
        }

        return open ? null : household.Number(keys[0]);
    }

    /// <summary>Die Merkmale mit der Antwort «weiss nicht».</summary>
    private static void OpenFeatures(HealthAnswers health, string kind, Scope scope, bool federal11A, ChildFindings findings)
    {
        var unknown = new (string Field, bool Unknown)[]
        {
            ("disability_benefits", health.DisabilityBenefits.IsUnknown),
            ("helplessness_allowance", health.HelplessnessAllowance.IsUnknown),
            ("care", health.Care.IsUnknown),
            ("care_minutes", health.Care.ValueOrNull == CareSetting.Spitex && health.CareMinutes.IsUnknown),
            ("hearing_loss", health.HearingLoss.IsUnknown),
            ("residual_vision", health.ResidualVision.IsUnknown),
            ("visual_field", federal11A && health.VisualField.IsUnknown),
            ("dialysis", !federal11A && health.Dialysis.IsUnknown),
        };
        foreach (var (field, _) in unknown.Where(item => item.Unknown))
        {
            findings.Open($"{kind}.{field}", scope);
        }
    }

    /// <summary>Pauschale, tatsächliche Kosten ohne Heim und Heimkosten einer Person oder eines Kindes; <c>null</c>, wenn offen.</summary>
    private readonly record struct Share(decimal? Flat, decimal? Costs, decimal? Home);

    /// <summary>Ob das KS 11a gilt, und beim Kanton, ob es zu einem anderen Ergebnis führt.</summary>
    private sealed class Circular11A(bool applies)
    {
        public bool Applies => applies;

        public bool CantonDiffers { get; set; }

        /// <summary>Beim Kanton: Eine offene Antwort entscheidet, ob es zu einem anderen Ergebnis führt.</summary>
        public bool IsOpen { get; set; }
    }

    /// <summary>
    /// Unterstützte Personen: ob eine zählt, ihre Kosten und Unterstützungsabzüge und der abziehbare Teil, <c>null</c>, wenn
    /// ein Parameter fehlt.
    /// </summary>
    private readonly record struct SupportedCosts(bool Relevant, decimal Costs, decimal Deductions, decimal? Total);
}
