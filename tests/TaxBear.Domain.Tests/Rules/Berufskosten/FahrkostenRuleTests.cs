using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules.Berufskosten;

/// <summary>Fahrkosten mit erfundenen Werten (<see cref="RuleHarness.Invented"/>): Höchstbetrag 5000 beim Kanton, 2000 beim Bund.</summary>
public sealed class FahrkostenRuleTests
{
    private static readonly PersonAnswers Employee = new() { Employment = Answer.Of(Employment.EmployedMain) };

    private static readonly PersonAnswers PublicTransport = Employee with
    {
        Commute = Answer.Of(Commute.PublicTransport),
        PublicTransportCosts = Answer.Of(1500m),
    };

    /// <summary>Auto mit zulässigem Grund: 180 Tage am Arbeitsort, 10 km einfach.</summary>
    private static readonly PersonAnswers Car = Employee with
    {
        Commute = Answer.Of(Commute.Car),
        VehicleReasons = Answer.Of(VehicleReasons.NoPublicTransport),
        Workdays = Answer.Of(200),
        HomeOfficeDays = Answer.Of(20),
        VehicleDistance = Answer.Of(10m),
    };

    private readonly RuleHarness harness = new("fahrkosten");

    [Theory]
    [InlineData(1500, "be likely 5000/1500 | ch likely 2000/1500")]
    [InlineData(3000, "be likely 5000/3000 | ch likely 2000/2000")]
    public void Public_transport_costs_count_up_to_the_maximum(int costs, string expected)
    {
        Assert.Equal(expected, harness.Both(PublicTransport with { PublicTransportCosts = Answer.Of((decimal)costs) }));
    }

