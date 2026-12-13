using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Kinderabzug mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): beim Kanton 7000 vom Einkommen und 15000 vom
/// Vermögen, beim Bund 6000; volljährig mit 20; Richtalter für die Erstausbildung 26 (Kanton); Grenzen für volljährige
/// Kinder beim Kanton 20000 Einkommen und 40000 Vermögen, beim Bund 21000 und 45000; Steuerjahr 2026.
/// </summary>
public sealed class KinderabzugRuleTests
{
    private const string Full =
        "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | ch income child:1 likely 6000/6000";

    private const string None =
        "be income child:1 not_applicable | be wealth child:1 not_applicable | ch income child:1 not_applicable";

    private const string Half =
        "be income child:1 likely 3500/3500 | be wealth child:1 needs_check 15000/- {bitte_pruefen_vermoegen_haelftig} | ch income child:1 likely 3000/3000";

    /// <summary>Minderjährig (6 Jahre), eigenes Kind.</summary>
    private static readonly ChildAnswers Minor = new()
    {
        BirthYear = Answer.Of(2020),
        Relationship = Answer.Of(ChildRelationship.Own),
    };

    /// <summary>Wie <see cref="Minor"/>, der andere Elternteil führt einen eigenen Haushalt.</summary>
    private static readonly ChildAnswers Separate = Minor with { OtherParent = Answer.Of(OtherParent.SeparateHousehold) };

    /// <summary>Volljährig (22 Jahre), in Erstausbildung an einer Universität, mit kleinem Einkommen und Vermögen.</summary>
    private static readonly ChildAnswers Student = new()
    {
        BirthYear = Answer.Of(2004),
        Relationship = Answer.Of(ChildRelationship.Own),
        Education = Answer.Of(Education.University),
        FirstEducation = Answer.Of(true),
        Income = Answer.Of(10000m),
        Wealth = Answer.Of(5000m),
    };

    private readonly RuleHarness harness = new("kinderabzug");

    [Fact]
    public void Parents_assessed_together_or_alone_get_the_whole_deduction()
    {
        Assert.Equal(Full, harness.All(Married(Minor with { OtherParent = Answer.Of(OtherParent.Spouse) })));
        Assert.Equal(Full, harness.All(Single(Minor with { OtherParent = Answer.Of(OtherParent.None) })));
        Assert.Equal(Full, harness.All(Single(new ChildAnswers())));
        Assert.All(harness.Evaluate(Married(Minor)).Lines, line => Assert.Null(line.Calculation));
    }

    [Fact]
    public void Each_child_gets_its_lines()
    {
        Assert.Equal(
            "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | be income child:2 not_applicable | be wealth child:2 not_applicable"
            + " | ch income child:1 likely 6000/6000 | ch income child:2 not_applicable",
            harness.All(Married(Minor, Student with { Education = Answer.Of(Education.None) })));
        Assert.Empty(harness.Evaluate(Married()).Lines);
    }

    [Fact]
    public void Each_line_names_the_parameters_it_read()
    {
        Assert.Equal(
            [
                "be:kinder.volljaehrigkeit_alter be:kinderabzug.betrag",
                "be:kinder.volljaehrigkeit_alter be:kinderabzug.vermoegen",
                "ch:kinder.volljaehrigkeit_alter ch:kinderabzug.betrag",
            ],
            [.. harness.Evaluate(Married(Minor)).Lines.Select(line => string.Join(" ", line.UsedParameters))]);
    }

