using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Gesundheit;

/// <summary>
/// Krankheits- und Unfallkosten mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Selbstbehalt 4 Prozent des
/// Reineinkommens beim Kanton und 6 Prozent beim Bund, Pauschale bei Zöliakie 2000 (Kanton), bei einer andauernden Diät 1800
/// (Bund), im Heim ohne Behinderung bis Pflegestufe 2. Reineinkommen 50000, also Selbstbehalt 2000 bzw. 3000; Steuerjahr 2026.
/// </summary>
public sealed class KrankheitskostenRuleTests
{
    private const string None = "be income household not_applicable | ch income household not_applicable";

    private static readonly PersonAnswers Person = new() { Employment = Answer.Of(Employment.EmployedMain) };

    /// <summary>Kind, das im Steuerjahr 10 wird, ohne anderen Elternteil, mit dem der Kinderabzug geteilt wird.</summary>
    private static readonly ChildAnswers Child = new()
    {
        BirthYear = Answer.Of(2016),
        Relationship = Answer.Of(ChildRelationship.Own),
        OtherParent = Answer.Of(OtherParent.None),
    };

    private static readonly HealthAnswers Coeliac = new() { Diet = Answer.Of(Diet.Coeliac) };

    /// <summary>Zöliakie mit andauernder Diät: Pauschale beim Kanton und beim Bund.</summary>
    private static readonly HealthAnswers PermanentCoeliac = Coeliac with { DietPermanent = Answer.Of(true) };

    private readonly RuleHarness harness = new("krankheitskosten");

    [Fact]
    public void Costs_above_the_retention_count_without_maximum()
    {
        Assert.Equal("be income household likely -/3000 | ch income household likely -/2000", harness.All(Costs(5000)));
        Assert.Equal(
            "selbstbehalt: kosten=5000 prozent=4 reineinkommen=50000 selbstbehalt=2000 abzug=3000",
            Calculation(Costs(5000), JurisdictionId.Be));
        Assert.Equal("be income household likely -/500 | ch income household not_applicable", harness.All(Costs(2500)));
    }

    [Fact]
    public void Costs_up_to_the_retention_give_no_deduction()
    {
        Assert.Equal(None, harness.All(Costs(2000)));
        Assert.Equal(None, harness.All(Costs(null)));
        Assert.Equal(None, harness.All(Costs(null) with { MedicalCosts = Answer<bool>.NotAsked }));
    }

