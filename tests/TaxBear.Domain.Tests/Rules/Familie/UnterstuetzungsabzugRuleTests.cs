using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Unterstützungsabzug mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): 4000 beim Kanton und 6000 beim Bund;
/// bedürftig mit einem Einkommen bis 18000 bzw. 19000 für Alleinstehende und 26000 bzw. 27000 für Verheiratete, je Kind
/// 1500 bzw. 1600 mehr, und einem Vermögen unter 40000 bzw. 45000. Der Anteil am Kinderabzug folgt dessen erfundenen
/// Werten; Steuerjahr 2026.
/// </summary>
public sealed class UnterstuetzungsabzugRuleTests
{
    private const string Both = "be income supported_person:1 likely 4000/4000 | ch income supported_person:1 likely 6000/6000";
    private const string CantonOnly = "be income supported_person:1 likely 4000/4000 | ch income supported_person:1 not_applicable";
    private const string FederalOnly = "be income supported_person:1 not_applicable | ch income supported_person:1 likely 6000/6000";
    private const string None = "be income supported_person:1 not_applicable | ch income supported_person:1 not_applicable";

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

    /// <summary>Volljährig (22 Jahre), Erstausbildung, lebt beim anderen Elternteil; die Person zahlt Kinderalimente.</summary>
    private static readonly ChildAnswers PaidStudent = new()
    {
        BirthYear = Answer.Of(2004),
        Relationship = Answer.Of(ChildRelationship.Own),
        OtherParent = Answer.Of(OtherParent.SeparateHousehold),
        Education = Answer.Of(Education.University),
        FirstEducation = Answer.Of(true),
        Maintenance = Answer.Of(Maintenance.ByMe),
        LivesWith = Answer.Of(LivesWith.OtherParent),
    };

    private readonly RuleHarness harness = new("unterstuetzungsabzug");

    [Fact]
    public void Incapable_and_needy_persons_get_it_if_the_payments_reach_it()
    {
        Assert.Equal(Both, harness.All(Supporting(Mother)));
        Assert.Equal("-", RuleHarness.Calculation(harness.Line(Supporting(Mother), JurisdictionId.Be, Scope.SupportedPerson(1))));
        Assert.Equal(
            "be income supported_person:1 likely 4000/4000 | be income supported_person:2 not_applicable | ch income supported_person:1 likely 6000/6000 | ch income supported_person:2 not_applicable",
            harness.All(Supporting(Mother, Mother with { Incapacity = Answer.Of(Incapacity.None) })));
        Assert.Equal(string.Empty, harness.All(new TaxpayerProfile()));
    }

    /// <summary>Leistungen mindestens in der Höhe des Abzugs, sonst gibt es keinen, auch keinen gekürzten.</summary>
    [Fact]
    public void The_payments_must_reach_the_deduction()
    {
        Assert.Equal(CantonOnly, harness.All(Supporting(Mother with { Support = Answer.Of(5999m) })));
        Assert.Equal(Both, harness.All(Supporting(Mother with { Support = Answer.Of(6000m) })));
        Assert.Equal(None, harness.All(Supporting(Mother with { Support = Answer.Of(3999m) })));
        Assert.Equal(Both, harness.All(Supporting(Mother with { Support = Answer<decimal>.NotAsked })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.support] | ch income supported_person:1 needs_check 6000/- [supported_person.support]",
            harness.All(Supporting(Mother with { Support = Answer<decimal>.Unknown })));
    }

    [Fact]
    public void Partners_in_cohabitation_do_not_get_it()
    {
        Assert.Equal(None, harness.All(Supporting(Mother with { Relationship = Answer.Of(SupportedRelationship.Partner) })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.relationship] | ch income supported_person:1 needs_check 6000/- [supported_person.relationship]",
            harness.All(Supporting(Mother with { Relationship = Answer<SupportedRelationship>.Unknown })));
        Assert.Equal(Both, harness.All(Supporting(Mother with { Relationship = Answer.Of(SupportedRelationship.Other) })));
    }

