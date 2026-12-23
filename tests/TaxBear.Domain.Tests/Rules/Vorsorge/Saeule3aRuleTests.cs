using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Vorsorge;

/// <summary>
/// Beiträge an die Säule 3a mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): mit Pensionskasse höchstens 5000
/// beim Kanton und 5500 beim Bund; ohne Pensionskasse 10 bzw. 15 Prozent des Erwerbseinkommens, höchstens 25000 bzw.
/// 26000; Frist nach dem Referenzalter 3 bzw. 4 Jahre; Steuerjahr 2026.
/// </summary>
public sealed class Saeule3aRuleTests
{
    /// <summary>Angestellt mit Pensionskasse, Beiträge 3000.</summary>
    private static readonly PersonAnswers Member = new()
    {
        Employment = Answer.Of(Employment.EmployedMain),
        PensionFund = Answer.Of(PensionFund.Member),
        Pillar3a = Answer.Of(true),
        Pillar3aAmount = Answer.Of(3000m),
    };

    /// <summary>Selbständig ohne Pensionskasse, Einkommen 100000, Beiträge 12000.</summary>
    private static readonly PersonAnswers SelfEmployed = new()
    {
        Employment = Answer.Of(Employment.SelfEmployedMain),
        SelfEmploymentIncome = Answer.Of(100000m),
        PensionFund = Answer.Of(PensionFund.None),
        Pillar3a = Answer.Of(true),
        Pillar3aAmount = Answer.Of(12000m),
    };

    /// <summary>Wie <see cref="SelfEmployed"/>, aber mit Rente der Pensionskasse.</summary>
    private static readonly PersonAnswers Pensioner = SelfEmployed with { PensionFund = Answer.Of(PensionFund.Pensioner) };

    private readonly RuleHarness harness = new("saeule-3a");

