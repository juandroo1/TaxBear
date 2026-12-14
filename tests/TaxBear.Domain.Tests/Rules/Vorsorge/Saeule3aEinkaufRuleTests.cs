using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Vorsorge;

/// <summary>
/// Einkauf in die Säule 3a mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): kleiner Höchstbetrag 5000 beim
/// Kanton und 5500 beim Bund; erstes Lückenjahr 2024 bzw. 2025; Werte der Säule 3a wie in <see cref="Saeule3aRuleTests"/>;
/// Steuerjahr 2026.
/// </summary>
public sealed class Saeule3aEinkaufRuleTests
{
    private const string GapTip = "person:1 luecke_ausgleichen";

    /// <summary>Angestellt mit Pensionskasse, voller ordentlicher Beitrag von 5500, Einkauf 2000.</summary>
    private static readonly PersonAnswers Buyer = new()
    {
        Employment = Answer.Of(Employment.EmployedMain),
        PensionFund = Answer.Of(PensionFund.Member),
        Pillar3a = Answer.Of(true),
        Pillar3aAmount = Answer.Of(5500m),
        Pillar3aBuyIn = Answer.Of(true),
        Pillar3aBuyInAmount = Answer.Of(2000m),
    };

    /// <summary>Wie <see cref="Buyer"/>, aber ohne Beiträge an die Säule 3a und ohne Einkauf.</summary>
    private static readonly PersonAnswers None = Buyer with
    {
        Pillar3a = Answer.Of(false),
        Pillar3aAmount = Answer<decimal>.NotAsked,
        Pillar3aBuyIn = Answer<bool>.NotAsked,
        Pillar3aBuyInAmount = Answer<decimal>.NotAsked,
    };

    /// <summary>Wie <see cref="Buyer"/>, aber Beiträge von 3000 und ohne Einkauf.</summary>
    private static readonly PersonAnswers Partial = Buyer with
    {
        Pillar3aAmount = Answer.Of(3000m),
        Pillar3aBuyIn = Answer.Of(false),
        Pillar3aBuyInAmount = Answer<decimal>.NotAsked,
    };

    private readonly RuleHarness harness = new("saeule-3a-einkauf");

