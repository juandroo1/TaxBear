using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Abzug für Alleinstehende und Kinder-Haushaltsabzug mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): 2000 und
/// je Kind 1000, nur beim Kanton. Ob der Kinderabzug für ein Kind zulässig ist, folgt aus seinen erfundenen Werten:
/// volljährig mit 20, Richtalter 26, Grenzen 20000 Einkommen und 40000 Vermögen; Steuerjahr 2026.
/// </summary>
public sealed class AlleinstehendeRuleTests
{
    private const string Federal = " | ch income household not_offered";
    private const string Basic = "be income household likely 2000/2000" + Federal;
    private const string WithOneChild = "be income household likely 3000/3000" + Federal;
    private const string None = "be income household not_applicable" + Federal;

    /// <summary>Minderjährig (6 Jahre), eigenes Kind, ohne anderen Elternteil, mit dem der Abzug geteilt wird.</summary>
    private static readonly ChildAnswers Minor = new()
    {
        BirthYear = Answer.Of(2020),
        Relationship = Answer.Of(ChildRelationship.Own),
        OtherParent = Answer.Of(OtherParent.None),
    };

    /// <summary>Wie <see cref="Minor"/>, der andere Elternteil führt einen eigenen Haushalt.</summary>
    private static readonly ChildAnswers Separate = Minor with { OtherParent = Answer.Of(OtherParent.SeparateHousehold) };

    /// <summary>Volljährig (22 Jahre), in Erstausbildung, in getrennten Haushalten der Eltern, lebt bei mir.</summary>
    private static readonly ChildAnswers Student = Separate with
    {
        BirthYear = Answer.Of(2004),
        Education = Answer.Of(Education.University),
        FirstEducation = Answer.Of(true),
    };

    private readonly RuleHarness harness = new("alleinstehende");

    [Theory]
    [InlineData(MaritalStatus.Single)]
    [InlineData(MaritalStatus.Separated)]
    [InlineData(MaritalStatus.Divorced)]
    [InlineData(MaritalStatus.Widowed)]
    public void Unmarried_persons_living_alone_get_it(MaritalStatus status)
    {
        var profile = Alone() with { MaritalStatus = Answer.Of(status) };

        Assert.Equal(Basic, harness.All(profile));
        Assert.Null(harness.Line(profile, JurisdictionId.Be, Scope.Household).Calculation);
        Assert.Equal(["be:alleinstehende.betrag"], Used(profile));
    }

    [Fact]
    public void Others_do_not_get_it()
    {
        Assert.Equal(None, harness.All(Alone() with { LivingArrangement = Answer.Of(LivingArrangement.Concubinage) }));
        Assert.Equal(None, harness.All(Alone() with { LivingArrangement = Answer.Of(LivingArrangement.Shared) }));
        Assert.Equal(None, harness.All(Alone() with { LivingArrangement = Answer<LivingArrangement>.NotAsked }));
        Assert.Equal(None, harness.All(Alone() with { MaritalStatus = Answer<MaritalStatus>.NotAsked }));
        Assert.Equal(
            None,
            harness.All(Alone() with { MaritalStatus = Answer.Of(MaritalStatus.Married), LivingArrangement = Answer.Of(LivingArrangement.WithSpouse) }));
    }