    [Fact]
    public void With_pension_fund_the_small_maximum_applies()
    {
        Assert.Equal("be likely 5000/3000 | ch likely 5500/3000", harness.Both(Member));
        Assert.Equal("be likely 5000/5000 | ch likely 5500/5500", harness.Both(Member with { Pillar3aAmount = Answer.Of(8000m) }));
        Assert.Equal("be likely 5000/- | ch likely 5500/-", harness.Both(Member with { Pillar3aAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("be likely 5000/- | ch likely 5500/-", harness.Both(Member with { Pillar3aAmount = Answer<decimal>.Unknown }));
        Assert.Equal("mit_pk: hoechstbetrag=5000", RuleHarness.Calculation(harness.Line(Member, JurisdictionId.Be)));
    }

    [Fact]
    public void Without_pension_fund_a_percentage_of_the_self_employment_income()
    {
        Assert.Equal("be likely 10000/10000 | ch likely 15000/12000", harness.Both(SelfEmployed));
        Assert.Equal(
            "ohne_pk: prozent=10 einkommen=100000 maximum=25000 hoechstbetrag=10000",
            RuleHarness.Calculation(harness.Line(SelfEmployed, JurisdictionId.Be)));
        Assert.Equal("be likely 25000/12000 | ch likely 26000/12000", harness.Both(SelfEmployed with { SelfEmploymentIncome = Answer.Of(300000m) }));
        Assert.Equal("be likely 10000/10000 | ch likely 15000/12000", harness.Both(SelfEmployed with { Employment = Answer.Of(Employment.SelfEmployedSide) }));

        // Kein Einkommen ist kein Verlust: Der Höchstbetrag ist 0.
        Assert.Equal("be likely 0/0 | ch likely 0/0", harness.Both(SelfEmployed with { SelfEmploymentIncome = Answer.Of(0m) }));
    }

    /// <summary>
    /// Mit Lohn zählt der Bruttolohn nach Abzug der Beiträge an AHV, IV, EO und ALV, den TaxBear nicht kennt; ebenso offen ist
    /// das Erwerbseinkommen mit einem Erwerbsersatzeinkommen oder ohne Angabe des Einkommens.
    /// </summary>
    [Fact]
    public void Without_pension_fund_and_without_a_known_income_only_the_method_is_shown()
    {
        const string Expected = "be likely -/- | ch likely -/-";
        Assert.Equal(Expected, harness.Both(SelfEmployed with { Employment = Answer.Of(Employment.SelfEmployedMain | Employment.EmployedSide) }));
        Assert.Equal(Expected, harness.Both(SelfEmployed with { Employment = Answer.Of(Employment.EmployedMain), SelfEmploymentIncome = Answer<decimal>.NotAsked }));
        Assert.Equal(Expected, harness.Both(SelfEmployed with { ReplacementIncome = Answer.Of(true) }));
        Assert.Equal(Expected, harness.Both(SelfEmployed with { ReplacementIncome = Answer<bool>.Unknown }));
        Assert.Equal(Expected, harness.Both(SelfEmployed with { SelfEmploymentIncome = Answer<decimal>.NotAsked }));
        Assert.Equal(
            "ohne_pk_berechnungsweise: prozent=10 maximum=25000",
            RuleHarness.Calculation(harness.Line(SelfEmployed with { Employment = Answer.Of(Employment.EmployedMain) }, JurisdictionId.Be)));
    }

    /// <summary>Ob das Einkommen ein Verlust ist, entscheidet über den Abzug: «weiss nicht» ergibt «Bitte prüfen».</summary>
    [Fact]
    public void Unknown_self_employment_income_is_open()
    {
        Assert.Equal(
            "be needs_check -/- [person.self_employment_income] | ch needs_check -/- [person.self_employment_income]",
            harness.Both(SelfEmployed with { SelfEmploymentIncome = Answer<decimal>.Unknown }));
        Assert.Equal(
            "be needs_check 5000/- [person.self_employment_income] | ch needs_check 5500/- [person.self_employment_income]",
            harness.Both(SelfEmployed with { SelfEmploymentIncome = Answer<decimal>.Unknown, PensionFund = Answer.Of(PensionFund.Member) }));
    }

    /// <summary>Pensionskasse und Wechsel bestimmen nur den Betrag: ohne Antwort oder bei einem Wechsel die Berechnungsweise.</summary>
    [Fact]
    public void Pension_fund_unknown_or_changing_shows_both_maximums()
    {
        const string Expected = "be likely -/- | ch likely -/-";
        Assert.Equal(Expected, harness.Both(Member with { PensionFund = Answer<PensionFund>.NotAsked }));
        Assert.Equal(Expected, harness.Both(Member with { PensionFund = Answer<PensionFund>.Unknown }));
        Assert.Equal(Expected, harness.Both(Member with { PensionFundChange = Answer.Of(true) }));
        Assert.Equal(Expected, harness.Both(SelfEmployed with { PensionFundChange = Answer<bool>.Unknown }));
        Assert.Equal("be likely 5000/3000 | ch likely 5500/3000", harness.Both(Member with { PensionFundChange = Answer.Of(false) }));
        Assert.Equal(
            "berechnungsweise: max_mit_pk=5000 prozent=10 max_ohne_pk=25000",
            RuleHarness.Calculation(harness.Line(Member with { PensionFund = Answer<PensionFund>.Unknown }, JurisdictionId.Be)));
    }

    [Fact]
    public void Pension_after_the_reference_age_uses_the_percentage()
    {
        var retired = Pensioner with { ReferenceAgeYear = Answer.Of(2024) };

        Assert.Equal("be likely 10000/10000 | ch likely 15000/12000", harness.Both(retired));
        Assert.Equal(
            "rente_pk: prozent=15 einkommen=100000 maximum=26000 hoechstbetrag=15000",
            RuleHarness.Calculation(harness.Line(retired, JurisdictionId.Ch)));
        Assert.Equal(
            "rente_pk_berechnungsweise: prozent=10 maximum=25000",
            RuleHarness.Calculation(harness.Line(retired with { Employment = Answer.Of(Employment.EmployedSide) }, JurisdictionId.Be)));
    }

    /// <summary>
    /// Vor dem Referenzalter und im Jahr, in dem die Person es erreicht: Kanton wie ohne Pensionskasse (TaxInfo «Säule 3a»,
    /// Ziffer 4.1); beim Bund sagen die Quellen nicht, welcher Höchstbetrag gilt.
    /// </summary>
    [Fact]
    public void Pension_before_the_reference_age_needs_a_check_at_the_federal_level()
    {
        const string Expected = "be likely 10000/10000 | ch needs_check -/- {bitte_pruefen_rente_vor_referenzalter}";
        Assert.Equal(Expected, harness.Both(Pensioner));
        Assert.Equal(Expected, harness.Both(Pensioner with { ReferenceAgeYear = Answer.Of(2030) }));
        Assert.Equal(Expected, harness.Both(Pensioner with { ReferenceAgeYear = Answer.Of(2026) }));
        Assert.Equal(
            "berechnungsweise: max_mit_pk=5500 prozent=15 max_ohne_pk=26000",
            RuleHarness.Calculation(harness.Line(Pensioner, JurisdictionId.Ch)));
        Assert.Equal(
            "be needs_check 10000/- [person.reference_age_year] | ch needs_check -/- [person.reference_age_year]",
            harness.Both(Pensioner with { ReferenceAgeYear = Answer<int>.Unknown }));
    }

    [Fact]
    public void Entitlement_needs_work_or_replacement_income()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Member with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Member with { Employment = Answer.Of(Employment.Retired) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Member with { Employment = Answer<Employment>.NotAsked }));
        Assert.Equal(
            "be likely 5000/3000 | ch likely 5500/3000",
            harness.Both(Member with { Employment = Answer.Of(Employment.NotEmployed), ReplacementIncome = Answer.Of(true) }));
        Assert.Equal(
            "be likely 5000/3000 | ch likely 5500/3000",
            harness.Both(Member with { Employment = Answer<Employment>.Unknown, ReplacementIncome = Answer.Of(true) }));
    }

    [Fact]
    public void Unknown_work_or_replacement_income_is_open()
    {
        Assert.Equal(
            "be needs_check 5000/- [person.employment] | ch needs_check 5500/- [person.employment]",
            harness.Both(Member with { Employment = Answer<Employment>.Unknown }));
        Assert.Equal(
            "be needs_check 5000/- [person.replacement_income] | ch needs_check 5500/- [person.replacement_income]",
            harness.Both(Member with { Employment = Answer.Of(Employment.NotEmployed), ReplacementIncome = Answer<bool>.Unknown }));
        Assert.Equal(
            "be needs_check 5000/- [person.employment, person.replacement_income] | ch needs_check 5500/- [person.employment, person.replacement_income]",
            harness.Both(Member with { Employment = Answer<Employment>.Unknown, ReplacementIncome = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Contributions_decide_whether_the_deduction_applies()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Member with { Pillar3a = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Member with { Pillar3a = Answer<bool>.NotAsked }));
        Assert.Equal(
            "be needs_check 5000/- [person.pillar_3a] | ch needs_check 5500/- [person.pillar_3a]",
            harness.Both(Member with { Pillar3a = Answer<bool>.Unknown, Pillar3aAmount = Answer<decimal>.NotAsked }));
    }

    /// <summary>Frist nach dem Referenzalter: 3 Jahre beim Kanton, 4 beim Bund; im letzten Jahr «Bitte prüfen».</summary>
    [Theory]
    [InlineData(2030, "be likely 5000/3000 | ch likely 5500/3000")]
    [InlineData(2026, "be likely 5000/3000 | ch likely 5500/3000")]
    [InlineData(2025, "be likely 5000/3000 | ch likely 5500/3000")]
    [InlineData(2023, "be needs_check 5000/- {bitte_pruefen_frist_referenzalter} | ch likely 5500/3000")]
    [InlineData(2022, "be not_applicable | ch needs_check 5500/- {bitte_pruefen_frist_referenzalter}")]
    [InlineData(2021, "be not_applicable | ch not_applicable")]
    public void Contributions_end_with_the_deadline_after_the_reference_age(int referenceAgeYear, string expected)
    {
        Assert.Equal(expected, harness.Both(Member with { ReferenceAgeYear = Answer.Of(referenceAgeYear) }));
    }

    [Fact]
    public void After_the_reference_age_only_work_counts()
    {
        var replacementOnly = Member with { Employment = Answer.Of(Employment.Retired), ReplacementIncome = Answer.Of(true) };

        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(replacementOnly with { ReferenceAgeYear = Answer.Of(2025) }));
        Assert.Equal("be likely 5000/3000 | ch likely 5500/3000", harness.Both(replacementOnly with { ReferenceAgeYear = Answer.Of(2026) }));
        Assert.Equal(
            "be needs_check 5000/- [person.reference_age_year] | ch needs_check 5500/- [person.reference_age_year]",
            harness.Both(Member with { ReferenceAgeYear = Answer<int>.Unknown }));
    }

    /// <summary>Ohne Wert für die Frist gilt sie nach dem Referenzalter als abgelaufen.</summary>
    [Fact]
    public void Missing_deadline_ends_contributions_after_the_reference_age()
    {
        var withoutDeadline = new RuleHarness("saeule-3a", new Dictionary<string, decimal?> { ["be:saeule3a.jahre_nach_referenzalter"] = null });

        Assert.Equal("be not_applicable | ch likely 5500/3000", withoutDeadline.Both(Member with { ReferenceAgeYear = Answer.Of(2025) }));
        Assert.Equal("be likely 5000/3000 | ch likely 5500/3000", withoutDeadline.Both(Member with { ReferenceAgeYear = Answer.Of(2026) }));
    }

    [Fact]
    public void Loss_without_other_income_excludes_the_deduction()
    {
        var loss = SelfEmployed with { SelfEmploymentIncome = Answer.Of(-5000m) };

        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(loss));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(loss with { PensionFund = Answer.Of(PensionFund.Member) }));
    }

