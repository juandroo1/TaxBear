using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Familie;

/// <summary>
/// Zweiverdienerabzug mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): beim Kanton 5 Prozent des
/// Erwerbseinkommens beider Ehegatten, höchstens 6000; beim Bund 40 Prozent des niedrigeren massgebenden
/// Erwerbseinkommens, mindestens 5000, höchstens 12000. Die übrigen Berufskosten betragen 2 Prozent des Nettolohns beim
/// Kanton (1000 bis 3000) und 4 Prozent beim Bund (1500 bis 3500).
/// </summary>
public sealed class ZweiverdienerabzugRuleTests
{
    private readonly RuleHarness harness = new("zweiverdienerabzug");

    [Fact]
    public void Two_employed_spouses_get_it_automatically()
    {
        var profile = Couple(Employee(100000), Employee(60000));

        Assert.Equal("be income household automatic 6000/6000 | ch income household automatic 12000/12000", harness.All(profile));
        Assert.Equal("kanton: prozent=5 einkommen=160000 maximum=6000 abzug=6000", Calculation(profile, JurisdictionId.Be));
        Assert.Equal("bund: prozent=40 niedrigeres=57600 minimum=5000 maximum=12000 abzug=12000", Calculation(profile, JurisdictionId.Ch));
    }

    [Fact]
    public void The_federal_deduction_lies_between_minimum_and_maximum()
    {
        var middle = Couple(Employee(100000), Employee(20000));
        Assert.Equal("ch income household automatic 12000/7400", Line(middle, JurisdictionId.Ch));
        Assert.Equal("bund: prozent=40 niedrigeres=18500 minimum=5000 maximum=12000 abzug=7400", Calculation(middle, JurisdictionId.Ch));

        var raised = Couple(Employee(100000), Employee(12000));
        Assert.Equal("ch income household automatic 12000/5000", Line(raised, JurisdictionId.Ch));
        Assert.Equal("bund: prozent=40 niedrigeres=10500 minimum=5000 maximum=12000 abzug=5000", Calculation(raised, JurisdictionId.Ch));
    }

    /// <summary>
    /// Beim Kanton nicht mehr als das kleinere Erwerbseinkommen nach Abzug der Berufskosten; beim Bund unter dem Mindestbetrag
    /// nur dieses Einkommen.
    /// </summary>
    [Fact]
    public void A_small_income_limits_the_deduction()
    {
        var profile = Couple(Employee(100000), Employee(3000));

        Assert.Equal("be income household automatic 6000/2000 | ch income household automatic 12000/1500", harness.All(profile));
        Assert.Equal(
            "kanton_kleineres: prozent=5 einkommen=103000 maximum=6000 kleineres=2000 abzug=2000",
            Calculation(profile, JurisdictionId.Be));
        Assert.Equal("bund_unter_minimum: niedrigeres=1500 minimum=5000 abzug=1500", Calculation(profile, JurisdictionId.Ch));
    }

    [Fact]
    public void Without_a_positive_income_of_both_there_is_no_deduction()
    {
        const string None = "be income household not_applicable | ch income household not_applicable";
        Assert.Equal(None, harness.All(Couple(Employee(100000), Employee(1000))));
        Assert.Equal(None, harness.All(Couple(Employee(100000), SelfEmployed(-10000))));
        Assert.Equal(None, harness.All(Couple(Employee(100000), new PersonAnswers { Employment = Answer.Of(Employment.NotEmployed) })));
        Assert.Equal(None, harness.All(Couple(Employee(100000), new PersonAnswers { Employment = Answer.Of(Employment.Retired) })));
    }

    [Fact]
    public void Replacement_income_counts_as_earned_income()
    {
        var spouse = new PersonAnswers
        {
            Employment = Answer.Of(Employment.NotEmployed),
            ReplacementIncome = Answer.Of(true),
            ReplacementIncomeAmount = Answer.Of(20000m),
        };

        Assert.Equal("be income household automatic 6000/6000 | ch income household automatic 12000/8000", harness.All(Couple(Employee(100000), spouse)));
    }

