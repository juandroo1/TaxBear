using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Kosten der Kinderdrittbetreuung mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Höchstbetrag beim Kanton
/// 10000, beim Bund 20000; Altersgrenze 12; Anteil der Nanny bzw. des Au-pairs beim Kanton 40, beim Bund 60 Prozent des
/// Nettolohns; Ferienbetreuung beim Kanton 40 Prozent der Kosten, höchstens 200 je Woche und 40 je Wochentag, beim Bund 30
/// Prozent, höchstens 150 und 30; Steuerjahr 2026.
/// </summary>
public sealed class KinderdrittbetreuungRuleTests
{
    private const string Whole = "be income child:1 likely 10000/3000 | ch income child:1 likely 20000/3000";
    private const string Open = "be income child:1 likely 10000/- | ch income child:1 likely 20000/-";
    private const string None = "be income child:1 not_applicable | ch income child:1 not_applicable";

    private static readonly PersonAnswers Employee = new() { Employment = Answer.Of(Employment.EmployedMain) };

    private static readonly PersonAnswers NotWorking = new() { Employment = Answer.Of(Employment.NotEmployed) };

    /// <summary>6 Jahre, lebt bei der Person, ohne anderen Elternteil, mit dem sie die Kosten teilt; Kita für 3000.</summary>
    private static readonly ChildAnswers Kid = new()
    {
        BirthYear = Answer.Of(2020),
        OtherParent = Answer.Of(OtherParent.None),
        LivesWith = Answer.Of(LivesWith.Me),
        Childcare = Answer.Of(true),
        ChildcareAmount = Answer.Of(3000m),
    };

    /// <summary>Wie <see cref="Kid"/>, dazu Ferienbetreuung für 1000 in 2 Wochen und an 3 einzelnen Wochentagen.</summary>
    private static readonly ChildAnswers WithHolidays = Kid with
    {
        HolidayCare = Answer.Of(true),
        HolidayCareAmount = Answer.Of(1000m),
        HolidayCareWeeks = Answer.Of(2),
        HolidayCareDays = Answer.Of(3),
    };

    /// <summary>Wie <see cref="Kid"/>, ein gemeinsames Kind im Konkubinat.</summary>
    private static readonly ChildAnswers Common = Kid with { OtherParent = Answer.Of(OtherParent.Partner) };

    private readonly RuleHarness harness = new("kinderdrittbetreuung");

    [Fact]
    public void Costs_count_up_to_the_maximum()
    {
        Assert.Equal(Whole, harness.All(Alone(Kid)));
        Assert.Equal(
            "be income child:1 likely 10000/10000 | ch income child:1 likely 20000/15000",
            harness.All(Alone(Kid with { ChildcareAmount = Answer.Of(15000m) })));
        Assert.Equal(Open, harness.All(Alone(Kid with { ChildcareAmount = Answer<decimal>.NotAsked })));
        Assert.Equal(Open, harness.All(Alone(Kid with { ChildcareAmount = Answer<decimal>.Unknown })));
        Assert.All(harness.Evaluate(Alone(Kid)).Lines, line => Assert.Null(line.Calculation));
        Assert.Equal(["be:kinderdrittbetreuung.alter_unter", "be:kinderdrittbetreuung.max"], Used(Alone(Kid)));
    }

    [Fact]
    public void Answers_not_asked_count_as_the_usual_case()
    {
        var child = new ChildAnswers { Childcare = Answer.Of(true), ChildcareAmount = Answer.Of(3000m) };

        Assert.Equal(Whole, harness.All(Alone(child)));
    }

    [Fact]
    public void Each_child_gets_its_lines()
    {
        Assert.Equal(
            "be income child:1 likely 10000/3000 | be income child:2 not_applicable | ch income child:1 likely 20000/3000 | ch income child:2 not_applicable",
            harness.All(Alone(Kid, Kid with { Childcare = Answer.Of(false) })));
        Assert.Empty(harness.Evaluate(Alone()).Lines);
    }

