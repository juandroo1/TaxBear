using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Gesundheit;

/// <summary>
/// Behinderungsbedingte Kosten mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Pflege ab 50 Minuten am Tag, im
/// Heim ohne Behinderung bis Pflegestufe 2, Hörverlust ab 40 dB, Sehrest bis 10 Prozent. Lebenshaltung im Heim 15000 beim
/// Kanton und 16000 beim Bund, für beide Ehegatten 25000 bzw. 26000. Pauschalen Kanton/Bund: Hilflosenentschädigung
/// 2000/2100, 4000/4200 und 6000/6300, Dialyse 3000/3100, gehörlos ab 60 dB 1000/1100, blind bis 3 Prozent Sehrest
/// 1500/1600. Steuerjahr 2026.
/// </summary>
public sealed class BehinderungskostenRuleTests
{
    private const string None = "be income household not_applicable | ch income household not_applicable";

    private static readonly PersonAnswers Person = new() { Employment = Answer.Of(Employment.EmployedMain) };

    /// <summary>Kein Merkmal einer Behinderung und keine Kosten.</summary>
    private static readonly HealthAnswers Healthy = new()
    {
        DisabilityBenefits = Answer.Of(false),
        HelplessnessAllowance = Answer.Of(HelplessnessAllowance.None),
        Care = Answer.Of(CareSetting.None),
        HearingLoss = Answer.Of(0m),
        ResidualVision = Answer.Of(100m),
        Dialysis = Answer.Of(false),
        DisabilityCosts = Answer.Of(false),
    };

    /// <summary>Bezieht Leistungen der Invalidenversicherung, ohne Pauschale.</summary>
    private static readonly HealthAnswers Disabled = Healthy with { DisabilityBenefits = Answer.Of(true) };

    /// <summary>Im Heim über der Pflegestufe ohne Behinderung, Heimkosten 40000.</summary>
    private static readonly HealthAnswers InHome = Healthy with
    {
        Care = Answer.Of(CareSetting.NursingHome),
        CareLevel = Answer.Of(3),
        NursingHomeCosts = Answer.Of(40000m),
    };