    /// <summary>Gegenleistungen schliessen den Abzug beim Bund aus (KS 30, Ziffer 11); die Quellen des Kantons nennen das nicht.</summary>
    [Fact]
    public void Consideration_excludes_it_at_the_federal_level()
    {
        Assert.Equal(CantonOnly, harness.All(Supporting(Mother with { Consideration = Answer.Of(true) })));
        Assert.Equal(
            "be income supported_person:1 likely 4000/4000 | ch income supported_person:1 needs_check 6000/- [supported_person.consideration]",
            harness.All(Supporting(Mother with { Consideration = Answer<bool>.Unknown })));
    }

    [Theory]
    [InlineData(Incapacity.FirstEducation, Both)]
    [InlineData(Incapacity.IllnessOrDisability, Both)]
    [InlineData(Incapacity.AsylumSeeker, Both)]
    [InlineData(Incapacity.None, None)]
    [InlineData(
        Incapacity.Minor,
        "be income supported_person:1 needs_check 4000/- {bitte_pruefen_minderjaehrig} | ch income supported_person:1 needs_check 6000/- {bitte_pruefen_minderjaehrig}")]
    [InlineData(
        Incapacity.Unemployed,
        "be income supported_person:1 needs_check 4000/- {bitte_pruefen_arbeitslos_kanton} | ch income supported_person:1 needs_check 6000/- {bitte_pruefen_arbeitslos_alleinerziehend_bund}")]
    [InlineData(
        Incapacity.SingleParent,
        "be income supported_person:1 not_applicable | ch income supported_person:1 needs_check 6000/- {bitte_pruefen_arbeitslos_alleinerziehend_bund}")]
    public void The_person_must_be_unable_to_work(Incapacity incapacity, string expected)
    {
        Assert.Equal(expected, harness.All(Supporting(Mother with { Incapacity = Answer.Of(incapacity) })));
    }

