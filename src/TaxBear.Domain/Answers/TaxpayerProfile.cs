namespace TaxBear.Domain.Answers;

// Das Antwortmodell (plan.md, Abschnitt 3, «Antworten»). Jedes Feld steht auch im Register AnswerModel, mit seinem Pfad im
// Katalog und in den Fallbeispielen; die Eigenschaft heisst wie der Pfad in PascalCase (household.net_income_be ist
// NetIncomeBe). Was ein Feld meint, sagt die Beschreibung im Register. Beträge in CHF sind optional.

/// <summary>
/// Antworten eines Haushalts: Steuerpflicht, Zivilstand und Wohnsituation, eine oder zwei steuerpflichtige Personen, Kinder
/// und unterstützte Personen, dazu die haushaltsweiten Themen.
/// </summary>
public sealed record TaxpayerProfile
{
    public Answer<bool> ResidentInBern { get; init; }

    public Answer<bool> FullYearLiability { get; init; }

    public Answer<bool> WithholdingTax { get; init; }

    public Answer<bool> OrdinaryTaxReturn { get; init; }

    public Answer<MaritalStatus> MaritalStatus { get; init; }

    public Answer<LivingArrangement> LivingArrangement { get; init; }

    public Answer<PartnerSituation> PartnerSituation { get; init; }

    /// <summary>Eine steuerpflichtige Person, bei Ehepaaren zwei.</summary>
    public IReadOnlyList<PersonAnswers> Persons { get; init; } = [];

    public IReadOnlyList<ChildAnswers> Children { get; init; } = [];

    public IReadOnlyList<SupportedPersonAnswers> SupportedPersons { get; init; } = [];

    public Answer<decimal> NetIncomeBe { get; init; }

    public Answer<decimal> NetIncomeCh { get; init; }

    public Answer<decimal> TaxableIncomeBe { get; init; }

    public Answer<decimal> TaxableWealthBe { get; init; }

    public Answer<decimal> InvestmentIncomeBe { get; init; }

    public Answer<decimal> InvestmentIncomeCh { get; init; }

    public Answer<decimal> InsurancePremiums { get; init; }

    public Answer<bool> PremiumReduction { get; init; }

    public Answer<decimal> PremiumReductionAmount { get; init; }

    public Answer<decimal> Pillar3bPremiums { get; init; }

    public Answer<decimal> SavingsInterest { get; init; }

    public Answer<bool> MedicalCosts { get; init; }

    public Answer<decimal> MedicalCostsAmount { get; init; }

    public Answer<bool> Nanny { get; init; }

    public Answer<decimal> NannyNetWage { get; init; }

    public Answer<bool> Donations { get; init; }

    public Answer<decimal> DonationsAmount { get; init; }

    public Answer<bool> DebtInterest { get; init; }

    public Answer<decimal> DebtInterestAmount { get; init; }

    public Answer<bool> RealEstate { get; init; }
}

/// <summary>Zivilstand am Ende des Steuerjahrs. <see cref="Married"/> gilt auch für die eingetragene Partnerschaft.</summary>
public enum MaritalStatus
{
    Single,
    Married,
    Separated,
    Divorced,
    Widowed,
}

/// <summary>Wohnsituation am Ende des Steuerjahrs.</summary>
public enum LivingArrangement
{
    /// <summary>Allein, allenfalls mit eigenen Kindern oder unterstützten Personen.</summary>
    Alone,

    /// <summary>Im Konkubinat mit der Partnerin oder dem Partner.</summary>
    Concubinage,

    /// <summary>Mit weiteren Personen, die nicht unterstützt werden, z. B. in einer Wohngemeinschaft.</summary>
    Shared,

    /// <summary>Mit dem Ehegatten.</summary>
    WithSpouse,

    /// <summary>Ehegatten mit je eigenem Haushalt.</summary>
    SeparateHouseholds,
}

/// <summary>Im Konkubinat: Tätigkeit der Partnerin oder des Partners; mehrere Werte zugleich sind möglich.</summary>
[Flags]
public enum PartnerSituation
{
    None = 0,
    Employed = 1,
    InEducation = 2,
    Unemployed = 4,
    UnableToWork = 8,
    UnableToCare = 16,
}

/// <summary>Namen der Werte im Katalog und in den Fallbeispielen, je Teil des Antwortmodells in einer eigenen Datei.</summary>
public static partial class AnswerNames
{
    public static NameTable<MaritalStatus> MaritalStatus { get; } = new(
        (Answers.MaritalStatus.Single, "single"),
        (Answers.MaritalStatus.Married, "married"),
        (Answers.MaritalStatus.Separated, "separated"),
        (Answers.MaritalStatus.Divorced, "divorced"),
        (Answers.MaritalStatus.Widowed, "widowed"));

    public static NameTable<LivingArrangement> LivingArrangement { get; } = new(
        (Answers.LivingArrangement.Alone, "alone"),
        (Answers.LivingArrangement.Concubinage, "concubinage"),
        (Answers.LivingArrangement.Shared, "shared"),
        (Answers.LivingArrangement.WithSpouse, "with_spouse"),
        (Answers.LivingArrangement.SeparateHouseholds, "separate_households"));

    /// <summary>Die einzelnen Werte der Mehrfachauswahl, ohne <see cref="PartnerSituation.None"/>.</summary>
    public static NameTable<PartnerSituation> PartnerSituation { get; } = new(
        (Answers.PartnerSituation.Employed, "employed"),
        (Answers.PartnerSituation.InEducation, "in_education"),
        (Answers.PartnerSituation.Unemployed, "unemployed"),
        (Answers.PartnerSituation.UnableToWork, "unable_to_work"),
        (Answers.PartnerSituation.UnableToCare, "unable_to_care"));
}
