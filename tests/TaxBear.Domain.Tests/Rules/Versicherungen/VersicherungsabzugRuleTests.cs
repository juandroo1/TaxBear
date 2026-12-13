using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Versicherungen;

/// <summary>
/// Versicherungsabzug mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Kanton mit Vorsorge 4000 für Verheiratete
/// und 2000 für die übrigen, ohne Vorsorge bis 6000 bzw. 3000; Bund mit Vorsorge 3000 bzw. 1500, ohne Vorsorge 4500 bzw.
/// 2250. Zuschlag je Kind 500 beim Kanton und 600 beim Bund, je unterstützte Person 400 beim Bund. Der Anteil am Kinderabzug
/// und der Unterstützungsabzug folgen deren erfundenen Werten; Steuerjahr 2026.
/// </summary>
public sealed class VersicherungsabzugRuleTests
{
    /// <summary>Angestellt und in einer Pensionskasse versichert: leistet Beiträge an die 2. Säule.</summary>
    private static readonly PersonAnswers Member = new()
    {
        Employment = Answer.Of(Employment.EmployedMain),
        PensionFund = Answer.Of(PensionFund.Member),
    };

    /// <summary>Bezieht eine Rente der Pensionskasse und zahlt nicht in die Säule 3a ein: leistet keine Beiträge.</summary>
    private static readonly PersonAnswers Pensioner = new()
    {
        Employment = Answer.Of(Employment.Retired),
        PensionFund = Answer.Of(PensionFund.Pensioner),
        Pillar3a = Answer.Of(false),
    };

    /// <summary>Angestellt ohne Pensionskasse und ohne Säule 3a: leistet keine Beiträge.</summary>
    private static readonly PersonAnswers Employee = new()
    {
        Employment = Answer.Of(Employment.EmployedMain),
        PensionFund = Answer.Of(PensionFund.None),
        Pillar3a = Answer.Of(false),
    };

    /// <summary>Kind, das im Steuerjahr 10 wird, ohne anderen Elternteil, mit dem der Kinderabzug geteilt wird.</summary>
    private static readonly ChildAnswers Child = new()
    {
        BirthYear = Answer.Of(2016),
        Relationship = Answer.Of(ChildRelationship.Own),
        OtherParent = Answer.Of(OtherParent.None),
    };

    /// <summary>Wie <see cref="Child"/>, in getrennten Haushalten, gemeinsame elterliche Sorge, keine Kinderalimente: halber Abzug.</summary>
    private static readonly ChildAnswers SharedChild = Child with
    {
        OtherParent = Answer.Of(OtherParent.SeparateHousehold),
        Custody = Answer.Of(Custody.Joint),
        Maintenance = Answer.Of(Maintenance.None),
    };

    /// <summary>Volljährig (22 Jahre), Erstausbildung, lebt beim anderen Elternteil; die Person zahlt Kinderalimente.</summary>
    private static readonly ChildAnswers PaidStudent = Child with
    {
        BirthYear = Answer.Of(2004),
        OtherParent = Answer.Of(OtherParent.SeparateHousehold),
        Education = Answer.Of(Education.University),
        FirstEducation = Answer.Of(true),
        Maintenance = Answer.Of(Maintenance.ByMe),
        LivesWith = Answer.Of(LivesWith.OtherParent),
    };

    /// <summary>Die Mutter im Rentenalter, verwitwet, Einkommen 15000, Vermögen 20000; die Person leistet 7000 ohne Gegenleistung.</summary>
    private static readonly SupportedPersonAnswers Mother = new()
    {
        Relationship = Answer.Of(SupportedRelationship.Parent),
        Incapacity = Answer.Of(Incapacity.RetirementAge),
        MaritalStatus = Answer.Of(MaritalStatus.Widowed),
        ChildrenCount = Answer.Of(0),
        Income = Answer.Of(15000m),
        Wealth = Answer.Of(20000m),
        Abroad = Answer.Of(false),
        SocialBenefits = Answer.Of(SocialBenefits.None),
        CareNeeds = Answer.Of(CareNeeds.None),
        LivesWithMe = Answer.Of(false),
        Support = Answer.Of(7000m),
        Consideration = Answer.Of(false),
    };