    [Fact]
    public void Only_married_couples_with_two_persons_get_it()
    {
        var couple = Couple(Employee(100000), Employee(60000));
        const string None = "be income household not_applicable | ch income household not_applicable";

        Assert.Equal(None, harness.All(couple with { MaritalStatus = Answer.Of(MaritalStatus.Separated) }));
        Assert.Equal(None, harness.All(couple with { MaritalStatus = Answer<MaritalStatus>.NotAsked }));
        Assert.Equal(None, harness.All(couple with { Persons = [Employee(100000)] }));
        Assert.Equal(
            "be income household needs_check 6000/- [household.marital_status] | ch income household needs_check 12000/- [household.marital_status]",
            harness.All(couple with { MaritalStatus = Answer<MaritalStatus>.Unknown }));
    }

    [Fact]
    public void Unknown_employment_needs_a_check()
    {
        Assert.Equal(
            "be income household needs_check 6000/- [person.employment] | ch income household needs_check 12000/- [person.employment]",
            harness.All(Couple(Employee(100000), new PersonAnswers { Employment = Answer<Employment>.Unknown })));
        Assert.Equal(
            "be income household needs_check 6000/- [person.replacement_income] | ch income household needs_check 12000/- [person.replacement_income]",
            harness.All(Couple(
                Employee(100000),
                new PersonAnswers { Employment = Answer.Of(Employment.NotEmployed), ReplacementIncome = Answer<bool>.Unknown })));
    }

