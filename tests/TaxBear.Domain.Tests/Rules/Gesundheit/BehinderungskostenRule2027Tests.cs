using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Gesundheit;

/// <summary>
/// Behinderungsbedingte Kosten ab 2027 mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): beim Bund nach KS 11a
/// Pflege über 50 Minuten, Hörverlust ab 40 dB, Sehschärfe unter 0.4 (40 Prozent) oder Gesichtsfeld bis 15 Grad; Pauschalen mit
/// Hilflosenentschädigung 2100, 4200 und 6300, ohne sie 1200 für Dolmetschdienste und 1300 für Transporte. Beim Kanton wie 2026
/// nach TaxInfo: Pflege ab 50 Minuten, Sehrest bis 10 Prozent. Entscheidungsprotokoll vom 2026-12-23, Task 2.12.
/// </summary>
public sealed class BehinderungskostenRule2027Tests
{
    private const string None = "be income household not_applicable | ch income household not_applicable";
    private const string Circular = "bitte_pruefen_kreisschreiben_11a";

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

    private static readonly HealthAnswers Disabled = Healthy with { DisabilityBenefits = Answer.Of(true) };

    private readonly RuleHarness harness = new("behinderungskosten", year: 2027);

    [Theory]
    [InlineData(HelplessnessAllowance.Light, 2000, 2100)]
    [InlineData(HelplessnessAllowance.Medium, 4000, 4200)]
    [InlineData(HelplessnessAllowance.Severe, 6000, 6300)]
    public void With_a_helplessness_allowance_the_grade_decides(HelplessnessAllowance grade, int canton, int federal)
    {
        Assert.Equal(
            $"be income household needs_check {canton}/{canton} {{{Circular}}} | ch income household likely {federal}/{federal}",
            All(Healthy with { HelplessnessAllowance = Answer.Of(grade) }));
    }