    [Fact]
    public void Married_persons_with_separate_households_need_a_check()
    {
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_getrennte_wohnsitze}" + Federal,
            harness.All(Alone(Minor) with
            {
                MaritalStatus = Answer.Of(MaritalStatus.Married),
                LivingArrangement = Answer.Of(LivingArrangement.SeparateHouseholds),
            }));
    }

    [Fact]
    public void Unknown_household_answers_need_a_check()
    {
        Assert.Equal(
            "be income household needs_check 2000/- [household.marital_status]" + Federal,
            harness.All(Alone() with { MaritalStatus = Answer<MaritalStatus>.Unknown }));
        Assert.Equal(
            "be income household needs_check 2000/- [household.living_arrangement]" + Federal,
            harness.All(Alone() with { LivingArrangement = Answer<LivingArrangement>.Unknown }));
        Assert.Equal(
            "be income household needs_check -/- [household.marital_status]" + Federal,
            harness.All(Alone() with
            {
                MaritalStatus = Answer<MaritalStatus>.Unknown,
                LivingArrangement = Answer.Of(LivingArrangement.SeparateHouseholds),
            }));
        Assert.Equal(
            None,
            harness.All(Alone() with
            {
                MaritalStatus = Answer<MaritalStatus>.Unknown,
                LivingArrangement = Answer.Of(LivingArrangement.Concubinage),
            }));
    }

    [Fact]
    public void Each_own_child_in_the_household_adds_the_child_household_deduction()
    {
        var profile = Alone(Minor);

        Assert.Equal(WithOneChild, harness.All(profile));
        Assert.Equal(
            "mit_kindern: betrag=2000 zuschlag=1000 abzug=3000",
            RuleHarness.Calculation(harness.Line(profile, JurisdictionId.Be, Scope.Household)));
        Assert.Equal(["be:alleinstehende.betrag", "be:kinder.volljaehrigkeit_alter", "be:alleinstehende.zuschlag_kind"], Used(profile));
        Assert.Equal(WithOneChild, harness.All(Alone(new ChildAnswers())));
        Assert.Equal(Basic, harness.All(Alone(Minor with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));
        Assert.Equal(Basic, harness.All(Alone(Minor with { Relationship = Answer.Of(ChildRelationship.Stepchild) })));
        Assert.Equal(Basic, harness.All(Alone(Minor with { Relationship = Answer.Of(ChildRelationship.Foster) })));
        Assert.Equal(Basic, harness.All(Alone(Student with { Education = Answer.Of(Education.None) })));
    }

    [Fact]
    public void A_child_living_alternately_with_both_parents_counts_half()
    {
        var profile = Alone(Separate with { LivesWith = Answer.Of(LivesWith.Alternating) }, Minor);

        Assert.Equal("be income household likely 3500/3500" + Federal, harness.All(profile));
        Assert.Equal(
            "mit_kindern_abwechselnd: betrag=2000 zuschlag=1000 abzug=3500",
            RuleHarness.Calculation(harness.Line(profile, JurisdictionId.Be, Scope.Household)));
    }

    /// <summary>Minderjährig, getrennte Haushalte (MB 12, Ziffer 14.1; Frage 17).</summary>
    [Fact]
    public void Minor_children_of_parents_in_separate_households()
    {
        Assert.Equal(WithOneChild, harness.All(Alone(Separate with { Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Equal(Basic, harness.All(Alone(Separate with { Maintenance = Answer.Of(Maintenance.ToMe), LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(Basic, harness.All(Alone(Separate with { Maintenance = Answer.Of(Maintenance.ByMe) })));

        const string Sharing = "be income household needs_check -/- {bitte_pruefen_kinder_haushaltsabzug_aufteilung}" + Federal;
        Assert.Equal(Sharing, harness.All(Alone(Separate)));
        Assert.Equal(Sharing, harness.All(Alone(Separate with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(Basic, harness.All(Alone(Separate with { LivesWith = Answer.Of(LivesWith.Elsewhere) })));

        var sole = Separate with { Custody = Answer.Of(Custody.Mine) };
        Assert.Equal(WithOneChild, harness.All(Alone(sole)));
        Assert.Equal(WithOneChild, harness.All(Alone(sole with { Custody = Answer.Of(Custody.OtherParent) })));
        Assert.Equal(Basic, harness.All(Alone(sole with { LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_kinder_haushaltsabzug_abwechselnd}" + Federal,
            harness.All(Alone(sole with { LivesWith = Answer.Of(LivesWith.Alternating) })));
    }

    /// <summary>Volljährig oder im Jahr der Volljährigkeit: MB 12 nennt den Abzug nur mit Kinderalimenten (Frage 17).</summary>
    [Fact]
    public void Adult_children_of_parents_in_separate_households()
    {
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_kinder_haushaltsabzug_volljaehrig}" + Federal,
            harness.All(Alone(Student)));
        Assert.Equal(Basic, harness.All(Alone(Student with { LivesWith = Answer.Of(LivesWith.OtherParent) })));

        const string Sharing = "be income household needs_check -/- {bitte_pruefen_kinder_haushaltsabzug_aufteilung}" + Federal;
        Assert.Equal(Sharing, harness.All(Alone(Student with { Maintenance = Answer.Of(Maintenance.ToMe) })));
        Assert.Equal(Sharing, harness.All(Alone(Student with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent) })));

        // Zahle ich die Kinderalimente und lebt das Kind bei mir, leiste nur ich Beiträge an den Unterhalt.
        Assert.Equal(WithOneChild, harness.All(Alone(Student with { Maintenance = Answer.Of(Maintenance.ByMe) })));
        Assert.Equal(Basic, harness.All(Alone(Student with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.Elsewhere) })));

        var majority = Student with { BirthYear = Answer.Of(2006), Maintenance = Answer.Of(Maintenance.ToMe) };
        Assert.Equal(WithOneChild, harness.All(Alone(majority)));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_kinder_haushaltsabzug_abwechselnd}" + Federal,
            harness.All(Alone(majority with { LivesWith = Answer.Of(LivesWith.Alternating) })));
    }

    [Fact]
    public void A_child_at_the_guide_age_needs_a_check()
    {
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_kinder_haushaltsabzug_richtalter}" + Federal,
            harness.All(Alone(Student with { BirthYear = Answer.Of(2000), OtherParent = Answer.Of(OtherParent.None) })));
    }

    [Fact]
    public void One_unclear_child_leaves_the_whole_line_open()
    {
        Assert.Equal(
            "be income household needs_check -/- [child.relationship]" + Federal,
            harness.All(Alone(Minor, Minor with { Relationship = Answer<ChildRelationship>.Unknown })));
        Assert.Equal(
            "be income household needs_check -/- [child.birth_year]" + Federal,
            harness.All(Alone(Minor with { BirthYear = Answer<int>.Unknown })));
        Assert.Equal(
            "be income household needs_check -/- [child.income]" + Federal,
            harness.All(Alone(Student with { OtherParent = Answer.Of(OtherParent.None), Income = Answer<decimal>.Unknown })));

        // Lebt das Kind beim anderen Elternteil, kommt es auf die offene Antwort nicht an.
        Assert.Equal(
            Basic,
            harness.All(Alone(Student with { LivesWith = Answer.Of(LivesWith.OtherParent), Income = Answer<decimal>.Unknown })));
    }

    /// <summary>
    /// Ob der Kinderabzug für ein Kind zulässig ist, prüft die Regel mit Parametern des Kinderabzugs; die Zeile nennt sie,
    /// damit der Abzug nur mit verifizierten Werten erscheint (AK-6.2).
    /// </summary>
    [Fact]
    public void The_line_names_the_parameters_of_the_child_check()
    {
        Assert.Equal(
            [
                "be:alleinstehende.betrag",
                "be:kinder.volljaehrigkeit_alter",
                "be:kinderabzug.richtalter_erstausbildung",
                "be:kinderabzug.volljaehrig_einkommen_grenze",
                "be:kinderabzug.volljaehrig_vermoegen_grenze",
                "be:alleinstehende.zuschlag_kind",
            ],
            Used(Alone(Student with { OtherParent = Answer.Of(OtherParent.None) })));
        Assert.Equal(
            ["be:alleinstehende.betrag", "be:kinder.volljaehrigkeit_alter"],
            Used(Alone(Student with { Education = Answer.Of(Education.None) })));
    }

    private string[] Used(TaxpayerProfile profile) =>
        [.. harness.Line(profile, JurisdictionId.Be, Scope.Household).UsedParameters.Select(reference => reference.ToString())];

    private static TaxpayerProfile Alone(params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Divorced),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [new PersonAnswers()],
        Children = children,
    };
}