    [Fact]
    public void The_child_must_be_under_the_age_limit()
    {
        Assert.Equal(Whole, harness.All(Alone(Kid with { BirthYear = Answer.Of(2015) })));
        Assert.Equal(None, harness.All(Alone(Kid with { BirthYear = Answer.Of(2013) })));
        Assert.Equal(
            "be income child:1 needs_check 10000/- {bitte_pruefen_altersgrenze} | ch income child:1 needs_check 20000/- {bitte_pruefen_altersgrenze}",
            harness.All(Alone(Kid with { BirthYear = Answer.Of(2014) })));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [child.birth_year] | ch income child:1 needs_check 20000/- [child.birth_year]",
            harness.All(Alone(Kid with { BirthYear = Answer<int>.Unknown })));
    }

    [Fact]
    public void The_child_must_live_with_the_person()
    {
        Assert.Equal(None, harness.All(Alone(Kid with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(None, harness.All(Alone(Kid with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [child.lives_with] | ch income child:1 needs_check 20000/- [child.lives_with]",
            harness.All(Alone(Kid with { LivesWith = Answer<LivesWith>.Unknown })));
    }

    [Fact]
    public void Without_costs_there_is_no_deduction()
    {
        Assert.Equal(None, harness.All(Alone(Kid with { Childcare = Answer.Of(false) })));
        Assert.Equal(None, harness.All(Alone(Kid with { Childcare = Answer<bool>.NotAsked })));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [child.childcare] | ch income child:1 needs_check 20000/- [child.childcare]",
            harness.All(Alone(Kid with { Childcare = Answer<bool>.Unknown })));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [child.childcare, child.holiday_care] | ch income child:1 needs_check 20000/- [child.childcare, child.holiday_care]",
            harness.All(Alone(Kid with { Childcare = Answer<bool>.Unknown, HolidayCare = Answer<bool>.Unknown })));
    }

    [Fact]
    public void Holiday_care_counts_with_its_share_up_to_the_amounts_per_week_and_day()
    {
        // Kanton: 40 Prozent von 1000 = 400, höchstens 2 × 200 + 3 × 40 = 520; Bund: 300, höchstens 2 × 150 + 3 × 30 = 390.
        Assert.Equal(
            "be income child:1 likely 10000/3400 | ch income child:1 likely 20000/3300",
            harness.All(Alone(WithHolidays)));
        Assert.Equal(
            "anteile: betreuung=3000 ferien=400 nanny=0 kosten=3400 hoechstbetrag=10000 abzug=3400",
            RuleHarness.Calculation(harness.Line(Alone(WithHolidays), JurisdictionId.Be, Scope.Child(1))));
        Assert.Equal(
            "anteile: betreuung=3000 ferien=300 nanny=0 kosten=3300 hoechstbetrag=20000 abzug=3300",
            RuleHarness.Calculation(harness.Line(Alone(WithHolidays), JurisdictionId.Ch, Scope.Child(1))));

        // Höchstens je Woche: 1 × 200 bzw. 1 × 150; einzelne Wochentage nicht gefragt.
        Assert.Equal(
            "be income child:1 likely 10000/3200 | ch income child:1 likely 20000/3150",
            harness.All(Alone(WithHolidays with { HolidayCareAmount = Answer.Of(3000m), HolidayCareWeeks = Answer.Of(1), HolidayCareDays = Answer<int>.NotAsked })));

        // Nur einzelne Wochentage: 2 × 40 bzw. 2 × 30.
        Assert.Equal(
            "be income child:1 likely 10000/3080 | ch income child:1 likely 20000/3060",
            harness.All(Alone(WithHolidays with { HolidayCareWeeks = Answer<int>.NotAsked, HolidayCareDays = Answer.Of(2) })));

        // Nur Ferienbetreuung.
        Assert.Equal(
            "be income child:1 likely 10000/400 | ch income child:1 likely 20000/300",
            harness.All(Alone(WithHolidays with { Childcare = Answer.Of(false) })));
        Assert.Equal(
            "anteile: betreuung=0 ferien=400 nanny=0 kosten=400 hoechstbetrag=10000 abzug=400",
            RuleHarness.Calculation(harness.Line(Alone(WithHolidays with { Childcare = Answer.Of(false) }), JurisdictionId.Be, Scope.Child(1))));
    }

    [Fact]
    public void Without_weeks_days_or_amount_the_share_of_holiday_care_is_open()
    {
        Assert.Equal(Open, harness.All(Alone(WithHolidays with { HolidayCareWeeks = Answer<int>.NotAsked, HolidayCareDays = Answer<int>.NotAsked })));
        Assert.Equal(Open, harness.All(Alone(WithHolidays with { HolidayCareWeeks = Answer<int>.Unknown })));
        Assert.Equal(Open, harness.All(Alone(WithHolidays with { HolidayCareDays = Answer<int>.Unknown })));
        Assert.Equal(Open, harness.All(Alone(WithHolidays with { HolidayCareAmount = Answer<decimal>.NotAsked })));
        Assert.Equal(Open, harness.All(Alone(Kid with { HolidayCare = Answer<bool>.Unknown })));
        Assert.All(harness.Evaluate(Alone(WithHolidays with { HolidayCareWeeks = Answer<int>.Unknown })).Lines, line => Assert.Null(line.Calculation));
    }

    [Fact]
    public void A_nanny_counts_with_her_share_of_the_net_wage()
    {
        var profile = WithNanny(Alone(Kid with { ChildcareAmount = Answer.Of(0m) }));

        Assert.Equal("be income child:1 likely 10000/8000 | ch income child:1 likely 20000/12000", harness.All(profile));
        Assert.Equal(
            "anteile: betreuung=0 ferien=0 nanny=8000 kosten=8000 hoechstbetrag=10000 abzug=8000",
            RuleHarness.Calculation(harness.Line(profile, JurisdictionId.Be, Scope.Child(1))));
        Assert.Equal(
            ["be:kinderdrittbetreuung.alter_unter", "be:kinderdrittbetreuung.max", "be:kinderdrittbetreuung.nanny_anteil"],
            Used(profile));
        Assert.Equal(
            "be income child:1 likely 10000/10000 | ch income child:1 likely 20000/15000",
            harness.All(WithNanny(Alone(Kid))));
    }

    [Fact]
    public void Without_the_nanny_answers_her_share_is_open()
    {
        Assert.Equal(Open, harness.All(Alone(Kid) with { Nanny = Answer<bool>.Unknown, NannyNetWage = Answer.Of(20000m) }));
        Assert.Equal(Open, harness.All(Alone(Kid) with { Nanny = Answer.Of(true) }));
        Assert.Equal(Whole, harness.All(Alone(Kid) with { Nanny = Answer.Of(false), NannyNetWage = Answer.Of(20000m) }));
    }

    [Fact]
    public void A_nanny_for_several_children_needs_a_check()
    {
        const string Check = "{bitte_pruefen_nanny_mehrere_kinder}";

        Assert.Equal(
            $"be income child:1 needs_check 10000/- {Check} | be income child:2 needs_check 10000/- {Check}"
            + $" | ch income child:1 needs_check 20000/- {Check} | ch income child:2 needs_check 20000/- {Check}",
            harness.All(WithNanny(Alone(Kid, Kid))));

        // Ein älteres Kind oder eines, das nicht bei der Person lebt, zählt nicht.
        Assert.Equal(
            "be income child:1 likely 10000/10000 | be income child:2 not_applicable | ch income child:1 likely 20000/15000 | ch income child:2 not_applicable",
            harness.All(WithNanny(Alone(Kid, Kid with { BirthYear = Answer.Of(2010) }))));
        Assert.Equal(
            "be income child:1 likely 10000/10000 | be income child:2 not_applicable | ch income child:1 likely 20000/15000 | ch income child:2 not_applicable",
            harness.All(WithNanny(Alone(Kid, Kid with { LivesWith = Answer.Of(LivesWith.OtherParent) }))));

        // Ist die Drittbetreuung eines anderen Kindes «weiss nicht», ist der Anteil offen.
        Assert.Equal(
            "be income child:1 likely 10000/- | be income child:2 needs_check 10000/- [child.childcare]"
            + " | ch income child:1 likely 20000/- | ch income child:2 needs_check 20000/- [child.childcare]",
            harness.All(WithNanny(Alone(Kid, Kid with { Childcare = Answer<bool>.Unknown }))));
    }

    /// <summary>
    /// Ist offen, ob es eine Nanny gibt, und kommen mehrere Kinder in Frage, bleibt die Antwort offen; mit einem Kind ist nur
    /// ihr Anteil offen (Task 002/4.5).
    /// </summary>
    [Fact]
    public void An_open_nanny_for_several_children_leaves_the_answer_open()
    {
        const string OpenNanny = "be income child:1 needs_check 10000/- [household.nanny] | be income child:2 needs_check 10000/- [household.nanny]"
            + " | ch income child:1 needs_check 20000/- [household.nanny] | ch income child:2 needs_check 20000/- [household.nanny]";

        Assert.Equal(OpenNanny, harness.All(Alone(Kid, Kid) with { Nanny = Answer<bool>.Unknown }));

        // Wie bei einer Nanny mit «Ja» nennt ein Kind mit offener Drittbetreuung nur diese.
        Assert.Equal(
            "be income child:1 needs_check 10000/- [household.nanny] | be income child:2 needs_check 10000/- [child.childcare]"
            + " | ch income child:1 needs_check 20000/- [household.nanny] | ch income child:2 needs_check 20000/- [child.childcare]",
            harness.All(Alone(Kid, Kid with { Childcare = Answer<bool>.Unknown }) with { Nanny = Answer<bool>.Unknown }));
        Assert.Equal(Open, harness.All(Alone(Kid) with { Nanny = Answer<bool>.Unknown }));
        Assert.Equal(
            "be income child:1 likely 10000/3000 | be income child:2 likely 10000/3000 | ch income child:1 likely 20000/3000 | ch income child:2 likely 20000/3000",
            harness.All(Alone(Kid, Kid) with { Nanny = Answer.Of(false) }));
    }

    [Fact]
    public void The_person_must_work_study_or_be_unable_to_work()
    {
        Assert.Equal(Whole, harness.All(Alone(Kid) with { Persons = [new PersonAnswers { Employment = Answer.Of(Employment.SelfEmployedSide) }] }));
        Assert.Equal(Whole, harness.All(Alone(Kid) with { Persons = [NotWorking with { InEducation = Answer.Of(true) }] }));
        Assert.Equal(None, harness.All(Alone(Kid) with { Persons = [NotWorking] }));
        Assert.Equal(None, harness.All(Alone(Kid) with { Persons = [new PersonAnswers()] }));
        Assert.Equal(None, harness.All(Alone(Kid) with { Persons = [] }));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [person.employment] | ch income child:1 needs_check 20000/- [person.employment]",
            harness.All(Alone(Kid) with { Persons = [new PersonAnswers { Employment = Answer<Employment>.Unknown }] }));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [person.in_education] | ch income child:1 needs_check 20000/- [person.in_education]",
            harness.All(Alone(Kid) with { Persons = [NotWorking with { InEducation = Answer<bool>.Unknown }] }));
    }

    [Fact]
    public void At_federal_level_inability_to_work_counts_only_with_inability_to_care()
    {
        var unable = NotWorking with { UnableToWork = Answer.Of(true) };

        Assert.Equal(Whole, harness.All(Alone(Kid) with { Persons = [unable with { UnableToCare = Answer.Of(true) }] }));
        Assert.Equal(
            "be income child:1 likely 10000/3000 | ch income child:1 not_applicable",
            harness.All(Alone(Kid) with { Persons = [unable] }));
        Assert.Equal(
            "be income child:1 likely 10000/3000 | ch income child:1 needs_check 20000/- [person.unable_to_care]",
            harness.All(Alone(Kid) with { Persons = [unable with { UnableToCare = Answer<bool>.Unknown }] }));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [person.unable_to_work] | ch income child:1 not_applicable",
            harness.All(Alone(Kid) with { Persons = [NotWorking with { UnableToWork = Answer<bool>.Unknown }] }));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [person.unable_to_work] | ch income child:1 needs_check 20000/- [person.unable_to_work, person.unable_to_care]",
            harness.All(Alone(Kid) with { Persons = [NotWorking with { UnableToWork = Answer<bool>.Unknown, UnableToCare = Answer<bool>.Unknown }] }));
    }

    [Fact]
    public void Unemployment_alone_counts_only_at_federal_level_with_a_check()
    {
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 needs_check 20000/- {bitte_pruefen_arbeitslos_weiterbildung_bund}",
            harness.All(Alone(Kid) with { Persons = [NotWorking with { Unemployed = Answer.Of(true) }] }));
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 needs_check 20000/- [person.unemployed]",
            harness.All(Alone(Kid) with { Persons = [NotWorking with { Unemployed = Answer<bool>.Unknown }] }));
    }

    [Fact]
    public void Married_couples_both_need_to_work_study_or_be_unable_to_work()
    {
        var child = Kid with { OtherParent = Answer.Of(OtherParent.Spouse) };

        Assert.Equal(Whole, harness.All(Couple(Employee, child)));
        Assert.Equal(Whole, harness.All(Couple(NotWorking with { InEducation = Answer.Of(true) }, child)));
        Assert.Equal(None, harness.All(Couple(NotWorking, child)));
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 needs_check 20000/- {bitte_pruefen_arbeitslos_weiterbildung_bund}",
            harness.All(Couple(NotWorking with { Unemployed = Answer.Of(true) }, child)));

        var line = harness.Line(Couple(new PersonAnswers { Employment = Answer<Employment>.Unknown }, child), JurisdictionId.Be, Scope.Child(1));
        Assert.Equal(Applicability.NeedsCheck, line.Status);
        Assert.Equal(new OpenAnswer("person.employment", Scope.Person(2)), Assert.Single(line.OpenAnswers));
    }

    [Fact]
    public void Separated_parents_share_the_costs_if_the_child_lives_with_both()
    {
        var separate = Kid with { OtherParent = Answer.Of(OtherParent.SeparateHousehold) };

        Assert.Equal(Whole, harness.All(Alone(separate)));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 needs_check -/- {bitte_pruefen_aufteilung_bund}",
            harness.All(Alone(separate with { LivesWith = Answer.Of(LivesWith.Alternating) })));

        // Der Höchstbetrag gilt für beide Eltern zusammen und steht deshalb nur im Text zur Aufteilung (Task 6.4d).
        var alternating = Alone(separate with { LivesWith = Answer.Of(LivesWith.Alternating) });
        Assert.Equal("aufteilung", harness.Line(alternating, JurisdictionId.Be, Scope.Child(1)).Calculation?.TextKey);
        Assert.Null(harness.Line(alternating, JurisdictionId.Ch, Scope.Child(1)).Calculation);
    }

    [Fact]
    public void Cohabiting_parents_of_a_common_child_share_the_costs()
    {
        const string Shared = "be income child:1 likely -/- | ch income child:1 needs_check -/- {bitte_pruefen_aufteilung_bund}";

        Assert.Equal(Shared, harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer.Of(Custody.Joint) })));
        Assert.Equal(Shared, harness.All(Cohabiting(PartnerSituation.Employed, Common)));
        Assert.Equal(Shared, harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer.Of(Custody.Mine), Maintenance = Answer.Of(Maintenance.ByMe) })));
        Assert.Equal(Shared, harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer.Of(Custody.OtherParent), Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 needs_check -/- {bitte_pruefen_konkubinat_sorge_bund}",
            harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer.Of(Custody.Mine), Maintenance = Answer.Of(Maintenance.None) })));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 needs_check -/- {bitte_pruefen_konkubinat_sorge_bund}",
            harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer.Of(Custody.OtherParent) })));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 needs_check -/- [child.custody]",
            harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer<Custody>.Unknown })));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 needs_check -/- [child.maintenance]",
            harness.All(Cohabiting(PartnerSituation.Employed, Common with { Custody = Answer.Of(Custody.Mine), Maintenance = Answer<Maintenance>.Unknown })));
    }

    [Fact]
    public void For_a_common_child_the_partner_must_also_work_study_or_be_unable_to_work()
    {
        const string Shared = "be income child:1 likely -/- | ch income child:1 needs_check -/- {bitte_pruefen_aufteilung_bund}";

        Assert.Equal(Shared, harness.All(Cohabiting(PartnerSituation.InEducation, Common)));
        Assert.Equal(Shared, harness.All(Cohabiting(PartnerSituation.UnableToWork | PartnerSituation.UnableToCare, Common)));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 not_applicable",
            harness.All(Cohabiting(PartnerSituation.UnableToWork, Common)));
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 needs_check -/- {bitte_pruefen_arbeitslos_weiterbildung_bund, bitte_pruefen_aufteilung_bund}",
            harness.All(Cohabiting(PartnerSituation.Unemployed, Common)));
        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.None, Common)));
        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.None, Common) with { PartnerSituation = Answer<PartnerSituation>.NotAsked }));
        Assert.Equal(
            "be income child:1 needs_check -/- [household.partner_situation] | ch income child:1 needs_check -/- [household.partner_situation] {bitte_pruefen_aufteilung_bund}",
            harness.All(Cohabiting(PartnerSituation.None, Common) with { PartnerSituation = Answer<PartnerSituation>.Unknown }));
    }

    [Fact]
    public void In_cohabitation_a_child_that_is_not_common_needs_parental_custody()
    {
        var other = Kid with { OtherParent = Answer.Of(OtherParent.SeparateHousehold) };

        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.None, other with { Custody = Answer.Of(Custody.OtherParent) })));
        Assert.Equal(Whole, harness.All(Cohabiting(PartnerSituation.None, other with { Custody = Answer.Of(Custody.Mine) })));
        Assert.Equal(Whole, harness.All(Cohabiting(PartnerSituation.None, other with { Custody = Answer.Of(Custody.Joint) })));
        Assert.Equal(Whole, harness.All(Cohabiting(PartnerSituation.None, other)));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [child.custody] | ch income child:1 needs_check 20000/- [child.custody]",
            harness.All(Cohabiting(PartnerSituation.None, other with { Custody = Answer<Custody>.Unknown })));
        Assert.Equal(
            "be income child:1 needs_check 10000/- [household.living_arrangement] | ch income child:1 needs_check 20000/- [household.living_arrangement]",
            harness.All(Cohabiting(PartnerSituation.None, other with { Custody = Answer.Of(Custody.OtherParent) }) with { LivingArrangement = Answer<LivingArrangement>.Unknown }));

        // Ausserhalb des Konkubinats gilt die Bedingung nicht.
        Assert.Equal(Whole, harness.All(Alone(other with { Custody = Answer.Of(Custody.OtherParent) })));
    }

    [Fact]
    public void An_unknown_other_parent_needs_a_check()
    {
        Assert.Equal(
            "be income child:1 needs_check 10000/- [child.other_parent] | ch income child:1 needs_check 20000/- [child.other_parent]",
            harness.All(Alone(Kid with { OtherParent = Answer<OtherParent>.Unknown })));
    }

    [Fact]
    public void Checks_drop_the_calculation()
    {
        Assert.All(
            harness.Evaluate(Alone(WithHolidays with { BirthYear = Answer.Of(2014) })).Lines,
            line =>
            {
                Assert.Equal(Applicability.NeedsCheck, line.Status);
                Assert.Null(line.Calculation);
            });
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount_or_no_deduction()
    {
        var withoutMaximum = new RuleHarness("kinderdrittbetreuung", new Dictionary<string, decimal?> { ["be:kinderdrittbetreuung.max"] = null });
        var withoutAgeLimit = new RuleHarness("kinderdrittbetreuung", new Dictionary<string, decimal?> { ["be:kinderdrittbetreuung.alter_unter"] = null });
        var withoutHolidayRate = new RuleHarness("kinderdrittbetreuung", new Dictionary<string, decimal?> { ["be:kinderdrittbetreuung.ferien_max_tag"] = null });
        var withoutNannyShare = new RuleHarness("kinderdrittbetreuung", new Dictionary<string, decimal?> { ["be:kinderdrittbetreuung.nanny_anteil"] = null });

        Assert.Equal("be income child:1 likely -/- | ch income child:1 likely 20000/3000", withoutMaximum.All(Alone(Kid)));
        Assert.Equal("be income child:1 not_applicable | ch income child:1 likely 20000/3000", withoutAgeLimit.All(Alone(Kid)));
        Assert.Equal("be income child:1 likely 10000/- | ch income child:1 likely 20000/3300", withoutHolidayRate.All(Alone(WithHolidays)));
        Assert.Equal(
            "be income child:1 likely 10000/- | ch income child:1 likely 20000/15000",
            withoutNannyShare.All(WithNanny(Alone(Kid))));
    }

    private string[] Used(TaxpayerProfile profile) =>
        [.. harness.Line(profile, JurisdictionId.Be, Scope.Child(1)).UsedParameters.Select(reference => reference.ToString())];

    private static TaxpayerProfile Alone(params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Divorced),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [Employee],
        Children = children,
    };

    /// <summary>Mit einer Nanny bzw. einem Au-pair mit einem Nettolohn von 20000.</summary>
    private static TaxpayerProfile WithNanny(TaxpayerProfile profile) =>
        profile with { Nanny = Answer.Of(true), NannyNetWage = Answer.Of(20000m) };

    private static TaxpayerProfile Couple(PersonAnswers spouse, params ChildAnswers[] children) =>
        RuleHarness.Couple(Employee, spouse) with { LivingArrangement = Answer.Of(LivingArrangement.WithSpouse), Children = children };

    private static TaxpayerProfile Cohabiting(PartnerSituation partner, params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Concubinage),
        PartnerSituation = Answer.Of(partner),
        Persons = [Employee],
        Children = children,
    };
}