    [Fact]
    public void Buy_in_counts_up_to_the_small_maximum()
    {
        Assert.Equal("be likely 5000/2000 | ch likely 5500/2000", harness.Both(Buyer));
        Assert.Equal("be likely 5000/5000 | ch likely 5500/5500", harness.Both(Buyer with { Pillar3aBuyInAmount = Answer.Of(9000m) }));
        Assert.Equal("be likely 5000/- | ch likely 5500/-", harness.Both(Buyer with { Pillar3aBuyInAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("hoechstbetrag: hoechstbetrag=5000", RuleHarness.Calculation(harness.Line(Buyer, JurisdictionId.Be)));
    }

    /// <summary>Auch ohne Pensionskasse höchstens der kleine Höchstbetrag (BVV 3 Art. 7a Abs. 2).</summary>
    [Fact]
    public void Without_pension_fund_the_small_maximum_applies_too()
    {
        var selfEmployed = Buyer with
        {
            Employment = Answer.Of(Employment.SelfEmployedMain),
            SelfEmploymentIncome = Answer.Of(100000m),
            PensionFund = Answer.Of(PensionFund.None),
            Pillar3aAmount = Answer.Of(15000m),
            Pillar3aBuyInAmount = Answer.Of(9000m),
        };

        Assert.Equal("be likely 5000/5000 | ch likely 5500/5500", harness.Both(selfEmployed));

        // Der ordentliche Beitrag ohne Pensionskasse ist 10000 beim Kanton und 15000 beim Bund.
        Assert.Equal("be likely 5000/5000 | ch not_applicable", harness.Both(selfEmployed with { Pillar3aAmount = Answer.Of(12000m) }));
    }

    /// <summary>Der ordentliche Beitrag muss voll einbezahlt sein (BVV 3 Art. 7a Abs. 1 Bst. c).</summary>
    [Fact]
    public void Regular_contribution_must_be_paid_in_full()
    {
        Assert.Equal("be likely 5000/2000 | ch not_applicable", harness.Both(Buyer with { Pillar3aAmount = Answer.Of(5200m) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Pillar3aAmount = Answer.Of(1000m) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Pillar3a = Answer.Of(false), Pillar3aAmount = Answer<decimal>.NotAsked }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Pillar3a = Answer<bool>.NotAsked, Pillar3aAmount = Answer<decimal>.NotAsked }));
    }

    /// <summary>Fehlt der Beitrag oder der Höchstbetrag der Säule 3a, steht die Bedingung auf der Karte; «weiss nicht» ergibt «Bitte prüfen».</summary>
    [Fact]
    public void Regular_contribution_without_amount_or_limit()
    {
        Assert.Equal("be likely 5000/2000 | ch likely 5500/2000", harness.Both(Buyer with { Pillar3aAmount = Answer<decimal>.NotAsked }));
        Assert.Equal(
            "be likely 5000/2000 | ch likely 5500/2000",
            harness.Both(Buyer with { PensionFund = Answer.Of(PensionFund.None), Pillar3aAmount = Answer.Of(1000m) }));
        Assert.Equal(
            "be needs_check 5000/- [person.pillar_3a_amount] | ch needs_check 5500/- [person.pillar_3a_amount]",
            harness.Both(Buyer with { Pillar3aAmount = Answer<decimal>.Unknown }));
        Assert.Equal(
            "be needs_check 5000/- [person.pillar_3a] | ch needs_check 5500/- [person.pillar_3a]",
            harness.Both(Buyer with { Pillar3a = Answer<bool>.Unknown, Pillar3aAmount = Answer<decimal>.NotAsked }));
    }

    [Fact]
    public void Buy_in_answer_decides_whether_the_deduction_applies()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Pillar3aBuyIn = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Pillar3aBuyIn = Answer<bool>.NotAsked }));
        Assert.Equal(
            "be needs_check 5000/- [person.pillar_3a_buy_in] | ch needs_check 5500/- [person.pillar_3a_buy_in]",
            harness.Both(Buyer with { Pillar3aBuyIn = Answer<bool>.Unknown, Pillar3aBuyInAmount = Answer<decimal>.NotAsked }));
    }

    /// <summary>Ohne Berechtigung zu Beiträgen an die Säule 3a im Steuerjahr gibt es keinen Einkauf.</summary>
    [Fact]
    public void Entitlement_follows_the_pillar_3a()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { ReferenceAgeYear = Answer.Of(2021) }));
        Assert.Equal(
            "be needs_check 5000/- [person.employment] | ch needs_check 5500/- [person.employment]",
            harness.Both(Buyer with { Employment = Answer<Employment>.Unknown }));
    }

    /// <summary>
    /// Texte zur Berechtigung bei der Säule 3a ergeben beim Einkauf <c>bitte_pruefen_berechtigung</c>; die Rente der
    /// Pensionskasse vor dem Referenzalter betrifft nur den Höchstbetrag der Säule 3a.
    /// </summary>
    [Fact]
    public void Checks_of_the_entitlement_carry_over()
    {
        Assert.Equal(
            "be needs_check 5000/- {bitte_pruefen_berechtigung} | ch likely 5500/2000",
            harness.Both(Buyer with { ReferenceAgeYear = Answer.Of(2023) }));
        Assert.Equal(
            "be likely 5000/2000 | ch needs_check 5500/- {bitte_pruefen_berechtigung}",
            harness.Both(Buyer with { SpouseBusiness = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check 5000/- {bitte_pruefen_berechtigung} | ch needs_check 5500/- {bitte_pruefen_berechtigung}",
            harness.Both(Buyer with { Employment = Answer.Of(Employment.EmployedMain | Employment.SelfEmployedSide), SelfEmploymentIncome = Answer.Of(-3000m) }));

        var pensioner = Buyer with
        {
            Employment = Answer.Of(Employment.SelfEmployedMain),
            SelfEmploymentIncome = Answer.Of(100000m),
            PensionFund = Answer.Of(PensionFund.Pensioner),
            Pillar3aAmount = Answer.Of(15000m),
        };
        Assert.Equal("be likely 5000/2000 | ch likely 5500/2000", harness.Both(pensioner));
    }

    /// <summary>Eine Lücke gibt es frühestens im Vorjahr, und nicht vor dem ersten Lückenjahr; ohne Wert des Parameters keine.</summary>
    [Fact]
    public void Gap_years_start_with_the_first_gap_year()
    {
        var later = new RuleHarness("saeule-3a-einkauf", new Dictionary<string, decimal?> { ["be:saeule3a_einkauf.erstes_luecken_jahr"] = 2026 });
        Assert.Equal("be not_applicable | ch likely 5500/2000", later.Both(Buyer));

        var missing = new RuleHarness("saeule-3a-einkauf", new Dictionary<string, decimal?> { ["ch:saeule3a_einkauf.erstes_luecken_jahr"] = null });
        Assert.Equal("be likely 5000/2000 | ch not_applicable", missing.Both(Buyer));
    }

    [Fact]
    public void Lines_name_the_parameters_they_use()
    {
        Assert.Equal(
            ["be:saeule3a_einkauf.erstes_luecken_jahr", "be:saeule3a.max_mit_pk"],
            [.. harness.Line(Buyer, JurisdictionId.Be).UsedParameters.Select(reference => reference.ToString())]);
    }

    /// <summary>
    /// Tipp «luecke_ausgleichen»: Die Person ist im Steuerjahr sicher berechtigt und hat weniger als den vollen Beitrag
    /// einbezahlt, bei jeder Steuerhoheit des Abzugs (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
    /// </summary>
    [Fact]
    public void Tip_to_close_a_gap_below_the_full_contribution()
    {
        Assert.Equal(GapTip, harness.Tips(None));
        Assert.Equal(GapTip, harness.Tips(None with { Pillar3a = Answer<bool>.NotAsked }));
        Assert.Equal(GapTip, harness.Tips(Partial));
        Assert.Equal(GapTip, harness.Tips(Partial with { Pillar3aAmount = Answer.Of(4999.95m) }));

        // Voll einbezahlt bei einer Steuerhoheit: kein Tipp (5000 beim Kanton, 5500 beim Bund).
        Assert.Equal(string.Empty, harness.Tips(Partial with { Pillar3aAmount = Answer.Of(5000m) }));
        Assert.Equal(string.Empty, harness.Tips(Partial with { Pillar3aAmount = Answer.Of(8000m) }));
        Assert.Equal(string.Empty, harness.Tips(Buyer));

        // Einkauf im Steuerjahr ohne vollen ordentlichen Beitrag: Die Zeile trifft nicht zu, die Lücke des Steuerjahrs bleibt.
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Buyer with { Pillar3aAmount = Answer.Of(1000m) }));
        Assert.Equal(GapTip, harness.Tips(Buyer with { Pillar3aAmount = Answer.Of(1000m) }));
    }

    /// <summary>Mit Beiträgen braucht es den Betrag und einen bestimmten Höchstbetrag; sonst ist die Lücke offen.</summary>
    [Fact]
    public void No_tip_to_close_a_gap_when_amount_or_limit_is_open()
    {
        Assert.Equal(string.Empty, harness.Tips(Partial with { Pillar3aAmount = Answer<decimal>.NotAsked }));
        Assert.Equal(string.Empty, harness.Tips(Partial with { Pillar3aAmount = Answer<decimal>.Unknown }));
        Assert.Equal(string.Empty, harness.Tips(Partial with { Pillar3a = Answer<bool>.Unknown, Pillar3aAmount = Answer<decimal>.NotAsked }));
        Assert.Equal(string.Empty, harness.Tips(Partial with { PensionFund = Answer<PensionFund>.Unknown }));
        Assert.Equal(string.Empty, harness.Tips(Partial with { PensionFundChange = Answer.Of(true) }));

        // Ohne Pensionskasse und mit Lohn kennt TaxBear das Erwerbseinkommen nicht.
        Assert.Equal(string.Empty, harness.Tips(Partial with { PensionFund = Answer.Of(PensionFund.None) }));

        // Ohne Beiträge braucht es keinen Höchstbetrag.
        Assert.Equal(GapTip, harness.Tips(None with { PensionFund = Answer<PensionFund>.Unknown }));
    }

    /// <summary>Ohne Pensionskasse gilt der Prozentsatz des Erwerbseinkommens: 10000 beim Kanton, 15000 beim Bund.</summary>
    [Fact]
    public void Gap_without_pension_fund_follows_the_percentage()
    {
        var selfEmployed = Partial with
        {
            Employment = Answer.Of(Employment.SelfEmployedMain),
            SelfEmploymentIncome = Answer.Of(100000m),
            PensionFund = Answer.Of(PensionFund.None),
        };

        Assert.Equal(GapTip, harness.Tips(selfEmployed with { Pillar3aAmount = Answer.Of(9000m) }));
        Assert.Equal(string.Empty, harness.Tips(selfEmployed with { Pillar3aAmount = Answer.Of(12000m) }));
    }

    [Fact]
    public void No_tip_to_close_a_gap_without_a_sure_entitlement()
    {
        Assert.Equal(string.Empty, harness.Tips(None with { Employment = Answer.Of(Employment.NotEmployed) }));
        Assert.Equal(string.Empty, harness.Tips(None with { Employment = Answer<Employment>.Unknown }));
        Assert.Equal(string.Empty, harness.Tips(None with { SpouseBusiness = Answer.Of(true) }));
        Assert.Equal(
            string.Empty,
            harness.Tips(None with { Employment = Answer.Of(Employment.EmployedMain | Employment.SelfEmployedSide), SelfEmploymentIncome = Answer.Of(-3000m) }));
        Assert.Equal(string.Empty, harness.Tips(None with { ReferenceAgeYear = Answer.Of(2025) }));
        Assert.Equal(string.Empty, harness.Tips(None with { ReferenceAgeYear = Answer<int>.Unknown }));
        Assert.Equal(GapTip, harness.Tips(None with { ReferenceAgeYear = Answer.Of(2026) }));
    }

    /// <summary>Die Lücke des Steuerjahrs zählt ab dem ersten Lückenjahr, bei jeder Steuerhoheit; ohne Wert des Parameters kein Tipp.</summary>
    [Fact]
    public void Tip_to_close_a_gap_starts_with_the_first_gap_year()
    {
        static RuleHarness With(string key, decimal? year) => new("saeule-3a-einkauf", new Dictionary<string, decimal?> { [key] = year });

        Assert.Equal(GapTip, With("be:saeule3a_einkauf.erstes_luecken_jahr", 2026).Tips(None));
        Assert.Equal(string.Empty, With("be:saeule3a_einkauf.erstes_luecken_jahr", 2027).Tips(None));
        Assert.Equal(string.Empty, With("ch:saeule3a_einkauf.erstes_luecken_jahr", 2027).Tips(None));
        Assert.Equal(string.Empty, With("ch:saeule3a_einkauf.erstes_luecken_jahr", null).Tips(None));
    }

    [Fact]
    public void Each_spouse_gets_an_own_gap_tip()
    {
        Assert.Equal("person:2 luecke_ausgleichen", harness.Tips(RuleHarness.Couple(Buyer, None)));
        Assert.Equal("person:1 luecke_ausgleichen, person:2 luecke_ausgleichen", harness.Tips(RuleHarness.Couple(Partial, None)));
    }
}