    /// <summary>Nur ein Verlust aus der ganzen Erwerbstätigkeit schliesst den Abzug aus.</summary>
    [Fact]
    public void Loss_with_other_income_needs_a_check()
    {
        var loss = SelfEmployed with { SelfEmploymentIncome = Answer.Of(-5000m) };
        var withWage = loss with { Employment = Answer.Of(Employment.SelfEmployedMain | Employment.EmployedSide) };

        Assert.Equal("be needs_check -/- {bitte_pruefen_verlust} | ch needs_check -/- {bitte_pruefen_verlust}", harness.Both(withWage));
        Assert.Equal(
            "be needs_check 5000/- {bitte_pruefen_verlust} | ch needs_check 5500/- {bitte_pruefen_verlust}",
            harness.Both(withWage with { PensionFund = Answer.Of(PensionFund.Member) }));
        Assert.Equal(
            "be needs_check -/- {bitte_pruefen_verlust} | ch needs_check -/- {bitte_pruefen_verlust}",
            harness.Both(loss with { ReplacementIncome = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check -/- [person.replacement_income] {bitte_pruefen_verlust} | ch needs_check -/- [person.replacement_income] {bitte_pruefen_verlust}",
            harness.Both(loss with { ReplacementIncome = Answer<bool>.Unknown }));
    }

    /// <summary>Die Bedingung nennt nur das KS 18a; beim Kanton ist sie einseitig gekennzeichnet.</summary>
    [Fact]
    public void Spouse_business_without_wage_needs_a_check_at_the_federal_level()
    {
        var helper = Member with { SpouseBusiness = Answer.Of(true) };

        Assert.Equal("be likely 5000/3000 | ch needs_check 5500/- {bitte_pruefen_mitarbeit_ehegatte}", harness.Both(helper));
        Assert.Equal(
            "be likely 5000/3000 | ch needs_check 5500/- {bitte_pruefen_mitarbeit_ehegatte}",
            harness.Both(helper with { SpouseBusinessWage = Answer.Of(false) }));
        Assert.Equal("be likely 5000/3000 | ch likely 5500/3000", harness.Both(helper with { SpouseBusinessWage = Answer.Of(true) }));
        Assert.Equal(
            "be likely 5000/3000 | ch needs_check 5500/- [person.spouse_business_wage]",
            harness.Both(helper with { SpouseBusinessWage = Answer<bool>.Unknown }));
        Assert.Equal(
            "be likely 5000/3000 | ch needs_check 5500/- [person.spouse_business]",
            harness.Both(Member with { SpouseBusiness = Answer<bool>.Unknown }));
    }

    /// <summary>Jede Person hat ihren eigenen Abzug (BVV 3 Art. 7 Abs. 2).</summary>
    [Fact]
    public void Each_spouse_gets_an_own_line()
    {
        var couple = RuleHarness.Couple(Member, SelfEmployed);

        Assert.Equal("be likely 5000/3000 | ch likely 5500/3000", harness.Both(couple, person: 1));
        Assert.Equal("be likely 10000/10000 | ch likely 15000/12000", harness.Both(couple, person: 2));
    }

    [Fact]
    public void Lines_name_the_parameters_they_use()
    {
        Assert.Equal(["be:saeule3a.max_mit_pk"], [.. harness.Line(Member, JurisdictionId.Be).UsedParameters.Select(reference => reference.ToString())]);
        Assert.Equal(
            ["ch:saeule3a.jahre_nach_referenzalter", "ch:saeule3a.prozent_ohne_pk", "ch:saeule3a.max_ohne_pk"],
            [.. harness.Line(SelfEmployed with { ReferenceAgeYear = Answer.Of(2025) }, JurisdictionId.Ch).UsedParameters.Select(reference => reference.ToString())]);
    }

    /// <summary>
    /// Tipp «einzahlen»: Die Person ist im Steuerjahr sicher zu Beiträgen berechtigt und hat keine geleistet; «nicht gefragt»
    /// zählt wie «Nein», weil ein Thema ohne Häkchen «Nein» bedeutet (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
    /// </summary>
    [Fact]
    public void Tip_to_pay_in_without_contributions()
    {
        const string Tip = "person:1 einzahlen";
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };

        Assert.Equal(Tip, harness.Tips(none));
        Assert.Equal(Tip, harness.Tips(none with { Pillar3a = Answer<bool>.NotAsked }));
        Assert.Equal(string.Empty, harness.Tips(Member));
        Assert.Equal(string.Empty, harness.Tips(Member with { Pillar3aAmount = Answer<decimal>.NotAsked }));
        Assert.Equal(string.Empty, harness.Tips(none with { Pillar3a = Answer<bool>.Unknown }));

        // Die Zeile bleibt «trifft nicht zu».
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(none));
    }

