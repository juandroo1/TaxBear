using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>
/// Auswärtige Verpflegung mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Kanton 10 je Tag bis 2000, verbilligt
/// 5 bis 1000; Bund 12 bis 2200, verbilligt 6 bis 1100, Preisgrenze 8.
/// </summary>
public sealed class AuswaertigeVerpflegungRuleTests
{
    private static readonly PersonAnswers Employee = new() { Employment = Answer.Of(Employment.EmployedMain) };

    /// <summary>Hauptmahlzeit nicht zu Hause, 150 Tage am Arbeitsort.</summary>
    private static readonly PersonAnswers Away = Employee with
    {
        MealsAway = Answer.Of(true),
        Workdays = Answer.Of(150),
        HomeOfficeDays = Answer.Of(0),
    };

    private readonly RuleHarness harness = new("auswaertige-verpflegung");

    [Fact]
    public void Flat_rate_per_day_at_work()
    {
        Assert.Equal("be likely 1500/1500 | ch likely 1800/1800", harness.Both(Away));
        Assert.Equal("tage: tage=150 ansatz=10 betrag=1500 jahresbetrag=2000", RuleHarness.Calculation(harness.Line(Away, JurisdictionId.Be)));
    }

    [Fact]
    public void Home_office_days_are_not_days_at_work()
    {
        Assert.Equal("be likely 1000/1000 | ch likely 1200/1200", harness.Both(Away with { HomeOfficeDays = Answer.Of(50) }));
    }

