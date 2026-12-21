using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Uebriges;

/// <summary>
/// Abzug für kleine bis mittlere Einkommen mit erfundenen Werten (<see cref="RuleHarness.Invented"/>), nur beim Kanton:
/// 1000 für Alleinstehende und 2000 für Verheiratete, je Kind 500, voll bis 15000 bzw. 20000, darüber je 1000 um 100 bzw.
/// 200 weniger; anrechenbar sind 10 Prozent des Vermögens. Der Anteil am Kinderabzug und der Unterstützungsabzug folgen
/// deren erfundenen Werten; Steuerjahr 2026.
/// </summary>
public sealed class KleineEinkommenRuleTests
{
    private const string Federal = " | ch income household not_offered";

    /// <summary>Kind, das im Steuerjahr 10 wird, ohne anderen Elternteil, mit dem der Kinderabzug geteilt wird: ganzer Abzug.</summary>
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

    /// <summary>Der volljährige Sohn mit Behinderung, den die Person unterstützt und der bei ihr lebt.</summary>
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
    };

    private readonly RuleHarness harness = new("kleine-einkommen");

    /// <summary>Ohne steuerbares Einkommen der volle Abzug als Höchstbetrag mit der Berechnungsweise (AK-2.3).</summary>
    [Fact]
    public void Without_taxable_income_the_full_deduction_is_the_maximum()
    {
        Assert.Equal("be income household automatic 1000/-" + Federal, harness.All(Single()));
        Assert.Equal("berechnungsweise: betrag=1000 grenze=15000 schritt=1000 reduktion=100", Calculation(Single()));
        Assert.Equal("be income household automatic 2000/-" + Federal, harness.All(Married()));
        Assert.Equal("berechnungsweise: betrag=2000 grenze=20000 schritt=1000 reduktion=200", Calculation(Married()));

        // Verheiratete auch mit je eigenem Haushalt.
        Assert.Equal(
            "be income household automatic 2000/-" + Federal,
            harness.All(Married() with { LivingArrangement = Answer.Of(LivingArrangement.SeparateHouseholds) }));
    }

    /// <summary>Der Zivilstand bestimmt nur die Beträge; ist er offen, fehlen sie ohne offene Antwort.</summary>
    [Fact]
    public void An_open_marital_status_leaves_the_amounts_open()
    {
        Assert.Equal("be income household automatic -/-" + Federal, harness.All(Single() with { MaritalStatus = Answer<MaritalStatus>.Unknown }));
        Assert.Equal("be income household automatic -/-" + Federal, harness.All(Single() with { MaritalStatus = Answer<MaritalStatus>.NotAsked }));
    }

    [Fact]
    public void Up_to_the_limit_the_full_deduction_applies()
    {
        var profile = Taxable(Single(), 14000, 10000);

        Assert.Equal("be income household automatic 1000/1000" + Federal, harness.All(profile));
        Assert.Equal("voll: einkommen=15000 grenze=15000 abzug=1000", Calculation(profile));
        Assert.Equal(
            [
                "be:kleine_einkommen.betrag_alleinstehend",
                "be:kleine_einkommen.grenze_alleinstehend",
                "be:kleine_einkommen.reduktion_alleinstehend",
                "be:kleine_einkommen.reduktion_schritt",
                "be:kleine_einkommen.vermoegen_prozent",
            ],
            harness.Line(profile, JurisdictionId.Be, Scope.Household).UsedParameters.Select(reference => reference.ToString()));

        // Fehlt das Vermögen, zählt es als null; der Betrag ist dann nur ein Höchstbetrag.
        Assert.Equal("be income household automatic 1000/-" + Federal, harness.All(Taxable(Single(), 14000, null)));
    }

    /// <summary>Über der Grenze nur der volle Abzug als Höchstbetrag, ausser er ist schon nach ganzen Schritten aufgebraucht (Frage 36).</summary>
    [Theory]
    [InlineData(15001, 0, "be income household automatic 1000/-")]
    [InlineData(24999, 0, "be income household automatic 1000/-")]
    [InlineData(25000, 0, "be income household not_applicable")]
    [InlineData(14000, 110000, "be income household not_applicable")]
    public void Above_the_limit_only_the_maximum_shows_unless_it_is_used_up(int income, int wealth, string expected)
    {
        Assert.Equal(expected + Federal, harness.All(Taxable(Single(), income, wealth)));
    }

    [Fact]
    public void Married_couples_have_their_own_limit_and_reduction()
    {
        Assert.Equal("be income household automatic 2000/2000" + Federal, harness.All(Taxable(Married(), 20000, 0)));
        Assert.Equal("be income household automatic 2000/-" + Federal, harness.All(Taxable(Married(), 29999, 0)));
        Assert.Equal("be income household not_applicable" + Federal, harness.All(Taxable(Married(), 30000, 0)));
    }

    [Fact]
    public void Each_child_adds_a_surcharge_by_its_share_of_the_child_deduction()
    {
        Assert.Equal("be income household automatic 1500/-" + Federal, harness.All(Single(Child)));
        Assert.Equal("berechnungsweise_kinder: betrag=1000 zuschlaege=500 grenze=15000 schritt=1000 reduktion=100", Calculation(Single(Child)));
        Assert.Equal("be income household automatic 1250/-" + Federal, harness.All(Single(SharedChild)));
        Assert.Equal("be income household automatic 3000/-" + Federal, harness.All(Married(Child, Child)));

        var profile = Taxable(Single(Child), 10000, 0);
        Assert.Equal("be income household automatic 1500/1500" + Federal, harness.All(profile));
        Assert.Equal("voll_kinder: einkommen=10000 grenze=15000 betrag=1000 zuschlaege=500 abzug=1500", Calculation(profile));

        // Ohne Kinderabzug kein Zuschlag, z. B. für ein minderjähriges Kind, für das die Person Kinderalimente zahlt.
        Assert.Equal(
            "be income household automatic 1000/-" + Federal,
            harness.All(Single(SharedChild with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent) })));
    }

    [Fact]
    public void An_open_child_deduction_needs_a_check_with_the_whole_surcharge()
    {
        Assert.Equal(
            "be income household needs_check 1500/- [child.higher_contributions] {bitte_pruefen_kinderabzug}" + Federal,
            harness.All(Taxable(Single(PaidStudent with { HigherContributions = Answer<bool>.Unknown }), 10000, 0)));
    }

    /// <summary>Hat die Person für ein volljähriges Kind den Unterstützungsabzug, gilt der halbe Zuschlag (StG Art. 40 Abs. 9).</summary>
    [Fact]
    public void If_both_parents_contribute_to_an_adult_child_the_support_deduction_decides()
    {
        Assert.Equal("be income household automatic 1250/-" + Federal, harness.All(Single(PaidStudent)));
        Assert.Equal("be income household automatic 1250/1250" + Federal, harness.All(Taxable(Single(PaidStudent), 10000, 0)));
        Assert.Equal(
            "be income household automatic 1000/-" + Federal,
            harness.All(Single(PaidStudent with { MaintenanceAmount = Answer.Of(3999m) })));
        Assert.Equal(
            "be income household needs_check 1250/- {bitte_pruefen_unterstuetzungsabzug}" + Federal,
            harness.All(Taxable(Single(PaidStudent with { MaintenanceAmount = Answer<decimal>.Unknown }), 10000, 0)));

        // Für den Elternteil mit Kinderabzug bleibt offen, ob der andere den Unterstützungsabzug hat.
        Assert.Equal(
            "be income household needs_check 1500/- {bitte_pruefen_unterstuetzungsabzug}" + Federal,
            harness.All(Taxable(Single(PaidStudent with { HigherNetIncome = Answer.Of(true) }), 10000, 0)));
    }

    /// <summary>Ein unterstütztes eigenes Kind im Haushalt, für das nur der Kinder-Haushaltsabzug zulässig ist (Frage 40).</summary>
    [Fact]
    public void A_supported_own_child_in_the_household_needs_a_check()
    {
        var profile = Taxable(Single() with { SupportedPersons = [Son] }, 10000, 0);

        Assert.Equal("be income household needs_check 1500/- {bitte_pruefen_unterstuetztes_kind}" + Federal, harness.All(profile));
        Assert.Equal("berechnungsweise_kinder: betrag=1000 zuschlaege=500 grenze=15000 schritt=1000 reduktion=100", Calculation(profile));

        // Lebt das Kind nicht bei der Person, ist es kein eigenes Kind, gilt der Unterstützungsabzug nicht oder gibt es keinen
        // Kinder-Haushaltsabzug, kommt nichts dazu.
        Assert.Equal("be income household automatic 1000/1000" + Federal, harness.All(profile with { SupportedPersons = [Son with { LivesWithMe = Answer.Of(false) }] }));
        Assert.Equal(
            "be income household automatic 1000/1000" + Federal,
            harness.All(profile with { SupportedPersons = [Son with { Relationship = Answer.Of(SupportedRelationship.Descendant) }] }));
        Assert.Equal("be income household automatic 1000/1000" + Federal, harness.All(profile with { SupportedPersons = [Son with { Support = Answer.Of(3999m) }] }));
        Assert.Equal(
            "be income household automatic 1000/1000" + Federal,
            harness.All(profile with { LivingArrangement = Answer.Of(LivingArrangement.Shared) }));
        Assert.Equal("be income household automatic 2000/2000" + Federal, harness.All(Taxable(Married() with { SupportedPersons = [Son] }, 10000, 0)));
    }

    /// <summary>Ist offen, ob die unterstützte Person ein Kind ist oder bei der Person lebt, bleibt die Antwort offen (Task 002/4.5).</summary>
    [Fact]
    public void An_open_supported_child_leaves_the_answers_open()
    {
        var profile = Taxable(Single() with { SupportedPersons = [Son] }, 10000, 0);

        Assert.Equal(
            "be income household needs_check 1500/- [supported_person.lives_with_me]" + Federal,
            harness.All(profile with { SupportedPersons = [Son with { LivesWithMe = Answer<bool>.Unknown }] }));
        Assert.Equal(
            "be income household needs_check 1500/- [supported_person.relationship]" + Federal,
            harness.All(profile with { SupportedPersons = [Son with { Relationship = Answer<SupportedRelationship>.Unknown }] }));
        Assert.Equal(
            "be income household needs_check 1500/- [supported_person.relationship, supported_person.lives_with_me]" + Federal,
            harness.All(profile with
            {
                SupportedPersons = [Son with { Relationship = Answer<SupportedRelationship>.Unknown, LivesWithMe = Answer<bool>.Unknown }],
            }));

        // Ist sicher, dass sie kein Kind ist oder nicht bei der Person lebt, oder gilt der Unterstützungsabzug nicht, kommt
        // nichts dazu.
        Assert.Equal(
            "be income household automatic 1000/1000" + Federal,
            harness.All(profile with { SupportedPersons = [Son with { Relationship = Answer.Of(SupportedRelationship.Parent), LivesWithMe = Answer<bool>.Unknown }] }));
        Assert.Equal(
            "be income household automatic 1000/1000" + Federal,
            harness.All(profile with { SupportedPersons = [Son with { Relationship = Answer<SupportedRelationship>.Unknown, LivesWithMe = Answer.Of(false) }] }));
        Assert.Equal(
            "be income household automatic 1000/1000" + Federal,
            harness.All(profile with { SupportedPersons = [Son with { LivesWithMe = Answer<bool>.Unknown, Support = Answer.Of(3999m) }] }));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount()
    {
        var withoutAmount = new RuleHarness("kleine-einkommen", new Dictionary<string, decimal?> { ["be:kleine_einkommen.betrag_alleinstehend"] = null });
        var withoutLimit = new RuleHarness("kleine-einkommen", new Dictionary<string, decimal?> { ["be:kleine_einkommen.grenze_alleinstehend"] = null });
        var withoutSurcharge = new RuleHarness("kleine-einkommen", new Dictionary<string, decimal?> { ["be:kleine_einkommen.zuschlag_kind"] = null });
        var withoutStep = new RuleHarness("kleine-einkommen", new Dictionary<string, decimal?> { ["be:kleine_einkommen.reduktion_schritt"] = null });

        Assert.Equal("be income household automatic -/-" + Federal, withoutAmount.All(Taxable(Single(), 10000, 0)));
        Assert.Equal("be income household automatic 1000/-" + Federal, withoutLimit.All(Taxable(Single(), 10000, 0)));
        Assert.Equal("be income household automatic -/-" + Federal, withoutSurcharge.All(Taxable(Single(Child), 10000, 0)));
        Assert.Equal("be income household automatic 1000/1000" + Federal, withoutSurcharge.All(Taxable(Single(), 10000, 0)));
        Assert.Equal("be income household automatic 1000/-" + Federal, withoutStep.All(Taxable(Single(), 90000, 0)));
    }

    private string Calculation(TaxpayerProfile profile) => RuleHarness.Calculation(harness.Line(profile, JurisdictionId.Be, Scope.Household));

    private static TaxpayerProfile Single(params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }],
        Children = children,
    };

    private static TaxpayerProfile Married(params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Married),
        LivingArrangement = Answer.Of(LivingArrangement.WithSpouse),
        Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }, new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }],
        Children = children,
    };

    private static TaxpayerProfile Taxable(TaxpayerProfile profile, decimal income, decimal? wealth) => profile with
    {
        TaxableIncomeBe = Answer.Of(income),
        TaxableWealthBe = wealth is { } value ? Answer.Of(value) : Answer<decimal>.NotAsked,
    };
}