    [Fact]
    public void Without_an_amount_only_the_method_is_shown()
    {
        const string Open = "be income household likely -/- | ch income household likely -/-";

        Assert.Equal(Open, harness.All(Costs(5000) with { MedicalCostsAmount = Answer<decimal>.Unknown }));
        Assert.Equal(Open, harness.All(Costs(5000) with { MedicalCostsAmount = Answer<decimal>.NotAsked }));
        Assert.Equal(Open, harness.All(Costs(5000) with { NetIncomeBe = Answer<decimal>.Unknown, NetIncomeCh = Answer<decimal>.NotAsked }));
        Assert.Equal("berechnungsweise: prozent=4", Calculation(Costs(5000) with { NetIncomeBe = Answer<decimal>.Unknown }, JurisdictionId.Be));
        Assert.Equal(
            "be income household needs_check -/- [household.medical_costs] | ch income household needs_check -/- [household.medical_costs]",
            harness.All(Costs(5000) with { MedicalCosts = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Coeliac_disease_gives_a_flat_amount_at_the_canton()
    {
        var profile = Costs(1000, Person with { Health = Coeliac with { DietPermanent = Answer.Of(true) } });

        Assert.Equal("be income household likely -/1000 | ch income household not_applicable", harness.All(profile));
        Assert.Equal(
            "selbstbehalt_pauschalen: kosten=3000 pauschalen=2000 prozent=4 reineinkommen=50000 selbstbehalt=2000 abzug=1000",
            Calculation(profile, JurisdictionId.Be));

        // Auch ohne weitere Kosten.
        var lowIncome = Costs(null, Person with { Health = Coeliac with { DietPermanent = Answer.Of(true) } }) with
        {
            NetIncomeBe = Answer.Of(25000m),
            NetIncomeCh = Answer.Of(25000m),
        };
        Assert.Equal("be income household likely -/1000 | ch income household likely -/300", harness.All(lowIncome));
    }

    [Fact]
    public void A_permanent_diet_gives_a_flat_amount_at_the_federal_level()
    {
        var permanent = Costs(2000, Person with { Health = Coeliac with { DietPermanent = Answer.Of(true) } });

        Assert.Equal("be income household likely -/2000 | ch income household likely -/800", harness.All(permanent));
        Assert.Equal(
            "selbstbehalt_pauschalen: kosten=3800 pauschalen=1800 prozent=6 reineinkommen=50000 selbstbehalt=3000 abzug=800",
            Calculation(permanent, JurisdictionId.Ch));

        // Bei einer anderen andauernden Diät und bei Zöliakie ohne andauernde Diät kennt TaxBear die Mehrkosten nicht getrennt.
        Assert.Equal(
            "be income household likely -/3000 | ch income household needs_check -/- {bitte_pruefen_diaet_bund}",
            harness.All(Costs(5000, Person with { Health = new() { Diet = Answer.Of(Diet.Other), DietPermanent = Answer.Of(true) } })));
        Assert.Equal(
            "be income household likely -/2000 | ch income household needs_check -/- {bitte_pruefen_diaet_bund}",
            harness.All(Costs(2000, Person with { Health = Coeliac with { DietPermanent = Answer.Of(false) } })));

        // Diabetes und eine Diät, die nicht andauert: die Mehrkosten in den Kosten.
        Assert.Equal(
            "be income household likely -/3000 | ch income household likely -/2000",
            harness.All(Costs(5000, Person with { Health = new() { Diet = Answer.Of(Diet.Diabetes), DietPermanent = Answer.Of(true) } })));
        Assert.Equal(
            "be income household likely -/3000 | ch income household likely -/2000",
            harness.All(Costs(5000, Person with { Health = new() { Diet = Answer.Of(Diet.Other), DietPermanent = Answer.Of(false) } })));
    }

    [Fact]
    public void An_open_diet_is_named()
    {
        Assert.Equal(
            "be income household needs_check -/- [person.diet] | ch income household needs_check -/- [person.diet]",
            harness.All(Costs(5000, Person with { Health = new() { Diet = Answer<Diet>.Unknown } })));
        Assert.Equal(
            "be income household likely -/4000 | ch income household needs_check -/- [person.diet_permanent]",
            harness.All(Costs(4000, Person with { Health = Coeliac with { DietPermanent = Answer<bool>.Unknown } })));
    }

    [Fact]
    public void In_a_nursing_home_without_disability_the_costs_need_a_check()
    {
        var home = new HealthAnswers { Care = Answer.Of(CareSetting.NursingHome), CareLevel = Answer.Of(2), NursingHomeDisability = Answer.Of(false) };
        const string Check = "be income household needs_check -/- {bitte_pruefen_heim_kanton} | ch income household needs_check -/- {bitte_pruefen_heim_bund}";

        Assert.Equal(Check, harness.All(Costs(5000, Person with { Health = home })));
        Assert.Equal(Check, harness.All(Costs(null, Person with { Health = home })));
        Assert.Equal(
            "be income household needs_check -/- [person.nursing_home_disability] {bitte_pruefen_heim_kanton} | ch income household needs_check -/- [person.nursing_home_disability] {bitte_pruefen_heim_bund}",
            harness.All(Costs(5000, Person with { Health = home with { NursingHomeDisability = Answer<bool>.Unknown } })));

        // Mit Behinderung oder über der Pflegestufe ohne Behinderung zählen die Heimkosten als behinderungsbedingt.
        Assert.Equal(
            "be income household likely -/3000 | ch income household likely -/2000",
            harness.All(Costs(5000, Person with { Health = home with { NursingHomeDisability = Answer.Of(true) } })));
        Assert.Equal(
            "be income household likely -/3000 | ch income household likely -/2000",
            harness.All(Costs(5000, Person with { Health = home with { CareLevel = Answer.Of(3) } })));
    }

    [Fact]
    public void An_unclear_care_or_level_is_named()
    {
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_pflegestufe} | ch income household needs_check -/- {bitte_pruefen_pflegestufe}",
            harness.All(Costs(5000, Person with { Health = new() { Care = Answer.Of(CareSetting.NursingHome), CareLevel = Answer<int>.Unknown } })));
        Assert.Equal(
            "be income household needs_check -/- [person.care] | ch income household needs_check -/- [person.care]",
            harness.All(Costs(5000, Person with { Health = new() { Care = Answer<CareSetting>.Unknown } })));
        Assert.Equal(
            "be income household likely -/3000 | ch income household likely -/2000",
            harness.All(Costs(5000, Person with { Health = new() { Care = Answer.Of(CareSetting.Spitex) } })));
    }

    [Fact]
    public void Children_count_with_their_share_of_the_child_deduction()
    {
        var lowIncome = Costs(null) with { NetIncomeBe = Answer.Of(25000m), NetIncomeCh = Answer.Of(25000m) };

        Assert.Equal(
            "be income household likely -/1000 | ch income household likely -/300",
            harness.All(lowIncome with { Children = [Child with { Health = PermanentCoeliac }] }));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_pauschale_halber_kinderabzug} | ch income household needs_check -/- {bitte_pruefen_pauschale_halber_kinderabzug}",
            harness.All(lowIncome with { Children = [Shared(Child) with { Health = PermanentCoeliac }] }));

        // Ohne Kinderabzug macht das Kind seine Kosten selbst geltend.
        var paid = Shared(Child) with { Maintenance = Answer.Of(Maintenance.ByMe), LivesWith = Answer.Of(LivesWith.OtherParent), Health = PermanentCoeliac };
        Assert.Equal(None, harness.All(lowIncome with { Children = [paid] }));
    }

