using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Auswärtige Ausbildung mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Höchstbetrag 5000, Altersgrenzen 13
/// (keine Verpflegung) und 5 (Betreuung), nur beim Kanton. Der Anteil folgt dem Kinderabzug des Kantons mit dessen erfundenen
/// Werten: volljährig mit 20, Richtalter 26, Grenzen 20000 Einkommen und 40000 Vermögen; Steuerjahr 2026. Unterstützungsabzug
/// 4000, Grenzen 18000 Einkommen und 40000 Vermögen.
/// </summary>
public sealed class AuswaertigeAusbildungRuleTests
{
    private const string Federal = " | ch income household not_offered";
    private const string Whole = "be income child:1 likely 5000/1200" + Federal;
    private const string Half = "be income child:1 likely 2500/1200" + Federal;
    private const string None = "be income child:1 not_applicable" + Federal;

    private static readonly PersonAnswers Employee = new() { Employment = Answer.Of(Employment.EmployedMain) };

    /// <summary>Wird im Steuerjahr 14, Gymnasium, ohne anderen Elternteil, mit dem der Abzug geteilt wird; Kosten 1200.</summary>
    private static readonly ChildAnswers Pupil = new()
    {
        BirthYear = Answer.Of(2012),
        Relationship = Answer.Of(ChildRelationship.Own),
        OtherParent = Answer.Of(OtherParent.None),
        Education = Answer.Of(Education.MiddleSchool),
        EducationCosts = Answer.Of(true),
        EducationCostsAmount = Answer.Of(1200m),
    };

    /// <summary>Wie <see cref="Pupil"/>, der andere Elternteil führt einen eigenen Haushalt.</summary>
    private static readonly ChildAnswers Separate = Pupil with { OtherParent = Answer.Of(OtherParent.SeparateHousehold) };

    /// <summary>Volljährig (22 Jahre), Erstausbildung an einer Universität, in getrennten Haushalten der Eltern.</summary>
    private static readonly ChildAnswers Student = Separate with
    {
        BirthYear = Answer.Of(2004),
        Education = Answer.Of(Education.University),
        FirstEducation = Answer.Of(true),
    };

    private readonly RuleHarness harness = new("auswaertige-ausbildung");

    [Fact]
    public void Costs_count_up_to_the_maximum()
    {
        Assert.Equal(Whole, harness.All(Alone(Pupil)));
        Assert.Equal("be income child:1 likely 5000/5000" + Federal, harness.All(Alone(Pupil with { EducationCostsAmount = Answer.Of(8000m) })));
        Assert.Equal("be income child:1 likely 5000/-" + Federal, harness.All(Alone(Pupil with { EducationCostsAmount = Answer<decimal>.NotAsked })));
        Assert.Equal("be income child:1 likely 5000/-" + Federal, harness.All(Alone(Pupil with { EducationCostsAmount = Answer<decimal>.Unknown })));
        Assert.Null(harness.Line(Alone(Pupil), JurisdictionId.Be, Scope.Child(1)).Calculation);
    }

    [Fact]
    public void Each_line_names_the_parameters_it_read()
    {
        Assert.Equal(
            [
                "be:kinder.volljaehrigkeit_alter",
                "be:ausbildungskosten.keine_verpflegung_bis_lebensjahr",
                "be:ausbildungskosten.betreuung_vor_alter",
                "be:ausbildungskosten.max",
            ],
            Used(Alone(Pupil)));
        Assert.Equal(
            [
                "be:kinder.volljaehrigkeit_alter",
                "be:kinderabzug.richtalter_erstausbildung",
                "be:kinderabzug.volljaehrig_einkommen_grenze",
                "be:kinderabzug.volljaehrig_vermoegen_grenze",
                "be:ausbildungskosten.keine_verpflegung_bis_lebensjahr",
                "be:ausbildungskosten.betreuung_vor_alter",
                "be:ausbildungskosten.max",
            ],
            Used(Alone(Student with { LivesWith = Answer.Of(LivesWith.Me) })));
    }

    [Fact]
    public void Each_child_gets_its_line()
    {
        Assert.Equal(
            "be income child:1 likely 5000/1200 | be income child:2 not_applicable" + Federal,
            harness.All(Alone(Pupil, Pupil with { EducationCosts = Answer.Of(false) })));
        Assert.Equal("ch income household not_offered", harness.All(Alone()));
    }