    /// <summary>Gleicher Betrag bei Kanton und Bund: kein Hinweis.</summary>
    [Fact]
    public void The_same_flat_amount_needs_no_hint()
    {
        var same = new RuleHarness("behinderungskosten", new Dictionary<string, decimal?> { ["ch:behinderung.pauschale_he_leicht"] = 2000 }, year: 2027);

        Assert.Equal(
            "be income household likely 2000/2000 | ch income household likely 2000/2000",
            same.All(Alone(Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Light) })));
    }

    [Fact]
    public void Higher_costs_replace_the_flat_amount_and_never_add_to_it()
    {
        var health = Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Medium), DisabilityCosts = Answer.Of(true) };

        Assert.EndsWith("ch income household likely -/5000", All(health with { DisabilityCostsAmount = Answer.Of(5000m) }), StringComparison.Ordinal);
        Assert.EndsWith("ch income household likely -/4200", All(health with { DisabilityCostsAmount = Answer.Of(1000m) }), StringComparison.Ordinal);
    }

    /// <summary>Dialyse, Gehörlosigkeit und Blindheit haben beim Bund keine eigene Pauschale mehr.</summary>
    [Fact]
    public void The_dropped_flat_amounts_remain_at_the_canton_only()
    {
        const string Rest = "ch income household not_applicable";

        Assert.Equal($"be income household needs_check 3000/3000 {{{Circular}}} | {Rest}", All(Healthy with { Dialysis = Answer.Of(true) }));
        Assert.Equal($"be income household needs_check 1000/1000 {{{Circular}}} | {Rest}", All(Healthy with { HearingLoss = Answer.Of(60m) }));
        Assert.Equal($"be income household needs_check 1500/1500 {{{Circular}}} | {Rest}", All(Healthy with { ResidualVision = Answer.Of(3m) }));
    }

    [Fact]
    public void Interpreters_and_transport_have_a_federal_flat_amount_without_the_allowance()
    {
        Assert.Equal(
            $"be income household needs_check 1000/1000 {{{Circular}}} | ch income household likely 1200/1200",
            All(Healthy with { HearingLoss = Answer.Of(60m), InterpreterServices = Answer.Of(true) }));
        Assert.Equal(
            $"be income household needs_check -/- {{{Circular}}} | ch income household likely 1300/1300",
            All(Disabled with { MedicalVisits = Answer.Of(true) }));

        // Mit Hilflosenentschädigung nur deren Pauschale.
        Assert.EndsWith(
            "ch income household likely 2100/2100",
            All(Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Light), MedicalVisits = Answer.Of(true) }),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Flat_amounts_for_single_costs_leave_the_total_open()
    {
        Assert.EndsWith(
            "ch income household needs_check -/- {bitte_pruefen_dolmetsch_und_transport_bund}",
            All(Disabled with { InterpreterServices = Answer.Of(true), MedicalVisits = Answer.Of(true) }),
            StringComparison.Ordinal);
        Assert.Equal(
            $"be income household needs_check -/3000 {{{Circular}}} | ch income household needs_check -/- {{bitte_pruefen_pauschale_und_kosten_bund}}",
            All(Disabled with { MedicalVisits = Answer.Of(true), DisabilityCosts = Answer.Of(true), DisabilityCostsAmount = Answer.Of(3000m) }));
        Assert.EndsWith(
            "ch income household needs_check -/- [person.medical_visits]",
            All(Disabled with { MedicalVisits = Answer<bool>.Unknown }),
            StringComparison.Ordinal);
    }

    /// <summary>Beim Kanton entscheiden offene Antworten, ob der Hinweis auf das KS 11a noch dazukommt (Spec 002, AK-4.4).</summary>
    [Fact]
    public void Open_answers_about_visits_and_interpreters_stay_open_at_the_canton()
    {
        Assert.StartsWith("be income household needs_check -/- [person.medical_visits]", All(Healthy with { MedicalVisits = Answer<bool>.Unknown }), StringComparison.Ordinal);
        Assert.StartsWith("be income household needs_check -/- [person.interpreter_services]", All(Healthy with { InterpreterServices = Answer<bool>.Unknown }), StringComparison.Ordinal);
    }

    /// <summary>Ohne Merkmal einer Behinderung ist auch mit regelmässigen Arztbesuchen offen, ob die Person als behindert gilt.</summary>
    [Fact]
    public void Regular_visits_alone_do_not_prove_a_disability()
    {
        Assert.EndsWith(
            "ch income household needs_check -/- {bitte_pruefen_behinderung}",
            All(Healthy with { MedicalVisits = Answer.Of(true) }),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Vision_counts_below_the_federal_threshold_or_with_a_narrow_field()
    {
        const string Different = $"be income household needs_check -/- {{bitte_pruefen_behinderung, {Circular}}} | ch income household likely -/500";
        const string Neither = "be income household needs_check -/- {bitte_pruefen_behinderung} | ch income household needs_check -/- {bitte_pruefen_behinderung}";

        Assert.Equal("be income household likely -/500 | ch income household likely -/500", All(WithCosts(Healthy with { ResidualVision = Answer.Of(10m) })));
        Assert.Equal(Different, All(WithCosts(Healthy with { ResidualVision = Answer.Of(39m) })));
        Assert.Equal(Neither, All(WithCosts(Healthy with { ResidualVision = Answer.Of(40m) })));
        Assert.Equal(Different, All(WithCosts(Healthy with { VisualField = Answer.Of(15m) })));
        Assert.Equal(Neither, All(WithCosts(Healthy with { VisualField = Answer.Of(16m) })));

        // Ohne Kosten gibt es nichts abzuziehen, auch keinen Hinweis; mit IV-Leistungen spielt die Schwelle keine Rolle.
        Assert.Equal(None, All(Healthy with { ResidualVision = Answer.Of(39m) }));
        Assert.Equal("be income household likely -/500 | ch income household likely -/500", All(WithCosts(Disabled with { ResidualVision = Answer.Of(39m) })));
    }

    [Fact]
    public void Exactly_the_care_minutes_count_at_the_canton_only()
    {
        Assert.Equal(
            $"be income household needs_check -/500 {{{Circular}}} | ch income household needs_check -/- {{bitte_pruefen_behinderung}}",
            All(WithCosts(Spitex(50))));
        Assert.Equal("be income household likely -/500 | ch income household likely -/500", All(WithCosts(Spitex(51))));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_behinderung} | ch income household needs_check -/- {bitte_pruefen_behinderung}",
            All(WithCosts(Spitex(49))));
    }

    [Fact]
    public void A_nursing_home_has_an_amount_at_the_canton_only()
    {
        var home = Healthy with { Care = Answer.Of(CareSetting.NursingHome), CareLevel = Answer.Of(3), NursingHomeCosts = Answer.Of(40000m) };

        Assert.Equal("be income household likely -/25000 | ch income household needs_check -/- {bitte_pruefen_heim_bund}", All(home));
        Assert.Equal(
            "be income household likely -/55000 | ch income household needs_check -/- {bitte_pruefen_heim_bund}",
            harness.All(RuleHarness.Couple(new PersonAnswers { Health = home }, new PersonAnswers { Health = home })));

        // Tiefe Pflegestufe ohne Zusammenhang mit einer Behinderung: keine behinderungsbedingten Kosten.
        Assert.Equal(None, All(home with { CareLevel = Answer.Of(2), NursingHomeDisability = Answer.Of(false) }));
    }

    [Fact]
    public void Children_get_the_federal_flat_amount_only_while_they_are_minors()
    {
        var child = new ChildAnswers
        {
            BirthYear = Answer.Of(2017),
            Relationship = Answer.Of(ChildRelationship.Own),
            OtherParent = Answer.Of(OtherParent.None),
            Health = Healthy with { HelplessnessAllowance = Answer.Of(HelplessnessAllowance.Severe) },
        };
        var student = child with
        {
            BirthYear = Answer.Of(2005),
            Education = Answer.Of(Education.University),
            FirstEducation = Answer.Of(true),
            LivesWith = Answer.Of(LivesWith.Me),
        };

        Assert.Equal(
            $"be income household needs_check 6000/6000 {{{Circular}}} | ch income household likely 6300/6300",
            harness.All(new TaxpayerProfile { Persons = [new PersonAnswers()], Children = [child] }));
        Assert.Equal(
            "be income household not_applicable | ch income household needs_check -/- {bitte_pruefen_pauschale_volljaehriges_kind_bund}",
            harness.All(new TaxpayerProfile { Persons = [new PersonAnswers()], Children = [student] }));
    }

    private static HealthAnswers Spitex(int minutes) => Healthy with { Care = Answer.Of(CareSetting.Spitex), CareMinutes = Answer.Of(minutes) };

    private static HealthAnswers WithCosts(HealthAnswers health) => health with { DisabilityCosts = Answer.Of(true), DisabilityCostsAmount = Answer.Of(500m) };

    private static TaxpayerProfile Alone(HealthAnswers health) => RuleHarness.Single(new PersonAnswers { Health = health });

    private string All(HealthAnswers health) => harness.All(Alone(health));
}