    /// <summary>Kind, das im Steuerjahr 10 wird, ohne anderen Elternteil, mit dem der Kinderabzug geteilt wird.</summary>
    private static readonly ChildAnswers Child = new()
    {
        BirthYear = Answer.Of(2016),
        Relationship = Answer.Of(ChildRelationship.Own),
        OtherParent = Answer.Of(OtherParent.None),
        Health = Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Severe) },
    };

    /// <summary>Wie <see cref="Child"/>, volljährig (22 Jahre) und in Erstausbildung, lebt bei der Person.</summary>
    private static readonly ChildAnswers Student = Child with
    {
        BirthYear = Answer.Of(2004),
        Education = Answer.Of(Education.University),
        FirstEducation = Answer.Of(true),
        LivesWith = Answer.Of(LivesWith.Me),
    };

    private readonly RuleHarness harness = new("behinderungskosten");

    [Fact]
    public void Each_kind_of_disability_has_its_flat_amount()
    {
        Assert.Equal("be income household likely 2000/2000 | ch income household likely 2100/2100", harness.All(Alone(Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Light) })));
        Assert.Equal("be income household likely 4000/4000 | ch income household likely 4200/4200", harness.All(Alone(Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Medium) })));
        Assert.Equal("be income household likely 6000/6000 | ch income household likely 6300/6300", harness.All(Alone(Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Severe) })));
        Assert.Equal("be income household likely 3000/3000 | ch income household likely 3100/3100", harness.All(Alone(Healthy with { Dialysis = Answer.Of(true) })));
        Assert.Equal("be income household likely 1000/1000 | ch income household likely 1100/1100", harness.All(Alone(Healthy with { HearingLoss = Answer.Of(60m) })));
        Assert.Equal("pauschale: abzug=1000", Calculation(Alone(Healthy with { HearingLoss = Answer.Of(60m) }), JurisdictionId.Be));

        // Die Pauschale für Blinde nennt nur der Kanton.
        Assert.Equal(
            "be income household likely 1500/1500 | ch income household needs_check -/- {bitte_pruefen_blind_bund}",
            harness.All(Alone(Healthy with { ResidualVision = Answer.Of(3m) })));
    }

    /// <summary>
    /// Ohne Merkmal einer Behinderung: Ist offen, ob es Kosten gibt, steht der Abzug unter «Bitte prüfen» wie später mit «Ja»
    /// (Spec 002, AK-4.4; Entscheidungsprotokoll vom 2026-12-23, Task 2.12).
    /// </summary>
    [Theory]
    [InlineData(2026)]
    [InlineData(2027)]
    public void Open_costs_without_a_feature_stay_open(int year)
    {
        const string Open = "needs_check -/- [person.disability_costs]";
        var ofYear = new RuleHarness("behinderungskosten", year: year);

        Assert.Equal($"be income household {Open} | ch income household {Open}", ofYear.All(Alone(Healthy with { DisabilityCosts = Answer<bool>.Unknown })));
        Assert.Equal(None, ofYear.All(Alone(Healthy)));
        Assert.Equal(None, ofYear.All(Alone(Healthy with { DisabilityCosts = Answer<bool>.NotAsked })));
    }

    [Fact]
    public void Below_the_flat_thresholds_there_is_no_flat_amount()
    {
        Assert.Equal(None, harness.All(Alone(Healthy with { HearingLoss = Answer.Of(59m) })));
        Assert.Equal(None, harness.All(Alone(Healthy with { ResidualVision = Answer.Of(4m) })));
        Assert.Equal(None, harness.All(Alone(Disabled)));
        Assert.Equal(None, harness.All(Alone(Healthy)));
    }

    [Fact]
    public void Actual_costs_count_if_they_are_higher()
    {
        Assert.Equal("be income household likely -/2500 | ch income household likely -/2500", harness.All(Alone(WithCosts(Disabled, 2500))));
        Assert.Equal("kosten: abzug=2500", Calculation(Alone(WithCosts(Disabled, 2500)), JurisdictionId.Be));

        var light = Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Light) };
        Assert.Equal("be income household likely -/2500 | ch income household likely -/2500", harness.All(Alone(WithCosts(light, 2500))));
        Assert.Equal("pauschale_kosten: pauschalen=2000 kosten=2500 abzug=2500", Calculation(Alone(WithCosts(light, 2500)), JurisdictionId.Be));
        Assert.Equal("be income household likely -/2000 | ch income household likely -/2100", harness.All(Alone(WithCosts(light, 1000))));
        Assert.Equal("pauschale_kosten: pauschalen=2000 kosten=1000 abzug=2000", Calculation(Alone(WithCosts(light, 1000)), JurisdictionId.Be));

        // Ohne Betrag nur die Berechnungsweise, ohne offene Antwort.
        var unknownAmount = Disabled with { DisabilityCosts = Answer.Of(true), DisabilityCostsAmount = Answer<decimal>.Unknown };
        Assert.Equal("be income household likely -/- | ch income household likely -/-", harness.All(Alone(unknownAmount)));
        Assert.Equal("berechnungsweise: ", Calculation(Alone(unknownAmount), JurisdictionId.Be));
    }

    [Fact]
    public void The_features_of_a_disability_have_thresholds()
    {
        const string Counts = "be income household likely -/1000 | ch income household likely -/1000";
        const string Check = "be income household needs_check -/- {bitte_pruefen_behinderung} | ch income household needs_check -/- {bitte_pruefen_behinderung}";
        var spitex = Healthy with { Care = Answer.Of(CareSetting.Spitex), CareMinutes = Answer.Of(50) };

        Assert.Equal(Counts, harness.All(Alone(WithCosts(spitex, 1000))));
        Assert.Equal(Check, harness.All(Alone(WithCosts(spitex with { CareMinutes = Answer.Of(49) }, 1000))));
        Assert.Equal(Counts, harness.All(Alone(WithCosts(Healthy with { HearingLoss = Answer.Of(40m) }, 1000))));
        Assert.Equal(Check, harness.All(Alone(WithCosts(Healthy with { HearingLoss = Answer.Of(39m) }, 1000))));
        Assert.Equal(Counts, harness.All(Alone(WithCosts(Healthy with { ResidualVision = Answer.Of(10m) }, 1000))));
        Assert.Equal(Check, harness.All(Alone(WithCosts(Healthy with { ResidualVision = Answer.Of(11m) }, 1000))));
        Assert.Equal(Check, harness.All(Alone(WithCosts(Healthy, 1000))));
        Assert.Equal(Counts, harness.All(Alone(WithCosts(Healthy with { Dialysis = Answer.Of(false), DisabilityBenefits = Answer.Of(true) }, 1000))));

        // Nicht gefragte Merkmale gelten als nicht erfüllt, ohne offene Antwort.
        Assert.Equal(Counts, harness.All(Alone(WithCosts(new HealthAnswers { DisabilityBenefits = Answer.Of(true) }, 1000))));
        Assert.Equal(Check, harness.All(Alone(WithCosts(new HealthAnswers { DisabilityBenefits = Answer.Of(false) }, 1000))));
    }

    [Fact]
    public void Open_features_are_named()
    {
        Assert.Equal(
            "be income household needs_check -/- [person.disability_benefits] | ch income household needs_check -/- [person.disability_benefits]",
            harness.All(Alone(WithCosts(Healthy with { DisabilityBenefits = Answer<bool>.Unknown }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.helplessness_allowance] | ch income household needs_check -/- [person.helplessness_allowance]",
            harness.All(Alone(WithCosts(Healthy with { HelplessnessAllowance = Answer<HelplessnessAllowance>.Unknown }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.care_minutes] | ch income household needs_check -/- [person.care_minutes]",
            harness.All(Alone(WithCosts(Healthy with { Care = Answer.Of(CareSetting.Spitex), CareMinutes = Answer<int>.Unknown }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.hearing_loss] | ch income household needs_check -/- [person.hearing_loss]",
            harness.All(Alone(WithCosts(Healthy with { HearingLoss = Answer<decimal>.Unknown }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.residual_vision] | ch income household needs_check -/- [person.residual_vision]",
            harness.All(Alone(WithCosts(Healthy with { ResidualVision = Answer<decimal>.Unknown }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.dialysis] | ch income household needs_check -/- [person.dialysis]",
            harness.All(Alone(WithCosts(Healthy with { Dialysis = Answer<bool>.Unknown }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.hearing_loss, person.residual_vision] | ch income household needs_check -/- [person.hearing_loss, person.residual_vision]",
            harness.All(Alone(WithCosts(Healthy with { HearingLoss = Answer<decimal>.Unknown, ResidualVision = Answer<decimal>.Unknown }, 1000))));

        // Ohne Kosten und ohne Pauschale gibt es nichts zu prüfen.
        Assert.Equal(None, harness.All(Alone(Healthy with { DisabilityBenefits = Answer<bool>.Unknown })));

        // Mit Behinderung offen: ob es Kosten gibt und ob die Person im Heim lebt.
        Assert.Equal(
            "be income household needs_check -/- [person.disability_costs] | ch income household needs_check -/- [person.disability_costs]",
            harness.All(Alone(Disabled with { DisabilityCosts = Answer<bool>.Unknown })));
        Assert.Equal(
            "be income household needs_check -/- [person.care] | ch income household needs_check -/- [person.care]",
            harness.All(Alone(WithCosts(Disabled with { Care = Answer<CareSetting>.Unknown }, 1000))));
    }

    [Fact]
    public void Nursing_home_costs_count_after_the_living_costs()
    {
        Assert.Equal("be income household likely -/25000 | ch income household likely -/24000", harness.All(Alone(InHome)));
        Assert.Equal("heim: heimkosten=40000 lebenshaltung=15000 abzug=25000", Calculation(Alone(InHome), JurisdictionId.Be));
        Assert.Equal("kosten_heim: kosten=1000 heimkosten=40000 lebenshaltung=15000 abzug=26000", Calculation(Alone(WithCosts(InHome, 1000)), JurisdictionId.Be));

        var flat = InHome with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Medium) };
        Assert.Equal("pauschale_kosten: pauschalen=4000 kosten=25000 abzug=25000", Calculation(Alone(flat), JurisdictionId.Be));
        Assert.Equal("be income household likely -/4000 | ch income household likely -/4200", harness.All(Alone(flat with { NursingHomeCosts = Answer.Of(17000m) })));

        // Heimkosten bis zu den Lebenshaltungskosten: nichts abzuziehen; weitere Kosten zählen ungekürzt.
        Assert.Equal(None, harness.All(Alone(InHome with { NursingHomeCosts = Answer.Of(15000m) })));
        Assert.Equal(
            "be income household likely -/1000 | ch income household likely -/1000",
            harness.All(Alone(WithCosts(InHome with { NursingHomeCosts = Answer.Of(15000m) }, 1000))));
        Assert.Equal("be income household likely -/- | ch income household likely -/-", harness.All(Alone(InHome with { NursingHomeCosts = Answer<decimal>.Unknown })));
    }

    [Fact]
    public void Below_the_level_without_disability_home_costs_count_only_if_the_stay_is_due_to_a_disability()
    {
        var low = InHome with { CareLevel = Answer.Of(2), DisabilityBenefits = Answer.Of(true) };

        Assert.Equal("be income household likely -/25000 | ch income household likely -/24000", harness.All(Alone(low with { NursingHomeDisability = Answer.Of(true) })));
        Assert.Equal("be income household likely -/1000 | ch income household likely -/1000", harness.All(Alone(WithCosts(low with { NursingHomeDisability = Answer.Of(false) }, 1000))));
        Assert.Equal(
            "be income household needs_check -/- [person.nursing_home_disability] | ch income household needs_check -/- [person.nursing_home_disability]",
            harness.All(Alone(low with { NursingHomeDisability = Answer<bool>.Unknown })));

        // Ohne anderes Merkmal einer Behinderung ist offen, ob die Person als behindert gilt.
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_behinderung} | ch income household needs_check -/- {bitte_pruefen_behinderung}",
            harness.All(Alone(low with { DisabilityBenefits = Answer.Of(false), NursingHomeDisability = Answer.Of(true) })));
        Assert.Equal(None, harness.All(Alone(low with { DisabilityBenefits = Answer.Of(false), NursingHomeDisability = Answer.Of(false) })));

        // Pflegestufe offen.
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_pflegestufe} | ch income household needs_check -/- {bitte_pruefen_pflegestufe}",
            harness.All(Alone(low with { CareLevel = Answer<int>.Unknown })));
    }

    [Fact]
    public void If_both_spouses_live_in_a_home_the_living_costs_count_once_for_both()
    {
        var home = InHome with { NursingHomeCosts = Answer.Of(30000m) };
        var profile = RuleHarness.Couple(Person with { Health = home }, Person with { Health = home });

        Assert.Equal("be income household likely -/35000 | ch income household likely -/34000", harness.All(profile));
        Assert.Equal("heim: heimkosten=60000 lebenshaltung=25000 abzug=35000", Calculation(profile, JurisdictionId.Be));

        // Lebt nur eine Person im Heim, gilt der Betrag für eine Person; die Pauschale des Ehegatten kommt dazu.
        var one = RuleHarness.Couple(Person with { Health = home }, Person with { Health = Healthy with { Dialysis = Answer.Of(true) } });
        Assert.Equal("be income household likely -/18000 | ch income household likely -/17100", harness.All(one));
    }

    [Fact]
    public void Several_flat_amounts_for_one_person_need_a_check() =>
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_mehrere_pauschalen} | ch income household needs_check -/- {bitte_pruefen_mehrere_pauschalen}",
            harness.All(Alone(Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Light), Dialysis = Answer.Of(true) })));

    [Fact]
    public void Children_with_child_deduction_count()
    {
        Assert.Equal("be income household likely 6000/6000 | ch income household likely 6300/6300", harness.All(Alone(Healthy) with { Children = [Child] }));
        Assert.Equal("be income household likely 12000/12000 | ch income household likely 12600/12600", harness.All(Alone(Healthy) with { Children = [Child, Child] }));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_pauschale_halber_kinderabzug} | ch income household needs_check -/- {bitte_pruefen_pauschale_halber_kinderabzug}",
            harness.All(Alone(Healthy) with { Children = [Shared(Child)] }));

        // Ohne Kinderabzug macht das Kind die Kosten selbst geltend.
        var paid = Shared(Child) with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent) };
        Assert.Equal(None, harness.All(Alone(Healthy) with { Children = [paid] }));
    }

    [Fact]
    public void For_adult_children_the_canton_has_no_flat_amounts()
    {
        Assert.Equal(
            "be income household not_applicable | ch income household needs_check -/- {bitte_pruefen_pauschale_volljaehriges_kind_bund}",
            harness.All(Alone(Healthy) with { Children = [Student] }));
        Assert.Equal(
            "be income household likely -/1000 | ch income household needs_check -/- {bitte_pruefen_pauschale_volljaehriges_kind_bund}",
            harness.All(Alone(Healthy) with { Children = [Student with { Health = WithCosts(Student.Health, 1000) }] }));
    }

    [Fact]
    public void Open_child_situations_need_a_check()
    {
        Assert.Equal(
            "be income household needs_check -/- [child.other_parent] {bitte_pruefen_kinderabzug} | ch income household needs_check -/- [child.other_parent] {bitte_pruefen_kinderabzug}",
            harness.All(Alone(Healthy) with { Children = [Child with { OtherParent = Answer<OtherParent>.Unknown }] }));

        var inHome = Child with { Health = InHome with { DisabilityBenefits = Answer.Of(true) } };
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_heim_kind} | ch income household needs_check -/- {bitte_pruefen_heim_kind}",
            harness.All(Alone(Healthy) with { Children = [inHome] }));
    }

    [Fact]
    public void Costs_of_supported_persons_count_above_the_support_deduction()
    {
        // Unterstützungsabzug 4000 beim Kanton, 6000 beim Bund (TaxInfo «Behinderungsbedingte Kosten», Ziffer 2.2).
        var profile = Alone(Healthy) with { SupportedPersons = [Son] };

        Assert.Equal("be income household likely -/5000 | ch income household likely -/3000", harness.All(profile));
        Assert.Equal("unterstuetzte: kosten=9000 unterstuetzungsabzug=4000 abzug=5000", Calculation(profile, JurisdictionId.Be));
        Assert.Equal(
            "be income household likely -/5000 | ch income household likely -/3000",
            harness.All(profile with { SupportedPersons = [Son with { Support = Answer<decimal>.NotAsked }] }));
        Assert.Equal(None, harness.All(profile with { SupportedPersons = [Son with { DisabilityCostsAmount = Answer.Of(4000m), Support = Answer.Of(4000m) }] }));
        Assert.Equal(
            "be income household likely -/1000 | ch income household not_applicable",
            harness.All(profile with { SupportedPersons = [Son with { DisabilityCostsAmount = Answer.Of(5000m), Support = Answer.Of(5000m) }] }));
        Assert.Equal(None, harness.All(profile with { SupportedPersons = [Son with { DisabilityCostsAmount = Answer.Of(0m) }] }));

        // Mit Kosten der steuerpflichtigen Person.
        var both = Alone(WithCosts(Healthy with { HearingLoss = Answer.Of(50m) }, 1000)) with { SupportedPersons = [Son] };
        Assert.Equal("be income household likely -/6000 | ch income household likely -/4000", harness.All(both));
        Assert.Equal("mit_unterstuetzten: uebrige=1000 unterstuetzte=5000 abzug=6000", Calculation(both, JurisdictionId.Be));
    }

    [Fact]
    public void Costs_of_supported_persons_need_a_check_where_the_support_deduction_or_the_payments_are_open()
    {
        const string Higher = "be income household needs_check -/- {bitte_pruefen_leistungen_hoeher} | ch income household needs_check -/- {bitte_pruefen_leistungen_hoeher}";
        const string Open = "be income household needs_check -/- {bitte_pruefen_unterstuetzte_person} | ch income household needs_check -/- {bitte_pruefen_unterstuetzte_person}";
        var profile = Alone(Healthy);

        // Leistungen über den Kosten: TaxInfo und Wegleitung rechnen verschieden (Frage 39).
        Assert.Equal(Higher, harness.All(profile with { SupportedPersons = [Son with { Support = Answer.Of(9001m) }] }));

        // Unterstützungsabzug offen oder nur beim Kanton offen (Mehrkosten behinderter Nachkommen, Frage 38).
        Assert.Equal(Open, harness.All(profile with { SupportedPersons = [Son with { Income = Answer<decimal>.Unknown }] }));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_unterstuetzte_person} | ch income household not_applicable",
            harness.All(profile with { SupportedPersons = [Son with { Incapacity = Answer.Of(Incapacity.None) }] }));

        // Kosten «weiss nicht».
        Assert.Equal(
            "be income household needs_check -/- [supported_person.disability_costs_amount] | ch income household needs_check -/- [supported_person.disability_costs_amount]",
            harness.All(profile with { SupportedPersons = [Son with { DisabilityCostsAmount = Answer<decimal>.Unknown }] }));

        // Ohne Unterstützungsabzug zählen die Kosten nicht.
        Assert.Equal(None, harness.All(profile with { SupportedPersons = [Son with { Relationship = Answer.Of(SupportedRelationship.Partner) }] }));
        Assert.Equal(None, harness.All(profile with { SupportedPersons = [Son with { Support = Answer.Of(3999m) }] }));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount()
    {
        var withoutFlat = new RuleHarness("behinderungskosten", new Dictionary<string, decimal?> { ["be:behinderung.pauschale_dialyse"] = null });
        var withoutLiving = new RuleHarness("behinderungskosten", new Dictionary<string, decimal?> { ["ch:behinderung.heim_lebenshaltung_eine_person"] = null });
        var withoutThreshold = new RuleHarness("behinderungskosten", new Dictionary<string, decimal?> { ["be:behinderung.hoerverlust_db"] = null });

        Assert.Equal("be income household likely -/- | ch income household likely 3100/3100", withoutFlat.All(Alone(Healthy with { Dialysis = Answer.Of(true) })));
        Assert.Equal("be income household likely -/25000 | ch income household likely -/-", withoutLiving.All(Alone(InHome)));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_behinderung} | ch income household likely -/1000",
            withoutThreshold.All(Alone(WithCosts(Healthy with { HearingLoss = Answer.Of(50m) }, 1000))));
    }

    private string Calculation(TaxpayerProfile profile, JurisdictionId jurisdiction) =>
        RuleHarness.Calculation(harness.Line(profile, jurisdiction, Scope.Household));

    /// <summary>
    /// Ein volljähriger Sohn mit Behinderung, den die Person unterstützt: krank oder behindert, ledig, Einkommen 10000,
    /// Vermögen 5000, Leistungen 9000, behinderungsbedingte Kosten 9000.
    /// </summary>
    private static readonly SupportedPersonAnswers Son = new()
    {
        Relationship = Answer.Of(SupportedRelationship.Child),
        Incapacity = Answer.Of(Incapacity.IllnessOrDisability),
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        ChildrenCount = Answer.Of(0),
        Income = Answer.Of(10000m),
        Wealth = Answer.Of(5000m),
        Abroad = Answer.Of(false),
        SocialBenefits = Answer.Of(SocialBenefits.None),
        CareNeeds = Answer.Of(CareNeeds.Disability),
        LivesWithMe = Answer.Of(true),
        Support = Answer.Of(9000m),
        Consideration = Answer.Of(false),
        DisabilityCostsAmount = Answer.Of(9000m),
    };

    private static HealthAnswers WithCosts(HealthAnswers health, decimal amount) =>
        health with { DisabilityCosts = Answer.Of(true), DisabilityCostsAmount = Answer.Of(amount) };

    /// <summary>Wie das Kind, in getrennten Haushalten, gemeinsame elterliche Sorge, keine Kinderalimente: halber Abzug.</summary>
    private static ChildAnswers Shared(ChildAnswers child) => child with
    {
        OtherParent = Answer.Of(OtherParent.SeparateHousehold),
        Custody = Answer.Of(Custody.Joint),
        Maintenance = Answer.Of(Maintenance.None),
    };

    private static TaxpayerProfile Alone(HealthAnswers health) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [Person with { Health = health }],
    };
}