    [Fact]
    public void Open_or_missing_incapacity()
    {
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.incapacity] | ch income supported_person:1 needs_check 6000/- [supported_person.incapacity]",
            harness.All(Supporting(Mother with { Incapacity = Answer<Incapacity>.Unknown })));
        Assert.Equal(Both, harness.All(Supporting(Mother with { Incapacity = Answer<Incapacity>.NotAsked })));
    }

    [Fact]
    public void The_person_must_be_needy()
    {
        Assert.Equal(Both, harness.All(Supporting(Mother with { SocialBenefits = Answer.Of(SocialBenefits.SocialAssistance), Income = Answer.Of(50000m) })));
        Assert.Equal(None, harness.All(Supporting(Mother with { SocialBenefits = Answer.Of(SocialBenefits.SupplementaryBenefits) })));

        Assert.Equal(Both, harness.All(Supporting(Mother with { Income = Answer.Of(18000m) })));
        Assert.Equal(FederalOnly, harness.All(Supporting(Mother with { Income = Answer.Of(18500m) })));
        Assert.Equal(None, harness.All(Supporting(Mother with { Income = Answer.Of(19001m) })));
        Assert.Equal(FederalOnly, harness.All(Supporting(Mother with { Wealth = Answer.Of(40000m) })));
        Assert.Equal(None, harness.All(Supporting(Mother with { Wealth = Answer.Of(45000m) })));
        Assert.Equal(Both, harness.All(Supporting(Mother with { Income = Answer<decimal>.NotAsked, Wealth = Answer<decimal>.NotAsked })));
    }

    [Fact]
    public void Open_answers_on_the_need_need_a_check()
    {
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- {bitte_pruefen_ausland} | ch income supported_person:1 needs_check 6000/- {bitte_pruefen_ausland}",
            harness.All(Supporting(Mother with { Abroad = Answer.Of(true), Income = Answer.Of(50000m) })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.abroad] | ch income supported_person:1 needs_check 6000/- [supported_person.abroad]",
            harness.All(Supporting(Mother with { Abroad = Answer<bool>.Unknown })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.social_benefits] | ch income supported_person:1 needs_check 6000/- [supported_person.social_benefits]",
            harness.All(Supporting(Mother with { SocialBenefits = Answer<SocialBenefits>.Unknown })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.income] | ch income supported_person:1 needs_check 6000/- [supported_person.income]",
            harness.All(Supporting(Mother with { Income = Answer<decimal>.Unknown })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.wealth] | ch income supported_person:1 needs_check 6000/- [supported_person.wealth]",
            harness.All(Supporting(Mother with { Wealth = Answer<decimal>.Unknown })));
    }

    /// <summary>Verheiratete unterstützte Person: Grenze für Verheiratete; ob es einen oder zwei Abzüge gibt, bleibt offen.</summary>
    [Fact]
    public void Married_supported_persons_need_a_check()
    {
        var married = Mother with { MaritalStatus = Answer.Of(MaritalStatus.Married), Income = Answer.Of(26000m) };

        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- {bitte_pruefen_ehepaar} | ch income supported_person:1 needs_check 6000/- {bitte_pruefen_ehepaar}",
            harness.All(Supporting(married)));
        Assert.Equal(
            "be income supported_person:1 not_applicable | ch income supported_person:1 needs_check 6000/- {bitte_pruefen_ehepaar}",
            harness.All(Supporting(married with { Income = Answer.Of(26500m) })));
    }

    /// <summary>Ein nicht gefragter Zivilstand ist nicht hinderlich; ein offener bleibt offen, wo er den Ausgang bestimmt.</summary>
    [Fact]
    public void An_open_or_missing_marital_status()
    {
        Assert.Equal(Both, harness.All(Supporting(Mother with { MaritalStatus = Answer<MaritalStatus>.NotAsked, Income = Answer.Of(20000m) })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.marital_status] | ch income supported_person:1 needs_check 6000/- [supported_person.marital_status]",
            harness.All(Supporting(Mother with { MaritalStatus = Answer<MaritalStatus>.Unknown, Income = Answer.Of(20000m) })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.marital_status] | ch income supported_person:1 needs_check 6000/- [supported_person.marital_status]",
            harness.All(Supporting(Mother with { MaritalStatus = Answer<MaritalStatus>.Unknown })));
    }

    /// <summary>Kinder der unterstützten Person erhöhen die Grenze; ob ganz oder halb, bleibt offen, wo es den Ausgang bestimmt.</summary>
    [Fact]
    public void Children_of_the_supported_person_raise_the_income_limit()
    {
        var withChildren = Mother with { ChildrenCount = Answer.Of(2) };

        Assert.Equal(Both, harness.All(Supporting(withChildren with { Income = Answer.Of(19500m) })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- {bitte_pruefen_zuschlag_kind} | ch income supported_person:1 likely 6000/6000",
            harness.All(Supporting(withChildren with { Income = Answer.Of(20000m) })));
        Assert.Equal(None, harness.All(Supporting(withChildren with { Income = Answer.Of(22201m) })));

        Assert.Equal(Both, harness.All(Supporting(Mother with { ChildrenCount = Answer<int>.Unknown })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.children_count] | ch income supported_person:1 needs_check 6000/- [supported_person.children_count]",
            harness.All(Supporting(Mother with { ChildrenCount = Answer<int>.Unknown, Income = Answer.Of(20000m) })));
    }

    /// <summary>Kanton: Nachkommen und Eltern mit dauernder Pflege oder im Heim ohne Prüfung von Erwerbsunfähigkeit und Bedürftigkeit.</summary>
    [Fact]
    public void The_canton_grants_it_for_relatives_in_permanent_care_or_a_home()
    {
        var cared = Mother with { Incapacity = Answer.Of(Incapacity.None), Income = Answer.Of(50000m), CareNeeds = Answer.Of(CareNeeds.PermanentCare) };

        Assert.Equal(CantonOnly, harness.All(Supporting(cared)));
        Assert.Equal(CantonOnly, harness.All(Supporting(cared with { CareNeeds = Answer.Of(CareNeeds.NursingHome) })));
        Assert.Equal(None, harness.All(Supporting(cared with { Relationship = Answer.Of(SupportedRelationship.OtherRelative) })));
        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- [supported_person.care_needs] | ch income supported_person:1 not_applicable",
            harness.All(Supporting(cared with { CareNeeds = Answer<CareNeeds>.Unknown })));
    }

    /// <summary>Mehrkosten behinderter Nachkommen beim Kanton: «Bitte prüfen», wenn der Abzug nicht schon sonst gilt (Frage 38).</summary>
    [Fact]
    public void Disabled_descendants_need_a_check_at_the_canton()
    {
        var son = Mother with
        {
            Relationship = Answer.Of(SupportedRelationship.Child),
            Incapacity = Answer.Of(Incapacity.None),
            MaritalStatus = Answer.Of(MaritalStatus.Single),
            Income = Answer.Of(50000m),
            CareNeeds = Answer.Of(CareNeeds.Disability),
        };

        Assert.Equal(
            "be income supported_person:1 needs_check 4000/- {bitte_pruefen_behinderte_nachkommen_kanton} | ch income supported_person:1 not_applicable",
            harness.All(Supporting(son)));
        Assert.Equal(Both, harness.All(Supporting(son with { Incapacity = Answer.Of(Incapacity.IllnessOrDisability), Income = Answer.Of(10000m) })));
        Assert.Equal(None, harness.All(Supporting(son with { Relationship = Answer.Of(SupportedRelationship.Parent) })));
    }

    /// <summary>
    /// Ein volljähriges Kind, für das beide Eltern Beiträge leisten und dessen anderer Elternteil den Kinderabzug hat: die
    /// Kinderalimente als Leistungen, Einkommen und Vermögen des Kindes, nur in Erstausbildung.
    /// </summary>
    [Fact]
    public void An_adult_child_whose_other_parent_has_the_child_deduction()
    {
        Assert.Equal("be income child:1 likely 4000/4000 | ch income child:1 likely 6000/6000", harness.All(Paying(PaidStudent)));
        Assert.Equal(
            "be income child:1 likely 4000/4000 | ch income child:1 not_applicable",
            harness.All(Paying(PaidStudent with { MaintenanceAmount = Answer.Of(5000m) })));
        Assert.Equal("be income child:1 likely 4000/4000 | ch income child:1 likely 6000/6000", harness.All(Paying(PaidStudent with { Income = Answer.Of(18000m) })));
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 likely 6000/6000",
            harness.All(Paying(PaidStudent with { Income = Answer.Of(18500m) })));
        Assert.Equal(
            "be income child:1 needs_check 4000/- [child.maintenance_amount] | ch income child:1 needs_check 6000/- [child.maintenance_amount]",
            harness.All(Paying(PaidStudent with { MaintenanceAmount = Answer<decimal>.Unknown })));
    }

    [Fact]
    public void Other_children_do_not_get_it()
    {
        const string NoChild = "be income child:1 not_applicable | ch income child:1 not_applicable";

        Assert.Equal(NoChild, harness.All(Paying(PaidStudent with { FirstEducation = Answer.Of(false) })));
        Assert.Equal(NoChild, harness.All(Paying(PaidStudent with { HigherNetIncome = Answer.Of(true) })));
        Assert.Equal(NoChild, harness.All(Paying(PaidStudent with { BirthYear = Answer.Of(2012), Education = Answer.Of(Education.MiddleSchool) })));
        Assert.Equal(NoChild, harness.All(Paying(PaidStudent with { OtherParent = Answer.Of(OtherParent.None) })));

        // Ist offen, wer den Kinderabzug hat, kommt der Unterstützungsabzug nur für ein volljähriges Kind in Frage.
        Assert.Equal(
            NoChild,
            harness.All(Paying(PaidStudent with { BirthYear = Answer.Of(2012), Education = Answer.Of(Education.MiddleSchool), OtherParent = Answer<OtherParent>.Unknown })));
    }

    [Fact]
    public void Unclear_children_need_a_check()
    {
        Assert.Equal(
            "be income child:1 needs_check 4000/- {bitte_pruefen_pflegekind} | ch income child:1 needs_check 6000/- {bitte_pruefen_pflegekind}",
            harness.All(Paying(PaidStudent with { Relationship = Answer.Of(ChildRelationship.Foster) })));
        Assert.Equal(
            "be income child:1 needs_check 4000/- {bitte_pruefen_kinderabzug} | ch income child:1 needs_check 6000/- {bitte_pruefen_kinderabzug}",
            harness.All(Paying(PaidStudent with { HigherContributions = Answer<bool>.Unknown })));

        // Ist das Kindesverhältnis offen, kann es ein Pflegekind sein, auch bei einem minderjährigen Kind (Task 002/4.5).
        const string OpenRelationship = "be income child:1 needs_check 4000/- [child.relationship] | ch income child:1 needs_check 6000/- [child.relationship]";
        Assert.Equal(OpenRelationship, harness.All(Paying(PaidStudent with { Relationship = Answer<ChildRelationship>.Unknown })));
        Assert.Equal(
            OpenRelationship,
            harness.All(Paying(PaidStudent with { Relationship = Answer<ChildRelationship>.Unknown, BirthYear = Answer.Of(2016), Education = Answer.Of(Education.PrimarySchool) })));

        // Im Konkubinat leisten beide Eltern Beiträge, auch ohne Kinderalimente; ob die Naturalleistungen den Abzug
        // erreichen, kennt TaxBear nicht.
        var together = PaidStudent with
        {
            OtherParent = Answer.Of(OtherParent.Partner),
            LivesWith = Answer.Of(LivesWith.Me),
            Maintenance = Answer.Of(Maintenance.None),
            HigherNetIncome = Answer.Of(false),
        };
        Assert.Equal(
            "be income child:1 needs_check 4000/- {bitte_pruefen_leistungen_kind} | ch income child:1 needs_check 6000/- {bitte_pruefen_leistungen_kind}",
            harness.All(Paying(together)));
    }

    [Fact]
    public void Each_line_names_the_parameters_it_read()
    {
        Assert.Equal(
            [
                "be:unterstuetzungsabzug.betrag",
                "be:unterstuetzung.einkommen_grenze_alleinstehend",
                "be:unterstuetzung.einkommen_grenze_verheiratet",
                "be:unterstuetzung.vermoegen_grenze",
            ],
            harness.Line(Supporting(Mother), JurisdictionId.Be, Scope.SupportedPerson(1)).UsedParameters.Select(reference => reference.ToString()));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_deduction()
    {
        var withoutAmount = new RuleHarness("unterstuetzungsabzug", new Dictionary<string, decimal?> { ["be:unterstuetzungsabzug.betrag"] = null });
        var withoutWealthLimit = new RuleHarness("unterstuetzungsabzug", new Dictionary<string, decimal?> { ["ch:unterstuetzung.vermoegen_grenze"] = null });

        Assert.Equal(FederalOnly, withoutAmount.All(Supporting(Mother)));
        Assert.Equal(CantonOnly, withoutWealthLimit.All(Supporting(Mother)));
    }

    private static TaxpayerProfile Supporting(params SupportedPersonAnswers[] persons) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }],
        SupportedPersons = persons,
    };

    private static TaxpayerProfile Paying(ChildAnswers child) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Divorced),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }],
        Children = [child],
    };
}
