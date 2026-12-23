using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Gesundheit;

/// <summary>
/// Krankheits- und Unfallkosten ab 2027 mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Selbstbehalt 4 Prozent
/// beim Kanton und 6 Prozent beim Bund, also 2000 und 3000 bei einem Reineinkommen von 50000; Pauschale bei Zöliakie 2000
/// (Kanton), für jede Sonderernährung 900 (Bund, KS 11a). Entscheidungsprotokoll vom 2026-12-23, Task 2.12.
/// </summary>
public sealed class KrankheitskostenRule2027Tests
{
    private const string None = "be income household not_applicable | ch income household not_applicable";
    private const string Circular = "{bitte_pruefen_kreisschreiben_11a}";
    private const string Choice = "{bitte_pruefen_ernaehrung_bund}";

    private readonly RuleHarness harness = new("krankheitskosten", year: 2027);

    [Fact]
    public void Without_special_nutrition_nothing_changes()
    {
        Assert.Equal("be income household likely -/3000 | ch income household likely -/2000", harness.All(Costs(5000, Diet.None)));
        Assert.Equal(None, harness.All(Costs(2000, Diet.None)));
    }

    [Fact]
    public void Coeliac_disease_has_a_flat_amount_at_both_levels()
    {
        Assert.Equal($"be income household needs_check -/5000 {Circular} | ch income household likely -/2900", harness.All(Costs(5000, Diet.Coeliac)));
        Assert.Equal(
            "selbstbehalt_pauschalen: kosten=5900 pauschalen=900 prozent=6 reineinkommen=50000 selbstbehalt=3000 abzug=2900",
            RuleHarness.Calculation(harness.Line(Costs(5000, Diet.Coeliac), JurisdictionId.Ch, Scope.Household)));
    }

    /// <summary>«Andauernd» spielt keine Rolle mehr, und Diabetes ist nicht mehr ausgenommen.</summary>
    [Theory]
    [InlineData(Diet.Diabetes)]
    [InlineData(Diet.Other)]
    public void Other_nutrition_leaves_the_federal_choice_open(Diet diet)
    {
        Assert.Equal($"be income household needs_check -/3000 {Circular} | ch income household needs_check -/- {Choice}", harness.All(Costs(5000, diet)));
        Assert.Equal(
            harness.All(Costs(5000, diet)),
            harness.All(Costs(5000, diet) with { Persons = [new PersonAnswers { Health = new HealthAnswers { Diet = Answer.Of(diet), DietPermanent = Answer.Of(true) } }] }));
    }

    [Fact]
    public void Within_the_retention_even_with_the_flat_amount_there_is_nothing_to_check()
    {
        Assert.Equal(None, harness.All(Costs(1100, Diet.Diabetes)));

        // Beim Kanton erst mit der Pauschale des KS 11a über dem Selbstbehalt: kein Betrag, nur der Hinweis.
        Assert.Equal($"be income household needs_check -/- {Circular} | ch income household not_applicable", harness.All(Costs(1101, Diet.Diabetes)));
        Assert.Equal($"be income household needs_check -/200 {Circular} | ch income household needs_check -/- {Choice}", harness.All(Costs(2200, Diet.Diabetes)));
    }

    /// <summary>Der Hinweis auf das KS 11a verdeckt nicht, dass für die Berechnung noch eine Angabe fehlt (Task 6.4d).</summary>
    [Fact]
    public void The_hint_keeps_the_note_about_a_missing_answer()
    {
        var line = harness.Line(Costs(5000, Diet.Diabetes) with { NetIncomeBe = Answer<decimal>.Unknown }, JurisdictionId.Be, Scope.Household);

        Assert.Equal($"needs_check -/- {Circular}", RuleHarness.Describe(line));
        Assert.Equal("household.net_income_be", Assert.Single(line.Pending!.Missing).Field);
    }

    [Fact]
    public void An_unknown_diet_stays_open()
    {
        var profile = Costs(5000, Diet.None) with { Persons = [new PersonAnswers { Health = new HealthAnswers { Diet = Answer<Diet>.Unknown } }] };

        Assert.Equal("be income household needs_check -/- [person.diet] | ch income household needs_check -/- [person.diet]", harness.All(profile));
    }

    private static TaxpayerProfile Costs(decimal amount, Diet diet) => new()
    {
        MedicalCosts = Answer.Of(true),
        MedicalCostsAmount = Answer.Of(amount),
        NetIncomeBe = Answer.Of(50000m),
        NetIncomeCh = Answer.Of(50000m),
        Persons = [new PersonAnswers { Health = new HealthAnswers { Diet = Answer.Of(diet) } }],
    };
}