    [Fact]
    public void The_child_must_be_in_education_with_costs()
    {
        Assert.Equal(None, harness.All(Alone(Pupil with { Education = Answer.Of(Education.None) })));
        Assert.Equal(None, harness.All(Alone(Pupil with { Education = Answer<Education>.NotAsked })));
        Assert.Equal(
            "be income child:1 needs_check 5000/- [child.education]" + Federal,
            harness.All(Alone(Pupil with { Education = Answer<Education>.Unknown })));
        Assert.Equal(None, harness.All(Alone(Pupil with { EducationCosts = Answer.Of(false) })));
        Assert.Equal(None, harness.All(Alone(Pupil with { EducationCosts = Answer<bool>.NotAsked })));
        Assert.Equal(
            "be income child:1 needs_check 5000/- [child.education_costs]" + Federal,
            harness.All(Alone(Pupil with { EducationCosts = Answer<bool>.Unknown })));
    }

    [Fact]
    public void A_half_child_deduction_gives_half_the_maximum()
    {
        // Getrennte Haushalte, gemeinsame elterliche Sorge, keine Kinderalimente: je ein halber Kinderabzug.
        var profile = Alone(Separate with { Custody = Answer.Of(Custody.Joint), Maintenance = Answer.Of(Maintenance.None) });

        Assert.Equal(Half, harness.All(profile));
        Assert.Equal("haelftig: betrag=5000 anteil=2500", RuleHarness.Calculation(harness.Line(profile, JurisdictionId.Be, Scope.Child(1))));
        Assert.Equal("be income child:1 likely 2500/2500" + Federal, harness.All(Alone(Separate with { EducationCostsAmount = Answer.Of(3000m) })));

        // Konkubinat, gemeinsames Kind, beide erwerbstätig.
        var common = Pupil with { OtherParent = Answer.Of(OtherParent.Partner), Custody = Answer.Of(Custody.Joint) };
        Assert.Equal(Half, harness.All(Cohabiting(PartnerSituation.Employed, common)));
    }

    [Fact]
    public void Without_child_deduction_there_is_no_deduction()
    {
        // Kinderalimente an den anderen Elternteil: den Kinderabzug hat, wer sie versteuert.
        Assert.Equal(None, harness.All(Alone(Separate with { Maintenance = Answer.Of(Maintenance.ByMe) })));
        Assert.Equal(Whole, harness.All(Alone(Separate with { Maintenance = Answer.Of(Maintenance.ToMe) })));

        // Volljährig mit zu hohem Einkommen: kein Kinderabzug.
        Assert.Equal(None, harness.All(Alone(Student with { LivesWith = Answer.Of(LivesWith.Me), Income = Answer.Of(30000m) })));
    }

    [Fact]
    public void An_open_child_deduction_refers_to_it()
    {
        Assert.Equal(
            "be income child:1 needs_check 5000/- [child.other_parent] {bitte_pruefen_kinderabzug}" + Federal,
            harness.All(Alone(Pupil with { OtherParent = Answer<OtherParent>.Unknown })));

        // Die Hinweise des Kinderabzugs, hier die alleinige elterliche Sorge bei einem Kind, das beim anderen Elternteil lebt,
        // erscheinen als Verweis auf den Kinderabzug.
        Assert.Equal(
            "be income child:1 needs_check 5000/- {bitte_pruefen_kinderabzug}" + Federal,
            harness.All(Alone(Separate with { Custody = Answer.Of(Custody.Mine), LivesWith = Answer.Of(LivesWith.OtherParent) })));
        Assert.Equal(
            "be income child:1 needs_check 5000/- {bitte_pruefen_kinderabzug}" + Federal,
            harness.All(Alone(Pupil with { Relationship = Answer.Of(ChildRelationship.Foster) })));
    }