    /// <summary>
    /// Fehlt ein Betrag, zeigt die Zeile den Höchstbetrag und die Berechnungsweise; ebenso mit Beiträgen an die 2. Säule
    /// ausserhalb des Lohnausweises ohne Betrag oder mit der Antwort «weiss nicht».
    /// </summary>
    [Fact]
    public void Missing_amounts_show_the_method()
    {
        const string Method = "be income household automatic 6000/- | ch income household automatic 12000/-";
        var withoutWage = Couple(Employee(100000), new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) });
        Assert.Equal(Method, harness.All(withoutWage));
        Assert.Equal("kanton_berechnungsweise: prozent=5 maximum=6000", Calculation(withoutWage, JurisdictionId.Be));
        Assert.Equal("bund_berechnungsweise: prozent=40 minimum=5000 maximum=12000", Calculation(withoutWage, JurisdictionId.Ch));

        Assert.Equal(Method, harness.All(Couple(Employee(100000), Employee(60000) with { PensionContributions = Answer.Of(true) })));
        Assert.Equal(Method, harness.All(Couple(Employee(100000), Employee(60000) with { PensionContributions = Answer<bool>.Unknown })));
        Assert.Equal(
            Method,
            harness.All(Couple(Employee(100000), Employee(60000) with
            {
                PensionContributions = Answer.Of(true),
                PensionContributionsAmount = Answer<decimal>.Unknown,
            })));
    }

    /// <summary>
    /// Beiträge an die 2. Säule ausserhalb des Lohnausweises zieht das massgebende Erwerbseinkommen ab wie die Berufskosten
    /// (Entscheidungsprotokoll vom 2026-12-13, Task 2.10).
    /// </summary>
    [Fact]
    public void Pension_contributions_outside_the_salary_statement_reduce_the_income()
    {
        // Bund: 20000 - übrige Berufskosten 1500 - Beiträge 5000 = 13500, davon 40 Prozent.
        var federal = Couple(Employee(100000), Employee(20000) with { PensionContributions = Answer.Of(true), PensionContributionsAmount = Answer.Of(5000m) });
        Assert.Equal("ch income household automatic 12000/5400", Line(federal, JurisdictionId.Ch));
        Assert.Equal("bund: prozent=40 niedrigeres=13500 minimum=5000 maximum=12000 abzug=5400", Calculation(federal, JurisdictionId.Ch));

        // Kanton: das kleinere Erwerbseinkommen nach Abzug der Berufskosten und der Beiträge, 8000 - 1000 - 4000 = 3000.
        var canton = Couple(Employee(100000), Employee(8000) with { PensionContributions = Answer.Of(true), PensionContributionsAmount = Answer.Of(4000m) });
        Assert.Equal("be income household automatic 6000/3000", Line(canton, JurisdictionId.Be));
        Assert.Equal(
            "kanton_kleineres: prozent=5 einkommen=108000 maximum=6000 kleineres=3000 abzug=3000",
            Calculation(canton, JurisdictionId.Be));
        Assert.Equal("bund_unter_minimum: niedrigeres=2500 minimum=5000 abzug=2500", Calculation(canton, JurisdictionId.Ch));

        // Ohne Beiträge: 8000 - 1000 = 7000 liegt über 5 Prozent von 108000.
        var without = Couple(Employee(100000), Employee(8000) with { PensionContributions = Answer.Of(false) });
        Assert.Equal("be income household automatic 6000/5400", Line(without, JurisdictionId.Be));
    }

    /// <summary>Ein grosses Einkommen ohne genauen Betrag kann den Abzug trotzdem festlegen.</summary>
    [Fact]
    public void A_known_lower_bound_can_be_enough()
    {
        var profile = Couple(Employee(100000), SelfEmployed(50000)) with { Children = [new ChildAnswers()] };

        Assert.Equal("be income household automatic 6000/6000 | ch income household automatic 12000/12000", harness.All(profile));
        Assert.Equal("kanton_berechnungsweise: prozent=5 maximum=6000", Calculation(profile, JurisdictionId.Be));
    }

    /// <summary>Kinder- und Familienzulagen Selbständiger kennt TaxBear nicht: Mit Kindern ist ihr Einkommen nach oben offen.</summary>
    [Fact]
    public void With_children_the_income_of_self_employed_is_open()
    {
        var couple = Couple(Employee(100000), SelfEmployed(4000));

        Assert.Equal("be income household automatic 6000/4000 | ch income household automatic 12000/4000", harness.All(couple));
        Assert.Equal(
            "be income household automatic 6000/- | ch income household automatic 12000/-",
            harness.All(couple with { Children = [new ChildAnswers()] }));
    }

    /// <summary>
    /// Mitarbeit ohne Lohn: «Bitte prüfen» mit dem berechneten Betrag; beim Kanton ohne die Grenze beim kleineren
    /// Erwerbseinkommen, beim Bund mit je der Hälfte des gemeinsamen Einkommens aus selbständiger Erwerbstätigkeit.
    /// </summary>
    [Fact]
    public void Cooperation_in_the_spouses_business_needs_a_check()
    {
        var helper = new PersonAnswers
        {
            Employment = Answer.Of(Employment.NotEmployed),
            SpouseBusiness = Answer.Of(true),
            SpouseBusinessWage = Answer.Of(false),
        };
        var profile = Couple(SelfEmployed(80000), helper);

        Assert.Equal(
            "be income household needs_check 6000/4000 {bitte_pruefen_mitarbeit} | ch income household needs_check 12000/12000 {bitte_pruefen_mitarbeit}",
            harness.All(profile));
        Assert.Equal("kanton: prozent=5 einkommen=80000 maximum=6000 abzug=4000", Calculation(profile, JurisdictionId.Be));
        Assert.Equal("bund: prozent=40 niedrigeres=40000 minimum=5000 maximum=12000 abzug=12000", Calculation(profile, JurisdictionId.Ch));

        // Mit Mitarbeit gilt beim Kanton die Grenze beim kleineren Erwerbseinkommen nicht; ohne Mitarbeit wären es 2000.
        Assert.Equal(
            "be income household needs_check 6000/5150 {bitte_pruefen_mitarbeit}",
            Line(Couple(Employee(100000), Employee(3000) with { SpouseBusiness = Answer.Of(true) }), JurisdictionId.Be));
    }

    [Fact]
    public void Cooperation_with_a_wage_is_an_employment()
    {
        var spouse = Employee(60000) with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(true) };

        Assert.Equal(
            "be income household automatic 6000/6000 | ch income household automatic 12000/12000",
            harness.All(Couple(SelfEmployed(80000), spouse)));
        Assert.Equal(
            "be income household not_applicable | ch income household not_applicable",
            harness.All(Couple(SelfEmployed(80000), spouse with { Employment = Answer.Of(Employment.NotEmployed), NetWage = Answer<decimal>.NotAsked })));
    }

    [Fact]
    public void Unknown_cooperation_needs_a_check()
    {
        var helper = new PersonAnswers { Employment = Answer.Of(Employment.NotEmployed), SpouseBusiness = Answer<bool>.Unknown };

        Assert.Equal(
            "be income household needs_check 6000/- [person.spouse_business] | ch income household needs_check 12000/- [person.spouse_business]",
            harness.All(Couple(SelfEmployed(80000), helper)));
        Assert.Equal(
            "be income household needs_check 6000/- [person.spouse_business_wage] | ch income household needs_check 12000/- [person.spouse_business_wage]",
            harness.All(Couple(SelfEmployed(80000), helper with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer<bool>.Unknown })));
    }

    /// <summary>
    /// Beim Kanton sagen die Quellen verschieden, ob ein Einkauf in die Pensionskasse vom kleineren Erwerbseinkommen abgeht
    /// (Frage 30): «Bitte prüfen», wenn er das Ergebnis ändert. Beim Bund geht er ab.
    /// </summary>
    [Fact]
    public void A_buy_in_that_changes_the_cantonal_result_needs_a_check()
    {
        var buyIn = Employee(10000) with { PensionBuyIn = Answer.Of(true), PensionBuyInAmount = Answer.Of(5000m) };

        Assert.Equal(
            "be income household needs_check 6000/- {bitte_pruefen_einkauf_kanton} | ch income household automatic 12000/3500",
            harness.All(Couple(Employee(100000), buyIn)));
        Assert.Equal("kanton_berechnungsweise: prozent=5 maximum=6000", Calculation(Couple(Employee(100000), buyIn), JurisdictionId.Be));

        Assert.Equal(
            "be income household automatic 6000/6000 | ch income household automatic 12000/12000",
            harness.All(Couple(Employee(100000), buyIn with { NetWage = Answer.Of(60000m) })));

        // Ist der Einkauf offen und könnte er das Ergebnis ändern, bleibt die Antwort offen (Task 002/4.5).
        Assert.Equal(
            "be income household needs_check 6000/- [person.pension_buy_in] | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), Employee(10000) with { PensionBuyIn = Answer<bool>.Unknown })));
        Assert.Equal(
            "be income household needs_check 6000/- [person.pension_buy_in] | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000) with { PensionBuyIn = Answer<bool>.Unknown }, Employee(10000))));
        Assert.Equal(
            "be income household needs_check 6000/- {bitte_pruefen_einkauf_kanton} | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000) with { PensionBuyIn = Answer<bool>.Unknown }, buyIn with { PensionBuyInAmount = Answer<decimal>.NotAsked })));

        // Wie bei «Ja» ohne Betrag kann ein offener Einkauf auch das grössere Einkommen unter den Abzug senken.
        Assert.Equal(
            "be income household needs_check 6000/- [person.pension_buy_in] | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), Employee(60000) with { PensionBuyIn = Answer<bool>.Unknown })));
        Assert.Equal(
            "be income household needs_check 6000/- {bitte_pruefen_einkauf_kanton} | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), Employee(60000) with { PensionBuyIn = Answer.Of(true) })));
        Assert.Equal(
            "be income household automatic 6000/6000 | ch income household automatic 12000/12000",
            harness.All(Couple(Employee(100000), Employee(60000) with { PensionBuyIn = Answer.Of(false) })));
    }

    /// <summary>
    /// Sind Kosten ohne Höchstbetrag offen, z. B. Beiträge an die 2. Säule ohne Betrag, ist das massgebende Erwerbseinkommen
    /// nach unten offen. Ein Einkauf kann den Abzug beim Kanton trotzdem ändern (Plan 002, Entscheidungsprotokoll vom
    /// 2026-12-21, Task 002/4.5).
    /// </summary>
    [Fact]
    public void A_buy_in_counts_even_if_the_income_is_open()
    {
        const string Method = "be income household automatic 6000/- | ch income household automatic 12000/-";
        var open = Employee(60000) with { PensionContributions = Answer.Of(true) };

        Assert.Equal(
            "be income household needs_check 6000/- [person.pension_buy_in] | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), open with { PensionBuyIn = Answer<bool>.Unknown })));
        Assert.Equal(
            "be income household needs_check 6000/- [person.pension_buy_in] | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000) with { PensionBuyIn = Answer<bool>.Unknown }, open)));
        Assert.Equal(
            "be income household needs_check 6000/- {bitte_pruefen_einkauf_kanton} | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), open with { PensionBuyIn = Answer.Of(true) })));
        Assert.Equal(
            "be income household needs_check 6000/- {bitte_pruefen_einkauf_kanton} | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), open with { PensionBuyIn = Answer.Of(true), PensionBuyInAmount = Answer.Of(5000m) })));
        Assert.Equal(
            "be income household needs_check 6000/- [person.pension_buy_in] | ch income household automatic 12000/-",
            harness.All(Couple(Employee(100000), Employee(60000) with
            {
                PensionContributions = Answer<bool>.Unknown,
                PensionBuyIn = Answer<bool>.Unknown,
            })));

        // Ohne Einkauf bleibt es beim Berechnungsweg.
        Assert.Equal(Method, harness.All(Couple(Employee(100000), open with { PensionBuyIn = Answer.Of(false) })));
        Assert.Equal(Method, harness.All(Couple(Employee(100000), open)));
    }

    /// <summary>
    /// Kann der Einkauf das massgebende Erwerbseinkommen nicht unter den Abzug senken, ändert er nichts, auch wenn das
    /// Einkommen nur eingegrenzt ist: Der Abzug bleibt beim Höchstbetrag.
    /// </summary>
    [Fact]
    public void A_small_buy_in_of_a_large_income_does_not_matter()
    {
        var open = Employee(60000) with
        {
            PensionContributions = Answer.Of(true),
            PensionContributionsAmount = Answer.Of(1000m),
            PensionBuyIn = Answer.Of(true),
            PensionBuyInAmount = Answer.Of(5000m),
        };

        Assert.Equal(
            "be income household automatic 6000/6000 | ch income household automatic 12000/12000",
            harness.All(Couple(Employee(100000), open)));
    }

    [Fact]
    public void Each_line_names_only_its_own_parameters()
    {
        var lines = harness.Evaluate(Couple(Employee(100000), Employee(60000))).Lines;

        Assert.Equal(
            ["be:zweiverdienerabzug.prozent be:zweiverdienerabzug.max", "ch:zweiverdienerabzug.prozent ch:zweiverdienerabzug.min ch:zweiverdienerabzug.max"],
            [.. lines.Select(line => string.Join(" ", line.UsedParameters))]);
    }

    private static PersonAnswers Employee(decimal wage) => new()
    {
        Employment = Answer.Of(Employment.EmployedMain),
        NetWage = Answer.Of(wage),
    };

    private static PersonAnswers SelfEmployed(decimal income) => new()
    {
        Employment = Answer.Of(Employment.SelfEmployedMain),
        SelfEmploymentIncome = Answer.Of(income),
    };

    private static TaxpayerProfile Couple(PersonAnswers first, PersonAnswers second) => RuleHarness.Couple(first, second);

    private string Line(TaxpayerProfile profile, JurisdictionId jurisdiction)
    {
        var line = harness.Line(profile, jurisdiction, Scope.Household);
        return $"{line.Jurisdiction} income household {RuleHarness.Describe(line)}";
    }

    private string Calculation(TaxpayerProfile profile, JurisdictionId jurisdiction) =>
        RuleHarness.Calculation(harness.Line(profile, jurisdiction, Scope.Household));
}
