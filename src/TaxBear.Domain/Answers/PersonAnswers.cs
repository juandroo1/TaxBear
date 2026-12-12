namespace TaxBear.Domain.Answers;

/// <summary>
/// Antworten zu einer steuerpflichtigen Person: Erwerb und Einkommen, Selbständige, Vorsorge, Arbeitsweg, Verpflegung,
/// Wochenaufenthalt, übrige Berufskosten, Weiterbildung, Zuwendungen und Unterhalt, Gesundheit (<see cref="Health"/>).
/// </summary>
public sealed record PersonAnswers
{
    public Answer<Employment> Employment { get; init; }

    public Answer<int> BirthYear { get; init; }

    public Answer<int> ReferenceAgeYear { get; init; }

    public Answer<bool> InEducation { get; init; }

    public Answer<bool> Unemployed { get; init; }

    public Answer<bool> UnableToWork { get; init; }

    public Answer<bool> UnableToCare { get; init; }

    public Answer<decimal> NetWage { get; init; }

    public Answer<bool> PartTime { get; init; }

    public Answer<decimal> SideNetWage { get; init; }

    public Answer<decimal> SelfEmploymentIncome { get; init; }

    public Answer<bool> ReplacementIncome { get; init; }

    public Answer<decimal> ReplacementIncomeAmount { get; init; }

    public Answer<bool> SpouseBusiness { get; init; }

    public Answer<bool> SpouseBusinessWage { get; init; }

    public Answer<SelfEmploymentForm> SelfEmploymentForm { get; init; }

    public Answer<bool> Agriculture { get; init; }

    public Answer<PensionFund> PensionFund { get; init; }

    public Answer<bool> PensionFundChange { get; init; }

    public Answer<bool> Pillar3a { get; init; }

    public Answer<decimal> Pillar3aAmount { get; init; }

    public Answer<bool> Pillar3aBuyIn { get; init; }

    public Answer<decimal> Pillar3aBuyInAmount { get; init; }

    public Answer<bool> PensionBuyIn { get; init; }

    public Answer<decimal> PensionBuyInAmount { get; init; }

    public Answer<bool> PensionContributions { get; init; }

    public Answer<decimal> PensionContributionsAmount { get; init; }

    public Answer<bool> PensionContributionsBooked { get; init; }

    public Answer<bool> AhvNonEmployed { get; init; }

    public Answer<decimal> AhvNonEmployedAmount { get; init; }

    public Answer<int> Workdays { get; init; }

    public Answer<int> HomeOfficeDays { get; init; }

    public Answer<Commute> Commute { get; init; }

    public Answer<decimal> PublicTransportCosts { get; init; }

    public Answer<decimal> VehicleDistance { get; init; }

    public Answer<VehicleReasons> VehicleReasons { get; init; }

    public Answer<decimal> PublicTransportExtraTime { get; init; }

    public Answer<bool> EmployerPass { get; init; }

    public Answer<bool> CompanyCarLogbook { get; init; }

    public Answer<bool> LunchTrips { get; init; }

    public Answer<decimal> WorkBreak { get; init; }

    public Answer<bool> HigherVehicleCosts { get; init; }

    public Answer<decimal> HigherVehicleCostsAmount { get; init; }

    public Answer<bool> MealsAway { get; init; }

    public Answer<bool> ShiftWork { get; init; }

    public Answer<StaggeredHours> StaggeredHours { get; init; }

    public Answer<bool> MealSubsidy { get; init; }

    public Answer<decimal> MealPrice { get; init; }

    public Answer<bool> MealExpensesPaid { get; init; }

    public Answer<bool> WeeklyStay { get; init; }

    public Answer<Accommodation> WeeklyStayAccommodation { get; init; }

    public Answer<decimal> WeeklyStayRent { get; init; }

    public Answer<bool> WeeklyStayKitchen { get; init; }

    public Answer<decimal> WeeklyStayTravelCosts { get; init; }

    public Answer<decimal> OtherProfessionalCosts { get; init; }

    public Answer<bool> Computer { get; init; }

    public Answer<decimal> ComputerAmount { get; init; }

    public Answer<bool> AssociationFees { get; init; }

    public Answer<decimal> AssociationFeesAmount { get; init; }

    public Answer<bool> FurtherEducation { get; init; }

    public Answer<decimal> FurtherEducationAmount { get; init; }

    public Answer<bool> UpperSecondaryDegree { get; init; }

    public Answer<bool> PartyContributions { get; init; }

    public Answer<decimal> PartyContributionsAmount { get; init; }

    public Answer<bool> SpouseMaintenance { get; init; }

    public Answer<decimal> SpouseMaintenanceAmount { get; init; }

    /// <summary>Gesundheit; die Felder teilen sich Person und Kind (<c>person.diet</c>, <c>child.diet</c> usw.).</summary>
    public HealthAnswers Health { get; init; } = new();

    /// <summary><c>person.age</c>: Alter, das die Person im Steuerjahr erreicht, also Steuerjahr minus Jahrgang.</summary>
    public Answer<int> AgeIn(int taxYear) => DerivedAnswers.YearsSince(BirthYear, taxYear);