    [Fact]
    public void With_alimony_the_parent_who_receives_them_gets_it()
    {
        Assert.Equal(Full, harness.All(Single(Separate with { Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Equal(None, harness.All(Single(Separate with { Maintenance = Answer.Of(Maintenance.ByMe) })));
        Assert.Equal(Open("child.maintenance"), harness.All(Single(Separate with { Maintenance = Answer<Maintenance>.Unknown })));
    }

    [Fact]
    public void Joint_custody_without_alimony_halves_it()
    {
        var joint = Single(Separate with { Custody = Answer.Of(Custody.Joint), Maintenance = Answer.Of(Maintenance.None) });

        Assert.Equal(Half, harness.All(joint));
        Assert.Equal("haelftig: betrag=7000 anteil=3500", RuleHarness.Calculation(harness.Line(joint, JurisdictionId.Be, Scope.Child(1))));
        Assert.Equal("haelftig: betrag=6000 anteil=3000", RuleHarness.Calculation(harness.Line(joint, JurisdictionId.Ch, Scope.Child(1))));
        Assert.Equal(Half, harness.All(Single(Separate)));
        Assert.Equal(Half, harness.All(Single(Separate with { LivesWith = Answer<LivesWith>.Unknown })));
        Assert.Equal(Open("child.custody"), harness.All(Single(Separate with { Custody = Answer<Custody>.Unknown })));
    }

    /// <summary>Alleinige elterliche Sorge ohne Kinderalimente in getrennten Haushalten (Frage 23).</summary>
    [Fact]
    public void Sole_custody_depends_on_where_the_child_lives()
    {
        var mine = Separate with { Custody = Answer.Of(Custody.Mine) };
        var other = Separate with { Custody = Answer.Of(Custody.OtherParent) };

        Assert.Equal(Full, harness.All(Single(mine)));
        Assert.Equal(Check("bitte_pruefen_sorge_wohnort"), harness.All(Single(mine with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(Check("bitte_pruefen_sorge_wohnort"), harness.All(Single(mine with { LivesWith = Answer.Of(LivesWith.Alternating) })));
        Assert.Equal(Check("bitte_pruefen_wohnort_anderswo"), harness.All(Single(mine with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));
        Assert.Equal(Open("child.lives_with"), harness.All(Single(mine with { LivesWith = Answer<LivesWith>.Unknown })));

        Assert.Equal(None, harness.All(Single(other with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(Check("bitte_pruefen_sorge_wohnort"), harness.All(Single(other)));
        Assert.Equal(Check("bitte_pruefen_wohnort_anderswo"), harness.All(Single(other with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));
    }

    [Fact]
    public void Cohabiting_parents_with_joint_custody_share_it_if_both_earn()
    {
        var child = Minor with { OtherParent = Answer.Of(OtherParent.Partner) };

        Assert.Equal(Half, harness.All(Cohabiting(PartnerSituation.Employed, child)));
        Assert.Equal(Half, harness.All(Cohabiting(PartnerSituation.Unemployed, child)));
        Assert.Equal(Check("bitte_pruefen_konkubinat_einkommen"), harness.All(Cohabiting(PartnerSituation.InEducation, child)));
        Assert.Equal(
            Check("bitte_pruefen_konkubinat_einkommen"),
            harness.All(Cohabiting(PartnerSituation.Employed, child) with { Persons = [new PersonAnswers { Employment = Answer.Of(Employment.NotEmployed) }] }));
        Assert.Equal(
            Open("household.partner_situation"),
            harness.All(Cohabiting(PartnerSituation.Employed, child) with { PartnerSituation = Answer<PartnerSituation>.Unknown }));
        Assert.Equal(
            Open("person.employment"),
            harness.All(Cohabiting(PartnerSituation.Employed, child) with { Persons = [new PersonAnswers { Employment = Answer<Employment>.Unknown }] }));
    }

    [Fact]
    public void Cohabiting_parents_with_sole_custody()
    {
        var mine = Minor with { OtherParent = Answer.Of(OtherParent.Partner), Custody = Answer.Of(Custody.Mine) };
        var other = mine with { Custody = Answer.Of(Custody.OtherParent) };

        Assert.Equal(Full, harness.All(Cohabiting(PartnerSituation.InEducation, mine)));
        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.Employed, other)));

        // Bund: Billigkeit, wenn der Elternteil mit der Sorge keine Einkünfte erzielt (KS 30, Ziffer 14.6.2).
        Assert.Equal(
            "be income child:1 not_applicable | be wealth child:1 not_applicable | ch income child:1 needs_check 6000/- {bitte_pruefen_billigkeit_bund}",
            harness.All(Cohabiting(PartnerSituation.InEducation, other)));
        Assert.Equal(
            "be income child:1 not_applicable | be wealth child:1 not_applicable | ch income child:1 needs_check 6000/- [household.partner_situation]",
            harness.All(Cohabiting(PartnerSituation.Employed, other) with { PartnerSituation = Answer<PartnerSituation>.Unknown }));
    }

    /// <summary>Im Konkubinat zählen Kinderalimente beim Kanton nur mit Genehmigung der KESB (Frage 12).</summary>
    [Fact]
    public void Cohabiting_parents_need_an_approved_maintenance_agreement()
    {
        var child = Minor with
        {
            OtherParent = Answer.Of(OtherParent.Partner),
            Custody = Answer.Of(Custody.Mine),
            Maintenance = Answer.Of(Maintenance.ByMe),
        };

        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.Employed, child with { KesbApproved = Answer.Of(true) })));
        Assert.Equal(
            "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | ch income child:1 needs_check 6000/- {bitte_pruefen_konkubinat_kesb_bund}",
            harness.All(Cohabiting(PartnerSituation.Employed, child with { KesbApproved = Answer.Of(false) })));
        Assert.Equal(
            "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | ch income child:1 needs_check 6000/- {bitte_pruefen_konkubinat_kesb_bund}",
            harness.All(Cohabiting(PartnerSituation.Employed, child)));
        Assert.Equal(Open("child.kesb_approved"), harness.All(Cohabiting(PartnerSituation.Employed, child with { KesbApproved = Answer<bool>.Unknown })));
    }

    /// <summary>
    /// Im Jahr der Volljährigkeit ohne die Grenzen für volljährige Kinder; beim Bund nur in Ausbildung. Mit Kinderalimenten
    /// wird der Abzug tagesgenau aufgeteilt.
    /// </summary>
    [Fact]
    public void In_the_year_of_majority()
    {
        var child = Separate with { BirthYear = Answer.Of(2006), Education = Answer.Of(Education.Vocational), Income = Answer.Of(90000m) };

        Assert.Equal(Full, harness.All(Single(child)));
        Assert.Equal(
            "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | ch income child:1 not_applicable",
            harness.All(Single(child with { Education = Answer.Of(Education.None) })));
        Assert.Equal(
            "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | ch income child:1 needs_check 6000/- [child.education]",
            harness.All(Single(child with { Education = Answer<Education>.Unknown })));
        Assert.Equal(Check("bitte_pruefen_jahr_volljaehrigkeit"), harness.All(Single(child with { Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Equal(None, harness.All(Single(child with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(Check("bitte_pruefen_wohnort_abwechselnd"), harness.All(Single(child with { LivesWith = Answer.Of(LivesWith.Alternating) })));
        Assert.Equal(Check("bitte_pruefen_wohnort_anderswo"), harness.All(Single(child with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));
    }

    [Fact]
    public void Cohabiting_parents_of_an_adult_child_the_higher_net_income_decides()
    {
        var child = Student with { OtherParent = Answer.Of(OtherParent.Partner) };

        Assert.Equal(Full, harness.All(Cohabiting(PartnerSituation.Employed, child with { HigherNetIncome = Answer.Of(true) })));
        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.Employed, child with { HigherNetIncome = Answer.Of(false) })));
        Assert.Equal(None, harness.All(Cohabiting(PartnerSituation.Employed, child)));
        Assert.Equal(Open("child.higher_net_income"), harness.All(Cohabiting(PartnerSituation.Employed, child with { HigherNetIncome = Answer<bool>.Unknown })));
        Assert.Equal(
            Check("bitte_pruefen_wohnort_anderswo"),
            harness.All(Cohabiting(PartnerSituation.Employed, child with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));
    }

    [Fact]
    public void Adult_children_in_first_education_below_the_limits()
    {
        Assert.Equal(Full, harness.All(Single(Student)));
        Assert.Equal(Full, harness.All(Single(Student with { Income = Answer.Of(20000m), Wealth = Answer.Of(39999m) })));
        Assert.Equal(None, harness.All(Single(Student with { Education = Answer.Of(Education.None) })));
        Assert.Equal(None, harness.All(Single(Student with { Education = Answer<Education>.NotAsked })));
        Assert.Equal(Open("child.education"), harness.All(Single(Student with { Education = Answer<Education>.Unknown })));
        Assert.Equal(Open("child.income"), harness.All(Single(Student with { Income = Answer<decimal>.Unknown })));
        Assert.Equal(Open("child.wealth"), harness.All(Single(Student with { Wealth = Answer<decimal>.Unknown })));
        Assert.Equal(Full, harness.All(Single(Student with { Income = Answer<decimal>.NotAsked, Wealth = Answer<decimal>.NotAsked })));

        // Die Grenzen gelten je Steuerhoheit.
        const string FederalOnly = "be income child:1 not_applicable | be wealth child:1 not_applicable | ch income child:1 likely 6000/6000";
        Assert.Equal(FederalOnly, harness.All(Single(Student with { Income = Answer.Of(20001m) })));
        Assert.Equal(FederalOnly, harness.All(Single(Student with { Wealth = Answer.Of(40000m) })));
        Assert.Equal(None, harness.All(Single(Student with { Income = Answer.Of(21001m) })));
    }

    [Fact]
    public void A_second_education_and_the_guide_age()
    {
        Assert.Equal(
            "be income child:1 not_applicable | be wealth child:1 not_applicable | ch income child:1 needs_check 6000/- {bitte_pruefen_zweitausbildung_bund}",
            harness.All(Single(Student with { FirstEducation = Answer.Of(false) })));
        Assert.Equal(
            "be income child:1 not_applicable | be wealth child:1 not_applicable | ch income child:1 needs_check 6000/- {bitte_pruefen_zweitausbildung_bund}",
            harness.All(Single(Student with { FirstEducation = Answer<bool>.NotAsked })));
        Assert.Equal(Open("child.first_education"), harness.All(Single(Student with { FirstEducation = Answer<bool>.Unknown })));

        Assert.Equal(Full, harness.All(Single(Student with { BirthYear = Answer.Of(2001) })));
        Assert.Equal(
            "be income child:1 needs_check 7000/- {bitte_pruefen_richtalter} | be wealth child:1 needs_check 15000/- {bitte_pruefen_richtalter}"
            + " | ch income child:1 likely 6000/6000",
            harness.All(Single(Student with { BirthYear = Answer.Of(2000) })));
    }

    /// <summary>
    /// Volljährig, getrennte Haushalte: Beiträge an den Unterhalt leistet, wer Kinderalimente zahlt oder bei wem das Kind lebt;
    /// leisten beide, entscheiden die höheren Beiträge, vermutungsweise das höhere Reineinkommen.
    /// </summary>
    [Fact]
    public void Adult_children_of_parents_in_separate_households()
    {
        var child = Student with { OtherParent = Answer.Of(OtherParent.SeparateHousehold) };

        Assert.Equal(Full, harness.All(Single(child)));
        Assert.Equal(None, harness.All(Single(child with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(Full, harness.All(Single(child with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.Elsewhere) })));
        Assert.Equal(None, harness.All(Single(child with { Maintenance = Answer.Of(Maintenance.ToMe), LivesWith = Answer.Of(LivesWith.Elsewhere) })));

        var both = child with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent) };
        Assert.Equal(Full, harness.All(Single(both with { HigherContributions = Answer.Of(true) })));
        Assert.Equal(None, harness.All(Single(both with { HigherContributions = Answer.Of(false), HigherNetIncome = Answer.Of(true) })));
        Assert.Equal(Open("child.higher_contributions"), harness.All(Single(both with { HigherContributions = Answer<bool>.Unknown })));
        Assert.Equal(Full, harness.All(Single(both with { HigherNetIncome = Answer.Of(true) })));
        Assert.Equal(None, harness.All(Single(both)));
    }

    [Fact]
    public void Foster_and_stepchildren()
    {
        Assert.Equal(
            "be income child:1 needs_check 7000/- {bitte_pruefen_pflegekind_kanton} | be wealth child:1 needs_check 15000/- {bitte_pruefen_pflegekind_kanton}"
            + " | ch income child:1 not_applicable",
            harness.All(Single(Minor with { Relationship = Answer.Of(ChildRelationship.Foster) })));
        Assert.Equal(
            "be income child:1 needs_check 7000/- {bitte_pruefen_stiefkind_kanton} | be wealth child:1 needs_check 15000/- {bitte_pruefen_stiefkind_kanton}"
            + " | ch income child:1 likely 6000/6000",
            harness.All(Married(Minor with { Relationship = Answer.Of(ChildRelationship.Stepchild) })));
        Assert.Equal(
            "be income child:1 needs_check 7000/- {bitte_pruefen_stiefkind_kanton} | be wealth child:1 needs_check 15000/- {bitte_pruefen_stiefkind_kanton}"
            + " | ch income child:1 not_applicable",
            harness.All(Single(Minor with { Relationship = Answer.Of(ChildRelationship.Stepchild) })));
        Assert.Equal(Open("child.relationship"), harness.All(Single(Minor with { Relationship = Answer<ChildRelationship>.Unknown })));
    }

    [Fact]
    public void An_unknown_birth_year_needs_a_check()
    {
        Assert.Equal(Open("child.birth_year"), harness.All(Single(Minor with { BirthYear = Answer<int>.Unknown })));
    }

    [Fact]
    public void Jurisdiction_without_the_deduction_gets_a_household_line()
    {
        var harness = new RuleHarness("kinderabzug", deduction: entry => entry with
        {
            Jurisdictions = entry.Jurisdictions.Where(pair => pair.Key == "be").ToDictionary(pair => pair.Key, pair => pair.Value),
        });

        Assert.Equal(
            "be income child:1 likely 7000/7000 | be wealth child:1 likely 15000/15000 | ch income household not_offered",
            harness.All(Married(Minor)));
        Assert.Equal("ch income household not_offered", harness.All(Married()));
        Assert.Empty(new RuleHarness("kinderabzug", deduction: _ => null).Evaluate(Married(Minor)).Lines);
    }

    private static string Check(string message) =>
        $"be income child:1 needs_check 7000/- {{{message}}} | be wealth child:1 needs_check 15000/- {{{message}}} | ch income child:1 needs_check 6000/- {{{message}}}";

    private static string Open(string field) =>
        $"be income child:1 needs_check 7000/- [{field}] | be wealth child:1 needs_check 15000/- [{field}] | ch income child:1 needs_check 6000/- [{field}]";

    private static PersonAnswers Employee => new() { Employment = Answer.Of(Employment.EmployedMain) };

    private static TaxpayerProfile Single(params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [Employee],
        Children = children,
    };

    private static TaxpayerProfile Married(params ChildAnswers[] children) =>
        RuleHarness.Couple(Employee, Employee) with { Children = children };

    private static TaxpayerProfile Cohabiting(PartnerSituation partner, params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Concubinage),
        PartnerSituation = Answer.Of(partner),
        Persons = [Employee],
        Children = children,
    };
}
