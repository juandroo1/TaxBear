using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>
/// Wochenaufenthalt mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Verpflegung beim Kanton 20 je Tag bis 4000,
/// gekürzt 15 bis 3000, Fahrkosten bis 5000; beim Bund 25 bis 4500, gekürzt 18 bis 3400, Fahrkosten bis 2000.
/// </summary>
public sealed class WochenaufenthaltRuleTests
{
    private static readonly PersonAnswers Employee = new() { Employment = Answer.Of(Employment.EmployedMain) };

    /// <summary>Zimmer ohne Kochgelegenheit, 180 Tage am Arbeitsort, Miete 6000, Heimkehr 2500.</summary>
    private static readonly PersonAnswers Stay = Employee with
    {
        WeeklyStay = Answer.Of(true),
        Workdays = Answer.Of(180),
        HomeOfficeDays = Answer.Of(0),
        WeeklyStayAccommodation = Answer.Of(Accommodation.Room),
        WeeklyStayRent = Answer.Of(6000m),
        WeeklyStayKitchen = Answer.Of(false),
        WeeklyStayTravelCosts = Answer.Of(2500m),
    };

    private readonly RuleHarness harness = new("wochenaufenthalt");

    /// <summary>Für die Summe gibt es keinen Höchstbetrag (K1).</summary>
    [Fact]
    public void Meals_room_and_travel_are_added()
    {
        Assert.Equal("be likely -/12100 | ch likely -/12500", harness.Both(Stay));
        Assert.Equal(
            "summe: tage=180 ansatz=20 jahresbetrag=4000 verpflegung=3600 unterkunft=6000 heimkehr=2500 hoechstbetrag_fahrkosten=5000 kosten=12100",
            RuleHarness.Calculation(harness.Line(Stay, JurisdictionId.Be)));
        Assert.Equal(
            "summe: tage=180 ansatz=25 jahresbetrag=4500 verpflegung=4500 unterkunft=6000 heimkehr=2500 hoechstbetrag_fahrkosten=2000 kosten=12500",
            RuleHarness.Calculation(harness.Line(Stay, JurisdictionId.Ch)));
    }

    [Fact]
    public void Meals_count_up_to_the_yearly_amount()
    {
        Assert.Equal("be likely -/12500 | ch likely -/12500", harness.Both(Stay with { Workdays = Answer.Of(220) }));
    }

    [Fact]
    public void Home_office_days_are_not_days_at_work()
    {
        Assert.Equal("be likely -/11500 | ch likely -/11750", harness.Both(Stay with { HomeOfficeDays = Answer.Of(30) }));
    }

    [Fact]
    public void Subsidised_main_meal_reduces_the_meal_rate()
    {
        var person = Stay with { MealSubsidy = Answer.Of(true) };

        Assert.Equal("be likely -/11200 | ch likely -/11240", harness.Both(person));
        Assert.StartsWith(
            "summe_gekuerzt: tage=180 ansatz=15 jahresbetrag=3000 verpflegung=2700 ",
            RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_subsidy_leaves_the_amount_open()
    {
        var person = Stay with { MealSubsidy = Answer<bool>.Unknown };

        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(person));
        Assert.Equal(
            "berechnungsweise: ansatz=20 jahresbetrag=4000 ansatz_gekuerzt=15 jahresbetrag_gekuerzt=3000 hoechstbetrag_fahrkosten=5000",
            RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    /// <summary>Kanton: Verpflegung nur ohne Kochgelegenheit (Frage 3), deshalb «Bitte prüfen».</summary>
    [Fact]
    public void Kitchen_needs_a_check_at_the_canton()
    {
        Assert.Equal("be needs_check -/- {bitte_pruefen_kochgelegenheit} | ch likely -/12500", harness.Both(Stay with { WeeklyStayKitchen = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check -/- [person.weekly_stay_kitchen] | ch likely -/12500",
            harness.Both(Stay with { WeeklyStayKitchen = Answer<bool>.Unknown }));
        Assert.Equal("be likely -/12100 | ch likely -/12500", harness.Both(Stay with { WeeklyStayKitchen = Answer<bool>.NotAsked }));
    }

    /// <summary>Abzug für ein Zimmer; die Wegleitung des Kantons nennt auch ein Studio (Entscheidungsprotokoll vom 2026-12-10).</summary>
    [Fact]
    public void Only_a_room_has_an_amount()
    {
        Assert.Equal(
            "be needs_check -/- {bitte_pruefen_unterkunft} | ch likely -/-",
            harness.Both(Stay with { WeeklyStayAccommodation = Answer.Of(Accommodation.Studio) }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Stay with { WeeklyStayAccommodation = Answer.Of(Accommodation.Flat) }));
        Assert.Equal(
            "be needs_check -/- [person.weekly_stay_accommodation] | ch likely -/-",
            harness.Both(Stay with { WeeklyStayAccommodation = Answer<Accommodation>.Unknown }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Stay with { WeeklyStayAccommodation = Answer<Accommodation>.NotAsked }));
        Assert.Equal("be likely -/- | ch likely -/-", harness.Both(Stay with { WeeklyStayRent = Answer<decimal>.NotAsked }));
    }

    [Fact]
    public void Kitchen_and_studio_give_both_texts()
    {
        var person = Stay with { WeeklyStayKitchen = Answer.Of(true), WeeklyStayAccommodation = Answer.Of(Accommodation.Studio) };

        Assert.Equal("needs_check -/- {bitte_pruefen_kochgelegenheit, bitte_pruefen_unterkunft}", RuleHarness.Describe(harness.Line(person, JurisdictionId.Be)));
    }

    [Fact]
    public void Weekly_stay_decides_whether_the_deduction_applies()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Stay with { WeeklyStay = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Stay with { WeeklyStay = Answer<bool>.NotAsked }));
        Assert.Equal(
            "be needs_check -/- [person.weekly_stay] | ch needs_check -/- [person.weekly_stay]",
            harness.Both(Stay with { WeeklyStay = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Only_employees_and_spouses_with_wage()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Stay with { Employment = Answer.Of(Employment.SelfEmployedMain) }));
        Assert.Equal(
            "be needs_check -/- {bitte_pruefen_mitarbeit_ehegatte} | ch needs_check -/- {bitte_pruefen_mitarbeit_ehegatte}",
            harness.Both(Stay with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(false) }));
    }

    [Fact]
    public void Missing_travel_maximum_leaves_the_amount_open()
    {
        var withoutMaximum = new RuleHarness("wochenaufenthalt", new Dictionary<string, decimal?> { ["ch:fahrkosten.max"] = null });
        var line = withoutMaximum.Line(Stay, JurisdictionId.Ch);

        Assert.Equal("likely -/-", RuleHarness.Describe(line));
        Assert.Equal("-", RuleHarness.Calculation(line));
        Assert.Equal("likely -/12100", RuleHarness.Describe(withoutMaximum.Line(Stay, JurisdictionId.Be)));
    }
}