    [Fact]
    public void If_both_parents_contribute_to_an_adult_child_the_support_deduction_decides()
    {
        // Das Kind lebt beim anderen Elternteil, die Person zahlt Kinderalimente: Den Kinderabzug hat, wer die höheren Beiträge
        // leistet (hier nicht gefragt: der andere Elternteil); hat die Person den Unterstützungsabzug, gilt der halbe
        // Höchstbetrag (StG Art. 40 Abs. 9), sonst keiner.
        var paying = Student with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent) };
        var line = harness.Line(Alone(paying), JurisdictionId.Be, Scope.Child(1));

        Assert.Equal(Half, harness.All(Alone(paying)));
        Assert.Equal("haelftig: betrag=5000 anteil=2500", RuleHarness.Calculation(line));
        Assert.Equal(Half, harness.All(Alone(paying with { MaintenanceAmount = Answer.Of(4000m) })));
        Assert.Equal(None, harness.All(Alone(paying with { MaintenanceAmount = Answer.Of(3999m) })));
        Assert.Equal(None, harness.All(Alone(paying with { Income = Answer.Of(18001m) })));
        Assert.Equal(
            "be income child:1 needs_check 2500/- {bitte_pruefen_unterstuetzungsabzug}" + Federal,
            harness.All(Alone(paying with { MaintenanceAmount = Answer<decimal>.Unknown })));

        // Für den Elternteil mit Kinderabzug bleibt offen, ob der andere den Unterstützungsabzug hat.
        Assert.Equal(
            "be income child:1 needs_check 5000/- {bitte_pruefen_unterstuetzungsabzug}" + Federal,
            harness.All(Alone(paying with { HigherNetIncome = Answer.Of(true) })));

        // Im Jahr der Volljährigkeit ist der Kinderabzug mit Kinderalimenten offen.
        Assert.Equal(
            "be income child:1 needs_check 5000/- {bitte_pruefen_kinderabzug, bitte_pruefen_unterstuetzungsabzug}" + Federal,
            harness.All(Alone(paying with { BirthYear = Answer.Of(2006) })));

        // Ein minderjähriges Kind oder eines, für das nur die Person Beiträge leistet, betrifft das nicht.
        Assert.Equal(None, harness.All(Alone(paying with { BirthYear = Answer.Of(2012), Education = Answer.Of(Education.MiddleSchool) })));
        Assert.Equal(Whole, harness.All(Alone(Student with { LivesWith = Answer.Of(LivesWith.Me) })));
    }

    [Fact]
    public void In_the_year_the_child_reaches_an_age_limit_the_deduction_needs_a_check()
    {
        const string Check = "be income child:1 needs_check 5000/- {bitte_pruefen_altersgrenze}" + Federal;

        Assert.Equal(Check, harness.All(Alone(Pupil with { BirthYear = Answer.Of(2013) })));
        Assert.Equal(Check, harness.All(Alone(Pupil with { BirthYear = Answer.Of(2021), Education = Answer.Of(Education.Kindergarten) })));
        Assert.Equal(Whole, harness.All(Alone(Pupil with { BirthYear = Answer.Of(2020), Education = Answer.Of(Education.PrimarySchool) })));
        Assert.Equal(Whole, harness.All(Alone(Pupil with { BirthYear = Answer<int>.NotAsked })));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount_or_no_deduction()
    {
        var withoutMaximum = new RuleHarness("auswaertige-ausbildung", new Dictionary<string, decimal?> { ["be:ausbildungskosten.max"] = null });
        var withoutMajority = new RuleHarness("auswaertige-ausbildung", new Dictionary<string, decimal?> { ["be:kinder.volljaehrigkeit_alter"] = null });
        var withoutAgeLimit = new RuleHarness("auswaertige-ausbildung", new Dictionary<string, decimal?> { ["be:ausbildungskosten.keine_verpflegung_bis_lebensjahr"] = null });

        Assert.Equal("be income child:1 likely -/-" + Federal, withoutMaximum.All(Alone(Pupil)));
        Assert.Null(withoutMaximum.Line(Alone(Separate), JurisdictionId.Be, Scope.Child(1)).Calculation);
        Assert.Equal(None, withoutMajority.All(Alone(Pupil)));
        Assert.Equal(Whole, withoutAgeLimit.All(Alone(Pupil with { BirthYear = Answer.Of(2013) })));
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

    private static TaxpayerProfile Cohabiting(PartnerSituation partner, params ChildAnswers[] children) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Concubinage),
        PartnerSituation = Answer.Of(partner),
        Persons = [Employee],
        Children = children,
    };
}