    private readonly RuleHarness harness = new("versicherungsabzug");

    [Fact]
    public void With_pension_contributions_the_canton_gives_the_fixed_amount()
    {
        Assert.Equal("be income household likely 2000/2000 | ch income household likely 1500/-", harness.All(Single(Member)));
        Assert.Equal("be income household likely 2000/2000 | ch income household likely 1500/1000", harness.All(Single(Member, 1000)));
        Assert.Equal("be income household likely 2000/2000 | ch income household likely 1500/1500", harness.All(Single(Member, 5000)));
        Assert.Equal("fest: abzug=2000", Calculation(Single(Member, 1000), JurisdictionId.Be));
        Assert.Equal("kosten: kosten=1000 hoechstbetrag=1500 abzug=1000", Calculation(Single(Member, 1000), JurisdictionId.Ch));
        Assert.Equal("berechnungsweise: hoechstbetrag=1500", Calculation(Single(Member), JurisdictionId.Ch));
    }

    [Fact]
    public void Contributions_are_pension_fund_buy_ins_own_contributions_or_pillar_3a()
    {
        const string With = "be income household likely 2000/2000 | ch income household likely 1500/-";

        Assert.Equal(With, harness.All(Single(Employee with { PensionBuyIn = Answer.Of(true) })));
        Assert.Equal(With, harness.All(Single(Employee with { PensionContributions = Answer.Of(true) })));
        Assert.Equal(With, harness.All(Single(Employee with { Pillar3a = Answer.Of(true), Pillar3aAmount = Answer.Of(1000m) })));
        Assert.Equal("be income household likely 3000/- | ch income household likely 2250/-", harness.All(Single(Employee)));

        // Wer neben einer Rente der Pensionskasse erwerbstätig ist und in die Säule 3a einzahlt, leistet Beiträge; der Hinweis
        // der Säule 3a zur Rente vor dem Referenzalter betrifft nur deren Höchstbetrag.
        Assert.Equal(
            With,
            harness.All(Single(Pensioner with { Employment = Answer.Of(Employment.EmployedMain), Pillar3a = Answer.Of(true), Pillar3aAmount = Answer.Of(1000m) })));

        // Nur eine Rente der Pensionskasse ist kein Beitrag; ohne Erwerb gibt es auch keine Säule 3a.
        Assert.Equal("be income household likely 3000/- | ch income household likely 2250/-", harness.All(Single(Pensioner)));
        Assert.Equal(
            "be income household likely 3000/- | ch income household likely 2250/-",
            harness.All(Single(Pensioner with { Pillar3a = Answer.Of(true), Pillar3aAmount = Answer.Of(1000m) })));
    }

    [Fact]
    public void Without_contributions_premiums_count_between_minimum_and_maximum()
    {
        Assert.Equal("be income household likely 3000/2000 | ch income household likely 2250/1000", harness.All(Single(Pensioner, 1000)));
        Assert.Equal("be income household likely 3000/2500 | ch income household likely 2250/2250", harness.All(Single(Pensioner, 2500)));
        Assert.Equal("be income household likely 3000/3000 | ch income household likely 2250/2250", harness.All(Single(Pensioner, 4000)));
        Assert.Equal(
            "ohne_vorsorge: kosten=2500 mindestbetrag=2000 hoechstbetrag=3000 abzug=2500",
            Calculation(Single(Pensioner, 2500), JurisdictionId.Be));
        Assert.Equal(
            "ohne_vorsorge_berechnungsweise: mindestbetrag=2000 hoechstbetrag=3000",
            Calculation(Single(Pensioner), JurisdictionId.Be));
        Assert.Equal("berechnungsweise: hoechstbetrag=2250", Calculation(Single(Pensioner), JurisdictionId.Ch));
    }