    [Fact]
    public void Public_transport_shows_the_calculation()
    {
        var person = PublicTransport with { PublicTransportCosts = Answer.Of(3000m) };

        Assert.Equal("oev: kosten=3000 hoechstbetrag=5000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
        Assert.Equal("oev: kosten=3000 hoechstbetrag=2000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Ch)));
    }

    [Fact]
    public void Without_costs_only_the_maximum_and_the_method_are_shown()
    {
        var person = PublicTransport with { PublicTransportCosts = Answer<decimal>.NotAsked };

        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(person));
        Assert.Equal(
            "berechnungsweise: pauschale_velo=500 ansatz_auto=0.5 ansatz_motorrad=0.3 hoechstbetrag=5000",
            RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    [Fact]
    public void Employer_pass_excludes_public_transport()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(PublicTransport with { EmployerPass = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check 5000/- [person.employer_pass] | ch needs_check 2000/- [person.employer_pass]",
            harness.Both(PublicTransport with { EmployerPass = Answer<bool>.Unknown }));
        Assert.Equal("be likely 5000/1500 | ch likely 2000/1500", harness.Both(PublicTransport with { EmployerPass = Answer.Of(false) }));
    }

    [Fact]
    public void Bicycle_gets_the_flat_rate()
    {
        var person = Employee with { Commute = Answer.Of(Commute.Bicycle) };

        Assert.Equal("be likely 5000/500 | ch likely 2000/400", harness.Both(person));
        Assert.Equal("velo: kosten=500 hoechstbetrag=5000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
    }

    /// <summary>Teilzeit oder nur ein Teil des Jahres: Die Pauschale wird gekürzt, um wie viel, sagt keine Quelle.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Part_time_leaves_the_bicycle_flat_rate_open(bool unknown)
    {
        var person = Employee with { Commute = Answer.Of(Commute.Bicycle), PartTime = unknown ? Answer<bool>.Unknown : Answer.Of(true) };

        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(person));
        Assert.StartsWith("berechnungsweise:", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)), StringComparison.Ordinal);
    }

    [Fact]
    public void Car_counts_by_kilometre_on_days_at_work()
    {
        Assert.Equal("be likely 5000/1800 | ch likely 2000/2000", harness.Both(Car));
        Assert.Equal(
            "fahrzeug: tage=180 strecke=20 ansatz=0.5 kosten=1800 hoechstbetrag=5000",
            RuleHarness.Calculation(harness.Line(Car, JurisdictionId.Be)));
        Assert.Equal(
            "fahrzeug: tage=180 strecke=20 ansatz=0.6 kosten=2160 hoechstbetrag=2000",
            RuleHarness.Calculation(harness.Line(Car, JurisdictionId.Ch)));
    }

    [Fact]
    public void Motorcycle_has_its_own_rate()
    {
        var person = Car with { Commute = Answer.Of(Commute.Motorcycle), HomeOfficeDays = Answer<int>.NotAsked, Workdays = Answer.Of(100), VehicleDistance = Answer.Of(5m) };

        Assert.Equal("be likely 5000/300 | ch likely 2000/200", harness.Both(person));
    }

    [Theory]
    [InlineData(VehicleReasons.NoPublicTransport, null, "be likely 5000/1000 | ch likely 2000/1200")]
    [InlineData(VehicleReasons.Illness, null, "be likely 5000/1000 | ch likely 2000/1200")]
    [InlineData(VehicleReasons.DistanceToStop, null, "be likely 5000/1000 | ch likely 2000/1200")]
    [InlineData(VehicleReasons.Timetable, 1.5, "be likely 5000/1000 | ch likely 2000/1200")]
    [InlineData(VehicleReasons.Timetable, 1.0, "be likely 5000/- | ch likely 2000/1200")]
    [InlineData(VehicleReasons.Timetable, 0.5, "be likely 5000/- | ch likely 2000/1200")]
    [InlineData(VehicleReasons.Timetable, null, "be likely 5000/- | ch likely 2000/1200")]
    public void Kilometre_rate_needs_a_valid_reason(VehicleReasons reasons, double? extraHours, string expected)
    {
        var person = Car with
        {
            VehicleReasons = Answer.Of(reasons),
            PublicTransportExtraTime = extraHours is { } hours ? Answer.Of((decimal)hours) : Answer<decimal>.NotAsked,
            Workdays = Answer.Of(100),
            HomeOfficeDays = Answer.Of(0),
        };

        Assert.Equal(expected, harness.Both(person));
    }

    /// <summary>Ohne Wert für den Mehraufwand lässt der Kanton den ungünstigen Fahrplan nie gelten.</summary>
    [Fact]
    public void Timetable_without_threshold_gives_no_amount_at_the_canton()
    {
        var withoutThreshold = new RuleHarness("fahrkosten", new Dictionary<string, decimal?> { ["be:fahrkosten.mehraufwand_oev_stunden"] = null });
        var person = Car with { VehicleReasons = Answer.Of(VehicleReasons.Timetable), PublicTransportExtraTime = Answer.Of(5m) };

        Assert.Equal("be likely 5000/- | ch likely 2000/2000", withoutThreshold.Both(person));
    }

    [Fact]
    public void Private_vehicle_without_valid_reason_has_no_amount()
    {
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { VehicleReasons = Answer<VehicleReasons>.NotAsked }));
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { VehicleReasons = Answer<VehicleReasons>.Unknown }));
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { Commute = Answer.Of(Commute.Car | Commute.Motorcycle) }));
    }

    [Fact]
    public void Missing_days_or_distance_give_no_amount()
    {
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { Workdays = Answer<int>.NotAsked }));
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { HomeOfficeDays = Answer<int>.Unknown }));
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { HomeOfficeDays = Answer.Of(201) }));
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(Car with { VehicleDistance = Answer<decimal>.NotAsked }));
    }

    /// <summary>Kanton: belegte höhere Kosten zählen. Bund: «Bitte prüfen» mit dem Betrag nach Kilometeransatz (Frage 8).</summary>
    [Fact]
    public void Higher_vehicle_costs_differ_between_canton_and_confederation()
    {
        var higher = Car with { HigherVehicleCosts = Answer.Of(true), HigherVehicleCostsAmount = Answer.Of(2500m) };

        Assert.Equal("be likely 5000/2500 | ch needs_check 2000/2000 {bitte_pruefen_hoehere_kosten_bund}", harness.Both(higher));
        Assert.Equal(
            "hoehere_kosten: kosten=2500 kilometerbetrag=1800 hoechstbetrag=5000",
            RuleHarness.Calculation(harness.Line(higher, JurisdictionId.Be)));

        var lower = higher with { HigherVehicleCostsAmount = Answer.Of(1000m) };
        Assert.Equal("be likely 5000/1800 | ch needs_check 2000/2000 {bitte_pruefen_hoehere_kosten_bund}", harness.Both(lower));
        Assert.StartsWith("fahrzeug:", RuleHarness.Calculation(harness.Line(lower, JurisdictionId.Be)), StringComparison.Ordinal);

        Assert.Equal(
            "be likely 5000/- | ch needs_check 2000/2000 {bitte_pruefen_hoehere_kosten_bund}",
            harness.Both(higher with { HigherVehicleCostsAmount = Answer<decimal>.NotAsked }));
        Assert.Equal(
            "be likely 5000/- | ch needs_check 2000/2000 [person.higher_vehicle_costs]",
            harness.Both(Car with { HigherVehicleCosts = Answer<bool>.Unknown }));
        Assert.Equal("be likely 5000/1800 | ch likely 2000/2000", harness.Both(Car with { HigherVehicleCosts = Answer.Of(false) }));
    }

    /// <summary>
    /// Bund: Sind die Gründe «weiss nicht», kann mit höheren Kosten «Bitte prüfen» gelten (Frage 8); die Antworten bleiben
    /// offen (Task 002/4.5). Beim Kanton zählen belegte höhere Kosten ohnehin.
    /// </summary>
    [Fact]
    public void Open_reasons_with_higher_costs_leave_the_federal_line_open()
    {
        var open = Car with { VehicleReasons = Answer<VehicleReasons>.Unknown };

        Assert.Equal(
            "be likely 5000/- | ch needs_check 2000/- [person.vehicle_reasons, person.higher_vehicle_costs]",
            harness.Both(open with { HigherVehicleCosts = Answer<bool>.Unknown }));
        Assert.Equal(
            "be likely 5000/- | ch needs_check 2000/- [person.vehicle_reasons]",
            harness.Both(open with { HigherVehicleCosts = Answer.Of(true), HigherVehicleCostsAmount = Answer.Of(2500m) }));
        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(open with { HigherVehicleCosts = Answer.Of(false) }));

        // Ohne zulässigen Grund gilt der Kilometeransatz nicht, auch mit höheren Kosten.
        Assert.Equal(
            "be likely 5000/- | ch likely 2000/-",
            harness.Both(open with { VehicleReasons = Answer.Of(VehicleReasons.None), HigherVehicleCosts = Answer.Of(true) }));
    }

    [Fact]
    public void Company_car_counts_only_with_a_logbook()
    {
        var companyCar = Employee with { Commute = Answer.Of(Commute.CompanyCar) };

        Assert.Equal("be likely 5000/- | ch likely 2000/-", harness.Both(companyCar with { CompanyCarLogbook = Answer.Of(true) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(companyCar with { CompanyCarLogbook = Answer.Of(false) }));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(companyCar));
        Assert.Equal(
            "be needs_check 5000/- [person.company_car_logbook] | ch needs_check 2000/- [person.company_car_logbook]",
            harness.Both(companyCar with { CompanyCarLogbook = Answer<bool>.Unknown }));
    }

    public static TheoryData<string, PersonAnswers, string> SpecialTrips => new()
    {
        { "Fahrten über Mittag", PublicTransport with { LunchTrips = Answer.Of(true) }, "be likely 5000/- | ch likely 2000/-" },
        { "Fahrten über Mittag unbekannt", PublicTransport with { LunchTrips = Answer<bool>.Unknown }, "be likely 5000/- | ch likely 2000/-" },
        { "keine Fahrten über Mittag", PublicTransport with { LunchTrips = Answer.Of(false) }, "be likely 5000/1500 | ch likely 2000/1500" },
        { "Unterbruch", PublicTransport with { WorkBreak = Answer.Of(2m) }, "be likely 5000/- | ch likely 2000/-" },
        { "Unterbruch unbekannt", PublicTransport with { WorkBreak = Answer<decimal>.Unknown }, "be likely 5000/- | ch likely 2000/-" },
        { "kein Unterbruch", PublicTransport with { WorkBreak = Answer.Of(0m) }, "be likely 5000/1500 | ch likely 2000/1500" },
    };

    /// <summary>Fahrten über Mittag und ein Unterbruch ändern die Zahl der Fahrten; TaxBear rechnet sie nicht.</summary>
    [Theory]
    [MemberData(nameof(SpecialTrips))]
    public void Special_trips_leave_the_amount_open(string name, PersonAnswers person, string expected)
    {
        Assert.Equal($"{name}: {expected}", $"{name}: {harness.Both(person)}");
    }

    [Fact]
    public void Several_means_of_transport_are_added_up_to_the_maximum()
    {
        var person = PublicTransport with { Commute = Answer.Of(Commute.PublicTransport | Commute.Bicycle), PublicTransportCosts = Answer.Of(1700m) };

        Assert.Equal("be likely 5000/2200 | ch likely 2000/2000", harness.Both(person));
        Assert.Equal("summe: kosten=2200 hoechstbetrag=5000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Be)));
        Assert.Equal("summe: kosten=2100 hoechstbetrag=2000", RuleHarness.Calculation(harness.Line(person, JurisdictionId.Ch)));
    }

    [Fact]
    public void Weekly_stay_replaces_commuting()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(PublicTransport with { WeeklyStay = Answer.Of(true) }));
        Assert.Equal(
            "be needs_check 5000/- [person.weekly_stay] | ch needs_check 2000/- [person.weekly_stay]",
            harness.Both(PublicTransport with { WeeklyStay = Answer<bool>.Unknown }));
    }

    [Fact]
    public void Means_of_transport_decide_whether_the_deduction_applies()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Employee));
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(Employee with { Commute = Answer.Of(Commute.None) }));

        var unknown = Employee with { Commute = Answer<Commute>.Unknown };
        Assert.Equal("be needs_check 5000/- [person.commute] | ch needs_check 2000/- [person.commute]", harness.Both(unknown));
        Assert.StartsWith("berechnungsweise:", RuleHarness.Calculation(harness.Line(unknown, JurisdictionId.Ch)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Employment.SelfEmployedMain, "be not_applicable | ch not_applicable")]
    [InlineData(Employment.NotEmployed, "be not_applicable | ch not_applicable")]
    [InlineData(Employment.EmployedSide, "be not_applicable | ch not_applicable")]
    [InlineData(Employment.EmployedMain | Employment.SelfEmployedSide, "be likely 5000/1500 | ch likely 2000/1500")]
    public void Only_main_employment_counts(Employment employment, string expected)
    {
        Assert.Equal(expected, harness.Both(PublicTransport with { Employment = Answer.Of(employment) }));
    }

    [Fact]
    public void Employment_not_asked_or_unknown()
    {
        Assert.Equal("be not_applicable | ch not_applicable", harness.Both(PublicTransport with { Employment = Answer<Employment>.NotAsked }));
        Assert.Equal(
            "be needs_check 5000/- [person.employment] | ch needs_check 2000/- [person.employment]",
            harness.Both(PublicTransport with { Employment = Answer<Employment>.Unknown }));
    }

    public static TheoryData<string, PersonAnswers, string> SpouseBusiness => new()
    {
        { "ohne Lohn", PublicTransport with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(false) }, "be needs_check 5000/- {bitte_pruefen_mitarbeit_ehegatte} | ch needs_check 2000/- {bitte_pruefen_mitarbeit_ehegatte}" },
        { "Lohn nicht gefragt", PublicTransport with { SpouseBusiness = Answer.Of(true) }, "be needs_check 5000/- {bitte_pruefen_mitarbeit_ehegatte} | ch needs_check 2000/- {bitte_pruefen_mitarbeit_ehegatte}" },
        { "mit Lohn", PublicTransport with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer.Of(true) }, "be likely 5000/1500 | ch likely 2000/1500" },
        { "Lohn unbekannt", PublicTransport with { SpouseBusiness = Answer.Of(true), SpouseBusinessWage = Answer<bool>.Unknown }, "be needs_check 5000/- [person.spouse_business_wage] | ch needs_check 2000/- [person.spouse_business_wage]" },
        { "Mitarbeit unbekannt", PublicTransport with { SpouseBusiness = Answer<bool>.Unknown }, "be needs_check 5000/- [person.spouse_business] | ch needs_check 2000/- [person.spouse_business]" },
        { "keine Mitarbeit", PublicTransport with { SpouseBusiness = Answer.Of(false) }, "be likely 5000/1500 | ch likely 2000/1500" },
    };

    /// <summary>Mitarbeit im Geschäft des Ehegatten ohne Lohn: «Bitte prüfen» (Entscheidungsprotokoll vom 2026-12-12).</summary>
    [Theory]
    [MemberData(nameof(SpouseBusiness))]
    public void Spouse_business_without_wage_needs_a_check(string name, PersonAnswers person, string expected)
    {
        Assert.Equal($"{name}: {expected}", $"{name}: {harness.Both(person)}");
    }

    [Fact]
    public void Missing_maximum_leaves_all_amounts_open()
    {
        var withoutMaximum = new RuleHarness("fahrkosten", new Dictionary<string, decimal?> { ["be:fahrkosten.max"] = null });
        var line = withoutMaximum.Line(PublicTransport, JurisdictionId.Be);

        Assert.Equal("likely -/-", RuleHarness.Describe(line));
        Assert.Equal("-", RuleHarness.Calculation(line));
        Assert.Equal("likely 2000/1500", RuleHarness.Describe(withoutMaximum.Line(PublicTransport, JurisdictionId.Ch)));
    }

    [Fact]
    public void Each_person_of_a_couple_gets_a_line()
    {
        var profile = RuleHarness.Couple(PublicTransport, Employee with { Commute = Answer.Of(Commute.Bicycle) });

        Assert.Equal("be likely 5000/1500 | ch likely 2000/1500", harness.Both(profile, person: 1));
        Assert.Equal("be likely 5000/500 | ch likely 2000/400", harness.Both(profile, person: 2));
    }

    [Fact]
    public void Lines_name_the_parameters_they_use()
    {
        Assert.Equal(["be:fahrkosten.max"], UsedParameters(PublicTransport));
        Assert.Equal(["be:fahrkosten.km_ansatz_auto", "be:fahrkosten.max", "be:fahrkosten.mehraufwand_oev_stunden"], UsedParameters(Car with
        {
            VehicleReasons = Answer.Of(VehicleReasons.Timetable),
            PublicTransportExtraTime = Answer.Of(2m),
        }));
        Assert.Empty(UsedParameters(Employee));
    }

    private List<string> UsedParameters(PersonAnswers person) =>
        [.. harness.Line(person, JurisdictionId.Be).UsedParameters.Select(reference => reference.ToString()).Order(StringComparer.Ordinal)];
}