    /// <summary>
    /// <c>person.years_since_reference_age</c>: Steuerjahr minus Jahr des AHV-Referenzalters; 0 im Jahr, in dem die Person
    /// es erreicht, negativ davor.
    /// </summary>
    public Answer<int> YearsSinceReferenceAgeIn(int taxYear) => DerivedAnswers.YearsSince(ReferenceAgeYear, taxYear);
}

/// <summary>Erwerbssituation einer Person; mehrere Werte zugleich sind möglich.</summary>
[Flags]
public enum Employment
{
    None = 0,
    EmployedMain = 1,
    EmployedSide = 2,
    SelfEmployedMain = 4,
    SelfEmployedSide = 8,
    NotEmployed = 16,
    Retired = 32,
}

/// <summary>Form der selbständigen Erwerbstätigkeit.</summary>
public enum SelfEmploymentForm
{
    SoleProprietorship,

    /// <summary>Personengesellschaft: Kollektiv-, Kommandit- oder einfache Gesellschaft.</summary>
    Partnership,
}

/// <summary>Anschluss an eine Pensionskasse (2. Säule).</summary>
public enum PensionFund
{
    /// <summary>Aktiv versichert, auch über einen Nebenerwerb.</summary>
    Member,

    /// <summary>Nur noch passiv versichert: bezieht eine Rente der Pensionskasse.</summary>
    Pensioner,

    None,
}

/// <summary>Verkehrsmittel für den Arbeitsweg; mehrere Werte zugleich sind möglich.</summary>
[Flags]
public enum Commute
{
    None = 0,
    PublicTransport = 1,

    /// <summary>Velo, Motorfahrrad oder Motorrad mit gelbem Kontrollschild.</summary>
    Bicycle = 2,

    /// <summary>Motorrad mit weissem Kontrollschild.</summary>
    Motorcycle = 4,
    Car = 8,
    CompanyCar = 16,
}

/// <summary>Gründe für das private Fahrzeug; mehrere Werte zugleich sind möglich.</summary>
[Flags]
public enum VehicleReasons
{
    None = 0,
    NoPublicTransport = 1,

    /// <summary>Krankheit oder Gebrechlichkeit.</summary>
    Illness = 2,

    /// <summary>Beträchtliche Entfernung zur nächsten Haltestelle.</summary>
    DistanceToStop = 4,

    /// <summary>Ungünstiger Fahrplan.</summary>
    Timetable = 8,
}

/// <summary>Gestaffelte (unregelmässige) Arbeitszeit: Hauptmahlzeiten, die nicht zur üblichen Zeit zu Hause möglich sind.</summary>
public enum StaggeredHours
{
    None,
    OneMeal,
    BothMeals,
}

/// <summary>Art der auswärtigen Unterkunft beim Wochenaufenthalt.</summary>
public enum Accommodation
{
    Room,

    /// <summary>Studio oder Einzimmerwohnung.</summary>
    Studio,

    /// <summary>Grössere Wohnung.</summary>
    Flat,
}

public static partial class AnswerNames
{
    /// <summary>Die einzelnen Werte der Mehrfachauswahl, ohne <see cref="Employment.None"/>.</summary>
    public static NameTable<Employment> Employment { get; } = new(
        (Answers.Employment.EmployedMain, "employed_main"),
        (Answers.Employment.EmployedSide, "employed_side"),
        (Answers.Employment.SelfEmployedMain, "self_employed_main"),
        (Answers.Employment.SelfEmployedSide, "self_employed_side"),
        (Answers.Employment.NotEmployed, "not_employed"),
        (Answers.Employment.Retired, "retired"));

    public static NameTable<SelfEmploymentForm> SelfEmploymentForm { get; } = new(
        (Answers.SelfEmploymentForm.SoleProprietorship, "sole_proprietorship"),
        (Answers.SelfEmploymentForm.Partnership, "partnership"));

    public static NameTable<PensionFund> PensionFund { get; } = new(
        (Answers.PensionFund.Member, "member"),
        (Answers.PensionFund.Pensioner, "pensioner"),
        (Answers.PensionFund.None, "none"));

    public static NameTable<Commute> Commute { get; } = new(
        (Answers.Commute.PublicTransport, "public_transport"),
        (Answers.Commute.Bicycle, "bicycle"),
        (Answers.Commute.Motorcycle, "motorcycle"),
        (Answers.Commute.Car, "car"),
        (Answers.Commute.CompanyCar, "company_car"));

    public static NameTable<VehicleReasons> VehicleReasons { get; } = new(
        (Answers.VehicleReasons.NoPublicTransport, "no_public_transport"),
        (Answers.VehicleReasons.Illness, "illness"),
        (Answers.VehicleReasons.DistanceToStop, "distance_to_stop"),
        (Answers.VehicleReasons.Timetable, "timetable"));

    public static NameTable<StaggeredHours> StaggeredHours { get; } = new(
        (Answers.StaggeredHours.None, "none"),
        (Answers.StaggeredHours.OneMeal, "one_meal"),
        (Answers.StaggeredHours.BothMeals, "both_meals"));

    public static NameTable<Accommodation> Accommodation { get; } = new(
        (Answers.Accommodation.Room, "room"),
        (Answers.Accommodation.Studio, "studio"),
        (Answers.Accommodation.Flat, "flat"));
}