    [Fact]
    public void Married_couples_have_their_own_amounts()
    {
        Assert.Equal("be income household likely 4000/4000 | ch income household likely 3000/-", harness.All(Couple(Member, Member)));
        Assert.Equal("be income household likely 6000/5000 | ch income household likely 4500/4500", harness.All(Couple(Pensioner, Pensioner, 5000)));
        Assert.Equal("be income household likely 6000/4000 | ch income household likely 4500/3000", harness.All(Couple(Pensioner, Pensioner, 3000)));

        // Getrennt lebende Ehegatten gehören zu den übrigen Steuerpflichtigen.
        var separated = Single(Member) with { MaritalStatus = Answer.Of(MaritalStatus.Separated) };
        Assert.Equal("be income household likely 2000/2000 | ch income household likely 1500/-", harness.All(separated));
    }

    [Fact]
    public void Costs_are_premiums_after_reduction_with_pillar_3b_and_interest()
    {
        var profile = Couple(Pensioner, Pensioner) with
        {
            InsurancePremiums = Answer.Of(3000m),
            PremiumReduction = Answer.Of(true),
            PremiumReductionAmount = Answer.Of(1000m),
            Pillar3bPremiums = Answer.Of(500m),
            SavingsInterest = Answer.Of(200m),
        };

        Assert.Equal("be income household likely 6000/4000 | ch income household likely 4500/2700", harness.All(profile));
        Assert.Equal("kosten: kosten=2700 hoechstbetrag=4500 abzug=2700", Calculation(profile, JurisdictionId.Ch));

        // Eine Verbilligung über den Prämien: Die Prämien zählen als null.
        Assert.Equal(
            "be income household likely 6000/4000 | ch income household likely 4500/700",
            harness.All(profile with { PremiumReductionAmount = Answer.Of(5000m) }));

        // Ohne Frage nach der Verbilligung zählt keine.
        Assert.Equal(
            "be income household likely 6000/4000 | ch income household likely 4500/3700",
            harness.All(profile with { PremiumReduction = Answer<bool>.NotAsked }));

        // Fehlt eine Angabe, fehlt der abziehbare Betrag, ohne offene Antwort.
        TaxpayerProfile[] incomplete =
        [
            profile with { InsurancePremiums = Answer<decimal>.Unknown },
            profile with { PremiumReduction = Answer<bool>.Unknown },
            profile with { PremiumReductionAmount = Answer<decimal>.Unknown },
            profile with { Pillar3bPremiums = Answer<decimal>.NotAsked },
            profile with { SavingsInterest = Answer<decimal>.Unknown },
        ];
        Assert.All(incomplete, open => Assert.Equal("be income household likely 6000/- | ch income household likely 4500/-", harness.All(open)));
    }

    [Fact]
    public void Without_costs_there_is_no_federal_deduction()
    {
        var covered = Single(Pensioner) with
        {
            InsurancePremiums = Answer.Of(1000m),
            PremiumReduction = Answer.Of(true),
            PremiumReductionAmount = Answer.Of(1000m),
            Pillar3bPremiums = Answer.Of(0m),
            SavingsInterest = Answer.Of(0m),
        };

        Assert.Equal("be income household likely 3000/2000 | ch income household not_applicable", harness.All(covered));
        Assert.Equal("be income household likely 2000/2000 | ch income household not_applicable", harness.All(covered with { Persons = [Member] }));
    }

    [Fact]
    public void If_only_one_spouse_contributes_the_amount_needs_a_check()
    {
        var profile = Couple(Member, Pensioner, 5000);

        Assert.Equal(
            "be income household needs_check 4000/4000 {bitte_pruefen_vorsorge_ein_ehegatte} | ch income household needs_check 3000/- {bitte_pruefen_vorsorge_ein_ehegatte}",
            harness.All(profile));
        Assert.Equal("fest: abzug=4000", Calculation(profile, JurisdictionId.Be));
        Assert.Equal("berechnungsweise: hoechstbetrag=3000", Calculation(profile, JurisdictionId.Ch));
    }

