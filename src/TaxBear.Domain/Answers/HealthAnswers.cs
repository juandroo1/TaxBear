namespace TaxBear.Domain.Answers;

/// <summary>
/// Gesundheit einer Person oder eines Kindes: Diät, Behinderung, Pflege, behinderungsbedingte Kosten und Heimkosten
/// (<c>abzuege.md</c>, Abschnitt D). Die Krankheits- und Unfallkosten stehen beim Haushalt.
/// </summary>
public sealed record HealthAnswers
{
    /// <summary>Einstieg in die Fragen zur Gesundheit; die Regeln lesen das Feld nicht (Entscheidungsprotokoll vom 2026-12-14).</summary>
    public Answer<bool> HealthNeeds { get; init; }

    public Answer<Diet> Diet { get; init; }

    public Answer<bool> DietPermanent { get; init; }

    public Answer<bool> DisabilityBenefits { get; init; }

    public Answer<HelplessnessAllowance> HelplessnessAllowance { get; init; }

    public Answer<CareSetting> Care { get; init; }

    public Answer<int> CareLevel { get; init; }

    public Answer<int> CareMinutes { get; init; }

    public Answer<decimal> HearingLoss { get; init; }

    public Answer<decimal> ResidualVision { get; init; }

    /// <summary>Gesichtsfeld auf beiden Augen, Abstand vom Zentrum in Grad (ab 2027, Task 2.12).</summary>
    public Answer<decimal> VisualField { get; init; }

    public Answer<bool> Dialysis { get; init; }

    /// <summary>Regelmässig auf Dolmetschdienste angewiesen (ab 2027, Task 2.12).</summary>
    public Answer<bool> InterpreterServices { get; init; }

    /// <summary>Muss regelmässig medizinische Einrichtungen aufsuchen (ab 2027, Task 2.12).</summary>
    public Answer<bool> MedicalVisits { get; init; }

    public Answer<bool> DisabilityCosts { get; init; }

    public Answer<decimal> DisabilityCostsAmount { get; init; }

    public Answer<decimal> NursingHomeCosts { get; init; }

    public Answer<bool> NursingHomeDisability { get; init; }
}

/// <summary>Ärztlich angeordnete Diät.</summary>
public enum Diet
{
    None,

    /// <summary>Zöliakie.</summary>
    Coeliac,
    Diabetes,
    Other,
}

/// <summary>Hilflosenentschädigung und ihr Grad.</summary>
public enum HelplessnessAllowance
{
    None,
    Light,
    Medium,
    Severe,
}

/// <summary>Pflege durch die Spitex oder im Alters- oder Pflegeheim.</summary>
public enum CareSetting
{
    None,
    Spitex,
    NursingHome,
}

public static partial class AnswerNames
{
    public static NameTable<Diet> Diet { get; } = new(
        (Answers.Diet.None, "none"),
        (Answers.Diet.Coeliac, "coeliac"),
        (Answers.Diet.Diabetes, "diabetes"),
        (Answers.Diet.Other, "other"));

    public static NameTable<HelplessnessAllowance> HelplessnessAllowance { get; } = new(
        (Answers.HelplessnessAllowance.None, "none"),
        (Answers.HelplessnessAllowance.Light, "light"),
        (Answers.HelplessnessAllowance.Medium, "medium"),
        (Answers.HelplessnessAllowance.Severe, "severe"));

    public static NameTable<CareSetting> CareSetting { get; } = new(
        (Answers.CareSetting.None, "none"),
        (Answers.CareSetting.Spitex, "spitex"),
        (Answers.CareSetting.NursingHome, "nursing_home"));
}