    /// <summary>Für den Tipp genügt die Berechtigung; offene Angaben zum Höchstbetrag stören nicht.</summary>
    [Fact]
    public void Tip_to_pay_in_needs_only_the_entitlement()
    {
        const string Tip = "person:1 einzahlen";
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };
        var noneSelfEmployed = SelfEmployed with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };

        Assert.Equal(Tip, harness.Tips(none with { PensionFund = Answer<PensionFund>.Unknown }));
        Assert.Equal(Tip, harness.Tips(none with { PensionFundChange = Answer.Of(true) }));
        Assert.Equal(Tip, harness.Tips(noneSelfEmployed));
        Assert.Equal(Tip, harness.Tips(noneSelfEmployed with { Employment = Answer.Of(Employment.EmployedMain), SelfEmploymentIncome = Answer<decimal>.NotAsked }));
        Assert.Equal(Tip, harness.Tips(none with { Employment = Answer.Of(Employment.NotEmployed), ReplacementIncome = Answer.Of(true) }));
        Assert.Equal(Tip, harness.Tips(none with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(true) }));

        // Rente der Pensionskasse vor dem Referenzalter: Offen ist beim Bund nur der Höchstbetrag.
        Assert.Equal(Tip, harness.Tips(noneSelfEmployed with { PensionFund = Answer.Of(PensionFund.Pensioner) }));
    }

    /// <summary>Kein Tipp, wenn die Berechtigung fehlt oder offen ist, bei einer Steuerhoheit genügt.</summary>
    [Fact]
    public void No_tip_to_pay_in_without_a_sure_entitlement()
    {
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };
        var noneSelfEmployed = SelfEmployed with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };

        Assert.Equal(string.Empty, harness.Tips(none with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal(string.Empty, harness.Tips(none with { Employment = Answer.Of(Employment.Retired) }));
        Assert.Equal(string.Empty, harness.Tips(none with { Employment = Answer<Employment>.NotAsked }));
        Assert.Equal(string.Empty, harness.Tips(none with { Employment = Answer<Employment>.Unknown }));
        Assert.Equal(string.Empty, harness.Tips(none with { Employment = Answer.Of(Employment.NotEmployed), ReplacementIncome = Answer<bool>.Unknown }));
        Assert.Equal(string.Empty, harness.Tips(noneSelfEmployed with { SelfEmploymentIncome = Answer<decimal>.Unknown }));
        Assert.Equal(string.Empty, harness.Tips(noneSelfEmployed with { SelfEmploymentIncome = Answer.Of(-5000m) }));
        Assert.Equal(
            string.Empty,
            harness.Tips(noneSelfEmployed with { SelfEmploymentIncome = Answer.Of(-5000m), Employment = Answer.Of(Employment.SelfEmployedMain | Employment.EmployedSide) }));

        // Mitarbeit im Geschäft des Ehegatten ohne Lohn: «Bitte prüfen» nur beim Bund.
        Assert.Equal(string.Empty, harness.Tips(none with { SpouseBusiness = Answer.Of(true) }));
        Assert.Equal(string.Empty, harness.Tips(none with { SpouseBusiness = Answer<bool>.Unknown }));
    }

    /// <summary>Nach dem Jahr, in dem die Person das Referenzalter erreicht, kein Tipp; im Jahr selbst schon.</summary>
    [Theory]
    [InlineData(2030, "person:1 einzahlen")]
    [InlineData(2026, "person:1 einzahlen")]
    [InlineData(2025, "")]
    [InlineData(2023, "")]
    [InlineData(2021, "")]
    public void Tip_to_pay_in_ends_with_the_reference_age(int referenceAgeYear, string expected)
    {
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };

        Assert.Equal(expected, harness.Tips(none with { ReferenceAgeYear = Answer.Of(referenceAgeYear) }));
        Assert.Equal(string.Empty, harness.Tips(none with { ReferenceAgeYear = Answer<int>.Unknown }));
    }

    [Fact]
    public void Each_spouse_gets_an_own_tip()
    {
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };

        Assert.Equal("person:1 einzahlen, person:2 einzahlen", harness.Tips(RuleHarness.Couple(none, none)));
        Assert.Equal("person:2 einzahlen", harness.Tips(RuleHarness.Couple(Member, none)));
        Assert.Equal("person:1 einzahlen", harness.Tips(RuleHarness.Couple(none, none with { Employment = Answer.Of(Employment.NotEmployed) })));
    }

    /// <summary>Gibt es den Abzug nur bei einer Steuerhoheit, entscheidet sie allein; fehlt er im Katalog, gibt es keinen Tipp.</summary>
    [Fact]
    public void Tip_follows_the_jurisdictions_of_the_deduction()
    {
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked, SpouseBusiness = Answer.Of(true) };
        var cantonOnly = new RuleHarness("saeule-3a", deduction: entry => entry with
        {
            Jurisdictions = entry.Jurisdictions.Where(pair => pair.Key == "be").ToDictionary(pair => pair.Key, pair => pair.Value),
        });

        Assert.Equal(string.Empty, harness.Tips(none));
        Assert.Equal("person:1 einzahlen", cantonOnly.Tips(none));
        Assert.Equal(string.Empty, new RuleHarness("saeule-3a", deduction: _ => null).Tips(none));
    }

    /// <summary>Nennt ein Katalog den Abzug ohne Steuerhoheit, gibt es ihn nirgends und auch keinen Tipp, ohne Fehler.</summary>
    [Fact]
    public void No_tip_for_a_deduction_without_jurisdictions()
    {
        var none = Member with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked };
        var nowhere = new RuleHarness("saeule-3a", deduction: entry => entry with { Jurisdictions = entry.Jurisdictions.Where(_ => false).ToDictionary(pair => pair.Key, pair => pair.Value) });

        var couple = RuleHarness.Couple(none, none);
        Assert.Equal(string.Empty, nowhere.Tips(couple));
        Assert.Equal("be income household not_offered | ch income household not_offered", nowhere.All(couple));
    }

    /// <summary>
    /// Ohne Pensionskasse und mit einem Lohn kennt TaxBear das massgebende Einkommen nicht (KS 18a, Ziffer 5.5) und sagt das;
    /// der Status bleibt (Task 6.4d). Nur selbständig fehlt höchstens das Einkommen.
    /// </summary>
    [Fact]
    public void With_a_wage_and_without_a_pension_fund_the_line_says_why_it_has_no_limit()
    {
        var person = new PersonAnswers
        {
            Employment = Answer.Of(Employment.SelfEmployedMain | Employment.EmployedSide),
            PensionFund = Answer.Of(PensionFund.None),
            Pillar3a = Answer.Of(true),
            Pillar3aAmount = Answer.Of(7000m),
            SelfEmploymentIncome = Answer.Of(62000m),
            ReplacementIncome = Answer.Of(false),
        };

        Assert.All(new[] { JurisdictionId.Be, JurisdictionId.Ch }, jurisdiction =>
        {
            var line = harness.Line(person, jurisdiction);
            Assert.Equal((Applicability.Likely, null, null), (line.Status, line.Limit, line.Deductible));
            Assert.Equal([new MessageRef("hinweis_lohn_ohne_pensionskasse")], line.Notes);
            Assert.Empty(line.Pending!.Missing);

            var alone = harness.Line(person with { Employment = Answer.Of(Employment.SelfEmployedMain) }, jurisdiction);
            Assert.NotNull(alone.Deductible);
            Assert.Empty(alone.Notes);
            Assert.Null(alone.Pending);

            var open = harness.Line(person with { Employment = Answer.Of(Employment.SelfEmployedMain), SelfEmploymentIncome = Answer<decimal>.NotAsked }, jurisdiction);
            Assert.Empty(open.Notes);
            Assert.Equal([new OpenAnswer("person.self_employment_income", Scope.Person(1))], open.Pending!.Missing);
        });
    }
}