    [Fact]
    public void Yearly_amount_is_the_maximum()
    {
        var person = Away with { Workdays = Answer.Of(230), HomeOfficeDays = Answer.Of(10) };

        Assert.Equal("be likely 2000/2000 | ch likely 2200/2200", harness.Both(person));
        Assert.Equal("tage: tage=220 ansatz=10 betrag=2200 jahresbetrag=2000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    [Fact]
    public void Subsidised_meals_get_the_reduced_rate()
    {
        var person = Away with { MealSubsidy = Answer.Of(true) };

        Assert.Equal("be likely 750/750 | ch likely 900/900", harness.Both(person));
        Assert.Equal(
            "tage_verbilligt: tage=150 ansatz=5 betrag=750 jahresbetrag=1000",
            RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    /// <summary>Ob die Verpflegung verbilligt ist, bestimmt nur den Betrag; ohne Antwort fehlt er.</summary>
    [Fact]
    public void Unknown_subsidy_leaves_the_amount_open()
    {
        var person = Away with { MealSubsidy = Answer<bool>.Unknown };

        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(person));
        Assert.Equal(
            "berechnungsweise: ansatz=10 jahresbetrag=2000 ansatz_verbilligt=5 jahresbetrag_verbilligt=1000",
            RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    [Fact]
    public void Without_days_only_the_method_is_shown()
    {
        var person = Away with { Workdays = Answer<int>.NotAsked };

        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(person));
        Assert.StartsWith("berechnungsweise:", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Ch)), StringComparison.Ordinal);
    }

    public static TheoryData<string, PersonAnswers, string> Conditions => new()
    {
        { "Schichtarbeit", Away with { MealsAway = Answer<bool>.NotAsked, ShiftWork = Answer.Of(true) }, "be likely 1500/1500 | ch likely 1800/1800" },
        { "gestaffelt, beide Mahlzeiten", Away with { MealsAway = Answer<bool>.NotAsked, StaggeredHours = Answer.Of(StaggeredHours.BothMeals) }, "be likely 1500/1500 | ch likely 1800/1800" },
        { "gestaffelt, eine Mahlzeit", Away with { MealsAway = Answer.Of(false), StaggeredHours = Answer.Of(StaggeredHours.OneMeal) }, "be needs_check 1500/- {bitte_pruefen_unregelmaessige_arbeitszeit} | ch not_applicable" },
        { "nicht gestaffelt", Away with { MealsAway = Answer.Of(false), StaggeredHours = Answer.Of(StaggeredHours.None) }, "be not_applicable | ch not_applicable" },
        { "nichts gefragt", Away with { MealsAway = Answer<bool>.NotAsked }, "be not_applicable | ch not_applicable" },
        { "auswärts unbekannt", Away with { MealsAway = Answer<bool>.Unknown }, "be needs_check 1500/- [person.meals_away] | ch needs_check 1800/- [person.meals_away]" },
        { "zwei Antworten unbekannt", Away with { MealsAway = Answer<bool>.Unknown, ShiftWork = Answer<bool>.Unknown }, "be needs_check 1500/- [person.meals_away, person.shift_work] | ch needs_check 1800/- [person.meals_away, person.shift_work]" },
        { "unbekannt und eine Mahlzeit", Away with { MealsAway = Answer.Of(false), ShiftWork = Answer<bool>.Unknown, StaggeredHours = Answer.Of(StaggeredHours.OneMeal) }, "be needs_check 1500/- [person.shift_work] | ch needs_check 1800/- [person.shift_work]" },
        { "unbekannt, aber Schichtarbeit", Away with { MealsAway = Answer<bool>.Unknown, ShiftWork = Answer.Of(true) }, "be likely 1500/1500 | ch likely 1800/1800" },
    };

    /// <summary>
    /// Hauptmahlzeit auswärts, Schicht- oder Nachtarbeit oder gestaffelte Arbeitszeit mit beiden Hauptmahlzeiten; mit nur
    /// einer Hauptmahlzeit «Bitte prüfen» beim Kanton (Entscheidungsprotokoll vom 2026-12-10).
    /// </summary>
    [Theory]
    [MemberData(nameof(Conditions))]
    public void One_condition_is_enough(string name, PersonAnswers person, string expected)
    {
        Assert.Equal($"{name}: {expected}", $"{name}: {harness.Both(person)}");
    }

    [Theory]
    [InlineData(7, "be needs_check 1500/- {bitte_pruefen_preis_mahlzeit} | ch not_applicable")]
    [InlineData(8, "be needs_check 1500/- {bitte_pruefen_preis_mahlzeit} | ch not_applicable")]
    [InlineData(9, "be likely 1500/1500 | ch likely 1800/1800")]
    public void Cheap_meals_count_only_at_the_canton_with_a_check(int price, string expected)
    {
        Assert.Equal(expected, harness.Both(Away with { MealPrice = Answer.Of((decimal)price) }));
    }

    [Fact]
    public void Unknown_meal_price_needs_a_check()
    {
        Assert.Equal(
            "be needs_check 1500/- [person.meal_price] | ch needs_check 1800/- [person.meal_price]",
            harness.Both(Away with { MealPrice = Answer<decimal>.Unknown }));
    }

    /// <summary>Ohne Wert für die Preisgrenze des Bundes gibt es keinen Hinweis beim Kanton.</summary>
    [Fact]
    public void Missing_price_limit_gives_no_check()
    {
        var withoutLimit = new RuleHarness("auswaertige-verpflegung", new Dictionary<string, decimal?> { ["ch:verpflegung.preisgrenze_mahlzeit"] = null });

        Assert.Equal("be likely 1500/1500 | ch likely 1800/1800", withoutLimit.Both(Away with { MealPrice = Answer.Of(7m) }));
    }

    [Fact]
    public void Paid_meal_expenses_exclude_the_deduction()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Away with { MealExpensesPaid = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check 1500/- [person.meal_expenses_paid] | ch needs_check 1800/- [person.meal_expenses_paid]",
            harness.Both(Away with { MealExpensesPaid = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Weekly_stay_replaces_the_deduction()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Away with { WeeklyStay = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check 1500/- [person.weekly_stay] | ch needs_check 1800/- [person.weekly_stay]",
            harness.Both(Away with { WeeklyStay = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Only_employees_and_spouses_with_wage()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Away with { Employment = Answer.Of(Employment.EmployedSide) }));
        Assert.Equal(
            "be needs_check 1500/- {bitte_pruefen_mitarbeit_ehegatte} | ch needs_check 1800/- {bitte_pruefen_mitarbeit_ehegatte}",
            harness.Both(Away with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(false) }));
    }

    [Fact]
    public void Missing_rate_leaves_the_amount_open()
    {
        var withoutRate = new RuleHarness("auswaertige-verpflegung", new Dictionary<string, decimal?> { ["be:verpflegung.pauschale_tag"] = null });
        var line = withoutRate.Line(Away, JurisdictionId.Be);

        Assert.Equal("likely -/-", RuleHarness.Describe(line));
        Assert.Equal("-", RuleHarness.Calculation(line));
    }

    /// <summary>Die Zeile des Kantons nennt nur Parameter des Kantons, auch wenn sie die Preisgrenze des Bundes liest.</summary>
    [Fact]
    public void Lines_name_only_parameters_of_their_jurisdiction()
    {
        var person = Away with { MealPrice = Answer.Of(9m) };

        Assert.Equal(["be:verpflegung.pauschale_jahr", "be:verpflegung.pauschale_tag"], UsedParameters(person, JurisdictionId.Be));
        Assert.Equal(
            ["ch:verpflegung.pauschale_jahr", "ch:verpflegung.pauschale_tag", "ch:verpflegung.preisgrenze_mahlzeit"],
            UsedParameters(person, JurisdictionId.Ch));
    }

    private List<string> UsedParameters(PersonAnswers person, JurisdictionId jurisdiction) =>
        [.. harness.Line(person, jurisdiction).UsedParameters.Select(reference => reference.ToString()).Order(StringComparer.Ordinal)];
}
