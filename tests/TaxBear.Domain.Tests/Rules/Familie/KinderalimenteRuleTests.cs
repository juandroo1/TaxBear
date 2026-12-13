using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Kinderalimente mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): volljährig mit 20, beim Kanton und beim Bund;
/// Steuerjahr 2026.
/// </summary>
public sealed class KinderalimenteRuleTests
{
    private const string Paid = "be income child:1 likely -/9600 | ch income child:1 likely -/9600";
    private const string None = "be income child:1 not_applicable | ch income child:1 not_applicable";

    /// <summary>10 Jahre, lebt beim anderen Elternteil in einem anderen Haushalt; die Person zahlt 9600 Kinderalimente.</summary>
    private static readonly ChildAnswers Child = new()
    {
        BirthYear = Answer.Of(2016),
        OtherParent = Answer.Of(OtherParent.SeparateHousehold),
        Custody = Answer.Of(Custody.Joint),
        Maintenance = Answer.Of(Maintenance.ByMe),
        MaintenanceAmount = Answer.Of(9600m),
    };

    /// <summary>Wie <see cref="Child"/>, ein gemeinsames Kind im Konkubinat.</summary>
    private static readonly ChildAnswers Common = Child with { OtherParent = Answer.Of(OtherParent.Partner) };

    private readonly RuleHarness harness = new("kinderalimente");

    [Fact]
    public void The_paid_amount_counts_without_maximum()
    {
        Assert.Equal(Paid, harness.All(Alone(Child)));
        Assert.Equal(Paid, harness.All(Alone(Child with { Custody = Answer.Of(Custody.OtherParent) })));
        Assert.Equal(Paid, harness.All(Alone(Child with { Custody = Answer<Custody>.NotAsked })));
        Assert.Equal(
            "be income child:1 likely -/- | ch income child:1 likely -/-",
            harness.All(Alone(Child with { MaintenanceAmount = Answer<decimal>.NotAsked })));

        var line = harness.Line(Alone(Child), JurisdictionId.Be, Scope.Child(1));
        string[] used = [.. line.UsedParameters.Select(reference => reference.ToString())];
        Assert.Null(line.Calculation);
        Assert.Equal(["be:kinder.volljaehrigkeit_alter"], used);
    }

    [Fact]
    public void Each_child_gets_its_lines()
    {
        Assert.Equal(
            "be income child:1 likely -/9600 | be income child:2 not_applicable | ch income child:1 likely -/9600 | ch income child:2 not_applicable",
            harness.All(Alone(Child, Child with { Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Empty(harness.Evaluate(Alone()).Lines);
    }

    [Fact]
    public void Only_the_parent_who_pays_gets_it()
    {
        Assert.Equal(None, harness.All(Alone(Child with { Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Equal(None, harness.All(Alone(Child with { Maintenance = Answer.Of(Maintenance.None) })));
        Assert.Equal(None, harness.All(Alone(Child with { Maintenance = Answer<Maintenance>.NotAsked })));
        Assert.Equal(
            "be income child:1 needs_check -/- [child.maintenance] | ch income child:1 needs_check -/- [child.maintenance]",
            harness.All(Alone(Child with { Maintenance = Answer<Maintenance>.Unknown })));
    }

    [Fact]
    public void The_child_must_be_a_minor()
    {
        Assert.Equal(Paid, harness.All(Alone(Child with { BirthYear = Answer.Of(2007) })));
        Assert.Equal(Paid, harness.All(Alone(Child with { BirthYear = Answer<int>.NotAsked })));
        Assert.Equal(None, harness.All(Alone(Child with { BirthYear = Answer.Of(2005) })));
        Assert.Equal(
            "be income child:1 needs_check -/- {bitte_pruefen_jahr_volljaehrigkeit} | ch income child:1 needs_check -/- {bitte_pruefen_jahr_volljaehrigkeit}",
            harness.All(Alone(Child with { BirthYear = Answer.Of(2006) })));
        Assert.Equal(
            "be income child:1 needs_check -/- [child.birth_year] | ch income child:1 needs_check -/- [child.birth_year]",
            harness.All(Alone(Child with { BirthYear = Answer<int>.Unknown })));
    }

    [Fact]
    public void The_other_parent_must_live_in_another_household()
    {
        Assert.Equal(None, harness.All(Alone(Child with { OtherParent = Answer.Of(OtherParent.Spouse) })));
        Assert.Equal(None, harness.All(Alone(Child with { OtherParent = Answer.Of(OtherParent.None) })));
        Assert.Equal(None, harness.All(Alone(Child with { OtherParent = Answer<OtherParent>.NotAsked })));
        Assert.Equal(
            "be income child:1 needs_check -/- [child.other_parent] | ch income child:1 needs_check -/- [child.other_parent]",
            harness.All(Alone(Child with { OtherParent = Answer<OtherParent>.Unknown })));
    }

    [Fact]
    public void In_cohabitation_the_canton_needs_an_agreement_approved_by_the_kesb()
    {
        Assert.Equal(Paid, harness.All(Cohabiting(Common with { KesbApproved = Answer.Of(true) })));
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 needs_check -/- {bitte_pruefen_konkubinat_bund}",
            harness.All(Cohabiting(Common with { KesbApproved = Answer.Of(false) })));
        Assert.Equal(
            "be income child:1 not_applicable | ch income child:1 needs_check -/- {bitte_pruefen_konkubinat_bund}",
            harness.All(Cohabiting(Common)));
        Assert.Equal(
            "be income child:1 needs_check -/- [child.kesb_approved] | ch income child:1 needs_check -/- [child.kesb_approved]",
            harness.All(Cohabiting(Common with { KesbApproved = Answer<bool>.Unknown })));

        // Mit alleiniger elterlicher Sorge der Person gilt auch im Konkubinat «Bitte prüfen» (Frage 33).
        Assert.Equal(
            "be income child:1 needs_check -/- {bitte_pruefen_obhut_sorge} | ch income child:1 needs_check -/- {bitte_pruefen_obhut_sorge}",
            harness.All(Cohabiting(Common with { KesbApproved = Answer.Of(true), Custody = Answer.Of(Custody.Mine) })));
    }

    [Fact]
    public void With_sole_custody_of_the_payer_the_deduction_needs_a_check()
    {
        Assert.Equal(
            "be income child:1 needs_check -/- {bitte_pruefen_obhut_sorge} | ch income child:1 needs_check -/- {bitte_pruefen_obhut_sorge}",
            harness.All(Alone(Child with { Custody = Answer.Of(Custody.Mine) })));
        Assert.Equal(
            "be income child:1 needs_check -/- [child.custody] | ch income child:1 needs_check -/- [child.custody]",
            harness.All(Alone(Child with { Custody = Answer<Custody>.Unknown })));
    }

    [Fact]
    public void Without_the_age_of_majority_there_is_no_deduction()
    {
        var withoutMajority = new RuleHarness("kinderalimente", new Dictionary<string, decimal?> { ["be:kinder.volljaehrigkeit_alter"] = null });

        Assert.Equal("be income child:1 not_applicable | ch income child:1 likely -/9600", withoutMajority.All(Alone(Child)));
    }

    private static TaxpayerProfile Alone(params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Divorced),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }],
        Children = children,
    };

    private static TaxpayerProfile Cohabiting(params ChildAnswers[] children) =>
        Alone(children) with { MaritalStatus = Answer.Of(MaritalStatus.Single), LivingArrangement = Answer.Of(LivingArrangement.Concubinage) };
}