    [Fact]
    public void An_open_child_deduction_refers_to_it_if_there_are_costs()
    {
        var open = Child with { OtherParent = Answer<OtherParent>.Unknown };

        Assert.Equal(
            "be income household needs_check -/- [child.other_parent] {bitte_pruefen_kinderabzug} | ch income household needs_check -/- [child.other_parent] {bitte_pruefen_kinderabzug}",
            harness.All(Costs(5000) with { Children = [open] }));
        Assert.Equal(None, harness.All(Costs(null) with { Children = [open] }));
        Assert.Equal(
            "be income household needs_check -/- [child.other_parent] {bitte_pruefen_kinderabzug} | ch income household needs_check -/- [child.other_parent] {bitte_pruefen_kinderabzug}",
            harness.All(Costs(null) with { Children = [open with { Health = PermanentCoeliac }] }));
    }

    [Fact]
    public void Without_parameter_values_there_is_no_amount()
    {
        var withoutPercent = new RuleHarness("krankheitskosten", new Dictionary<string, decimal?> { ["be:krankheitskosten.selbstbehalt_prozent"] = null });
        var withoutFlat = new RuleHarness("krankheitskosten", new Dictionary<string, decimal?> { ["be:krankheitskosten.pauschale_zoeliakie"] = null });
        var withoutLevel = new RuleHarness("krankheitskosten", new Dictionary<string, decimal?> { ["be:behinderung.pflegestufe_ohne_behinderung_bis"] = null });

        Assert.Equal("be income household likely -/- | ch income household likely -/2000", withoutPercent.All(Costs(5000)));
        Assert.Equal("-", RuleHarness.Calculation(withoutPercent.Line(Costs(5000), JurisdictionId.Be, Scope.Household)));
        Assert.Equal(
            "be income household likely -/- | ch income household likely -/3800",
            withoutFlat.All(Costs(5000, Person with { Health = Coeliac with { DietPermanent = Answer.Of(true) } })));
        Assert.Equal(
            "be income household needs_check -/- {bitte_pruefen_pflegestufe} | ch income household needs_check -/- {bitte_pruefen_heim_bund}",
            withoutLevel.All(Costs(5000, Person with { Health = new() { Care = Answer.Of(CareSetting.NursingHome), CareLevel = Answer.Of(1), NursingHomeDisability = Answer.Of(false) } })));
    }

    private string Calculation(TaxpayerProfile profile, JurisdictionId jurisdiction) =>
        RuleHarness.Calculation(harness.Line(profile, jurisdiction, Scope.Household));

    /// <summary>Wie das Kind, in getrennten Haushalten, gemeinsame elterliche Sorge, keine Kinderalimente: halber Abzug.</summary>
    private static ChildAnswers Shared(ChildAnswers child) => child with
    {
        OtherParent = Answer.Of(OtherParent.SeparateHousehold),
        Custody = Answer.Of(Custody.Joint),
        Maintenance = Answer.Of(Maintenance.None),
    };

    /// <summary>Ein Haushalt mit Reineinkommen 50000; ohne Betrag keine Krankheitskosten.</summary>
    private static TaxpayerProfile Costs(decimal? amount, PersonAnswers? person = null) => new()
    {
        MaritalStatus = Answer.Of(MaritalStatus.Single),
        LivingArrangement = Answer.Of(LivingArrangement.Alone),
        Persons = [person ?? Person],
        MedicalCosts = Answer.Of(amount is not null),
        MedicalCostsAmount = amount is { } value ? Answer.Of(value) : Answer<decimal>.NotAsked,
        NetIncomeBe = Answer.Of(50000m),
        NetIncomeCh = Answer.Of(50000m),
    };
}