    [Fact]
    public void Open_contributions_leave_the_amounts_open()
    {
        var unknownFund = Pensioner with { PensionFund = Answer<PensionFund>.Unknown };

        Assert.Equal(
            "be income household needs_check -/- [person.pension_fund] | ch income household needs_check -/- [person.pension_fund]",
            harness.All(Single(unknownFund, 1000)));
        Assert.Equal("-", Calculation(Single(unknownFund, 1000), JurisdictionId.Be));
        Assert.Equal(
            "be income household needs_check -/- [person.pension_buy_in] | ch income household needs_check -/- [person.pension_buy_in]",
            harness.All(Single(Pensioner with { PensionBuyIn = Answer<bool>.Unknown }, 1000)));
        Assert.Equal(
            "be income household needs_check -/- [person.pension_contributions] | ch income household needs_check -/- [person.pension_contributions]",
            harness.All(Single(Pensioner with { PensionContributions = Answer<bool>.Unknown }, 1000)));

        // Leistet der andere Ehegatte Beiträge, gelten beim Kanton die Beträge mit Vorsorge; beim Bund bleibt offen, ob nur
        // einer von beiden sie leistet.
        Assert.Equal(
            "be income household needs_check 4000/4000 [person.pension_fund] | ch income household needs_check 3000/- [person.pension_fund]",
            harness.All(Couple(Member, unknownFund, 5000)));
        Assert.Equal(
            "be income household needs_check -/- [person.pension_fund] | ch income household needs_check -/- [person.pension_fund]",
            harness.All(Couple(Pensioner, unknownFund, 5000)));
    }

    [Fact]
    public void An_open_pillar_3a_leaves_the_amounts_open()
    {
        Assert.Equal(
            "be income household needs_check -/- [person.pillar_3a] | ch income household needs_check -/- [person.pillar_3a]",
            harness.All(Single(Employee with { Pillar3a = Answer<bool>.Unknown }, 1000)));

        // Ein Verlust aus selbständiger Erwerbstätigkeit lässt offen, ob die Beiträge an die Säule 3a abziehbar sind.
        var loss = Employee with
        {
            Employment = Answer.Of(Employment.SelfEmployedMain | Employment.EmployedSide),
            SelfEmploymentIncome = Answer.Of(-1000m),
            Pillar3a = Answer.Of(true),
        };
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_saeule_3a} | ch income household needs_check -/- {bitte_pruefen_saeule_3a}",
            harness.All(Single(loss, 1000)));
    }

    [Fact]
    public void An_open_marital_status_leaves_the_amounts_open() =>
        Assert.Equal(
            "be income household needs_check -/- [household.marital_status] | ch income household needs_check -/- [household.marital_status]",
            harness.All(Single(Member, 1000) with { MaritalStatus = Answer<MaritalStatus>.Unknown }));

    [Fact]
    public void Each_child_with_child_deduction_adds_a_surcharge()
    {
        var profile = Single(Member) with { Children = [Child] };

        Assert.Equal("be income household likely 2500/2500 | ch income household likely 2100/-", harness.All(profile));
        Assert.Equal("fest_kinder: zuschlaege=500 abzug=2500", Calculation(profile, JurisdictionId.Be));
        Assert.Equal("berechnungsweise_kinder: hoechstbetrag=1500 zuschlaege=600", Calculation(profile, JurisdictionId.Ch));
        Assert.Equal(
            "be income household likely 3000/3000 | ch income household likely 2700/-",
            harness.All(profile with { Children = [Child, Child] }));

        var withCosts = Single(Pensioner, 2500) with { Children = [Child] };
        Assert.Equal("be income household likely 3500/3000 | ch income household likely 2850/2500", harness.All(withCosts));
        Assert.Equal(
            "ohne_vorsorge_kinder: kosten=2500 mindestbetrag=2000 hoechstbetrag=3000 zuschlaege=500 abzug=3000",
            Calculation(withCosts, JurisdictionId.Be));
        Assert.Equal(
            "kosten_kinder: kosten=2500 hoechstbetrag=2250 zuschlaege=600 abzug=2500",
            Calculation(withCosts, JurisdictionId.Ch));
        Assert.Equal(
            "ohne_vorsorge_berechnungsweise_kinder: mindestbetrag=2000 hoechstbetrag=3000 zuschlaege=500",
            Calculation(Single(Pensioner) with { Children = [Child] }, JurisdictionId.Be));
    }

    [Fact]
    public void The_surcharge_follows_the_share_of_the_child_deduction()
    {
        Assert.Equal("be income household likely 2250/2250 | ch income household likely 1800/-", harness.All(Single(Member) with { Children = [SharedChild] }));

        // Kinderalimente an den anderen Elternteil: Den Kinderabzug und den Zuschlag hat, wer sie versteuert.
        var paid = SharedChild with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent) };
        Assert.Equal("be income household likely 2000/2000 | ch income household likely 1500/-", harness.All(Single(Member) with { Children = [paid] }));
    }

    [Fact]
    public void An_open_child_deduction_counts_the_whole_surcharge_and_refers_to_it()
    {
        var open = Child with { OtherParent = Answer<OtherParent>.Unknown };

        Assert.Equal(
            "be income household needs_check 2500/- [child.other_parent] {bitte_pruefen_kinderabzug} | ch income household needs_check 2100/- [child.other_parent] {bitte_pruefen_kinderabzug}",
            harness.All(Single(Member) with { Children = [open] }));
        Assert.Equal("-", Calculation(Single(Member) with { Children = [open] }, JurisdictionId.Be));
    }

    [Fact]
    public void If_both_parents_contribute_to_an_adult_child_the_support_deduction_decides_the_surcharge()
    {
        // Ohne Kinderabzug: Hat die Person den Unterstützungsabzug, beim Kanton der halbe Zuschlag (StG Art. 40 Abs. 9), beim
        // Bund der Zuschlag für unterstützte Personen mit dem Nachweis der Prämien (KS 30, Ziffer 14.10.2).
        Assert.Equal(
            "be income household likely 2250/2250 | ch income household needs_check 1900/- {bitte_pruefen_volljaehriges_kind_bund}",
            harness.All(Single(Member) with { Children = [PaidStudent] }));
        Assert.Equal("berechnungsweise_unterstuetzte: hoechstbetrag=1500 zuschlaege=400", Calculation(Single(Member) with { Children = [PaidStudent] }, JurisdictionId.Ch));

        // Ist der Unterstützungsabzug offen, «Bitte prüfen» mit dem Zuschlag im Höchstbetrag; gilt er nicht, kein Zuschlag.
        Assert.Equal(
            "be income household needs_check 2250/- {bitte_pruefen_unterstuetzungsabzug} | ch income household needs_check 1900/- {bitte_pruefen_volljaehriges_kind_bund, bitte_pruefen_unterstuetzte_person_bund}",
            harness.All(Single(Member) with { Children = [PaidStudent with { MaintenanceAmount = Answer<decimal>.Unknown }] }));
        Assert.Equal(
            "be income household likely 2000/2000 | ch income household likely 1500/-",
            harness.All(Single(Member) with { Children = [PaidStudent with { MaintenanceAmount = Answer.Of(3999m) }] }));

        // Mit dem Kinderabzug: der ganze Zuschlag beim Kanton, beim Bund der Zuschlag je Kind.
        var higher = PaidStudent with { HigherNetIncome = Answer.Of(true) };
        Assert.Equal(
            "be income household needs_check 2500/- {bitte_pruefen_unterstuetzungsabzug} | ch income household needs_check 2100/- {bitte_pruefen_volljaehriges_kind_bund}",
            harness.All(Single(Member) with { Children = [higher] }));
    }

    [Fact]
    public void Supported_persons_add_a_surcharge_at_the_federal_level_if_the_support_deduction_applies()
    {
        var profile = Single(Member, 5000) with { SupportedPersons = [Mother] };

        Assert.Equal("be income household likely 2000/2000 | ch income household likely 1900/1900", harness.All(profile));
        Assert.Equal("kosten_unterstuetzte: kosten=5000 hoechstbetrag=1500 zuschlaege=400 abzug=1900", Calculation(profile, JurisdictionId.Ch));

        // Offen: «Bitte prüfen» mit dem Zuschlag im Höchstbetrag; gilt der Unterstützungsabzug nicht, kein Zuschlag.
        Assert.Equal(
            "be income household likely 2000/2000 | ch income household needs_check 1900/- {bitte_pruefen_unterstuetzte_person_bund}",
            harness.All(profile with { SupportedPersons = [Mother with { Income = Answer<decimal>.Unknown }] }));
        Assert.Equal(
            "be income household likely 2000/2000 | ch income household likely 1500/1500",
            harness.All(profile with { SupportedPersons = [Mother with { Consideration = Answer.Of(true) }] }));

        // Mit Kindern und unterstützten Personen; ohne Kosten nur die Berechnungsweise.
        Assert.Equal(
            "kosten_kinder_unterstuetzte: kosten=5000 hoechstbetrag=1500 zuschlaege=1000 abzug=2500",
            Calculation(profile with { Children = [Child] }, JurisdictionId.Ch));
        Assert.Equal(
            "berechnungsweise_kinder_unterstuetzte: hoechstbetrag=1500 zuschlaege=1000",
            Calculation(Single(Member) with { Children = [Child], SupportedPersons = [Mother] }, JurisdictionId.Ch));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount()
    {
        var withoutSurcharge = new RuleHarness("versicherungsabzug", new Dictionary<string, decimal?> { ["ch:versicherungsabzug.zuschlag_kind"] = null });
        var withoutFixed = new RuleHarness("versicherungsabzug", new Dictionary<string, decimal?> { ["be:versicherungsabzug.uebrige_mit_vorsorge"] = null });

        Assert.Equal(
            "be income household likely 2500/2500 | ch income household likely -/-",
            withoutSurcharge.All(Single(Member, 5000) with { Children = [Child] }));
        Assert.Equal("be income household likely 3000/- | ch income household likely 2250/2250", withoutFixed.All(Single(Pensioner, 2500)));
        Assert.Equal("-", RuleHarness.Calculation(withoutFixed.Line(Single(Pensioner, 2500), JurisdictionId.Be, Scope.Household)));
    }

    private string Calculation(TaxpayerProfile profile, JurisdictionId jurisdiction) =>
        RuleHarness.Calculation(harness.Line(profile, jurisdiction, Scope.Household));

    private static TaxpayerProfile Single(PersonAnswers person, decimal? premiums = null) => Costs(
        new TaxpayerProfile
        {
            MaritalStatus = Answer.Of(MaritalStatus.Single),
            LivingArrangement = Answer.Of(LivingArrangement.Alone),
            Persons = [person],
        },
        premiums);

    private static TaxpayerProfile Couple(PersonAnswers first, PersonAnswers second, decimal? premiums = null) =>
        Costs(RuleHarness.Couple(first, second), premiums);

    /// <summary>Prämien ohne Verbilligung, ohne Säule 3b und ohne Zinsen; ohne Betrag nicht gefragt.</summary>
    private static TaxpayerProfile Costs(TaxpayerProfile profile, decimal? premiums) => premiums is not { } amount ? profile : profile with
    {
        InsurancePremiums = Answer.Of(amount),
        PremiumReduction = Answer.Of(false),
        Pillar3bPremiums = Answer.Of(0m),
        SavingsInterest = Answer.Of(0m),
    };
}
