namespace TaxBear.Domain.Answers;

/// <summary>
/// Antworten zu einer unterstützten Person, die nicht unter den Kindern steht, z. B. ein Elternteil oder ein volljähriges
/// Kind ohne Ausbildung (Entscheidungsprotokoll vom 2026-12-12): Beziehung, Erwerbsunfähigkeit, Bedürftigkeit, Pflege oder
/// Heim, Leistungen.
/// </summary>
public sealed record SupportedPersonAnswers
{
    public Answer<SupportedRelationship> Relationship { get; init; }

    public Answer<Incapacity> Incapacity { get; init; }

    public Answer<MaritalStatus> MaritalStatus { get; init; }

    public Answer<int> ChildrenCount { get; init; }

    public Answer<decimal> Income { get; init; }

    public Answer<decimal> Wealth { get; init; }

    public Answer<bool> Abroad { get; init; }

    public Answer<SocialBenefits> SocialBenefits { get; init; }

    public Answer<CareNeeds> CareNeeds { get; init; }

    public Answer<bool> LivesWithMe { get; init; }

    public Answer<decimal> Support { get; init; }

    public Answer<bool> Consideration { get; init; }

    public Answer<decimal> DisabilityCostsAmount { get; init; }
}

/// <summary>Beziehung der unterstützten Person zur steuerpflichtigen Person.</summary>
public enum SupportedRelationship
{
    /// <summary>Eigenes Kind, z. B. volljährig ohne Ausbildung.</summary>
    Child,

    /// <summary>Anderer Nachkomme, z. B. Enkelkind.</summary>
    Descendant,
    Parent,
    OtherRelative,

    /// <summary>Partnerin oder Partner im Konkubinat.</summary>
    Partner,
    Other,
}

/// <summary>Grund, weshalb die unterstützte Person ganz oder teilweise erwerbsunfähig ist.</summary>
public enum Incapacity
{
    Minor,

    /// <summary>Volljährig und in Erstausbildung.</summary>
    FirstEducation,
    RetirementAge,
    IllnessOrDisability,
    Unemployed,

    /// <summary>Alleinerziehend mit Kindern vor dem Schulalter.</summary>
    SingleParent,

    /// <summary>Asylsuchend und darf aus ausländerrechtlichen Gründen nicht arbeiten.</summary>
    AsylumSeeker,
    None,
}

/// <summary>Sozialhilfe oder Ergänzungsleistungen.</summary>
public enum SocialBenefits
{
    None,
    SocialAssistance,
    SupplementaryBenefits,
}

/// <summary>Pflegebedürftigkeit, Heim oder Behinderung der unterstützten Person; mehrere Werte zugleich sind möglich.</summary>
[Flags]
public enum CareNeeds
{
    None = 0,

    /// <summary>Dauernd pflegebedürftig.</summary>
    PermanentCare = 1,

    /// <summary>Lebt auf Kosten der steuerpflichtigen Person in einem Heim oder an einem Pflegeplatz.</summary>
    NursingHome = 2,

    /// <summary>Behinderung mit Mehrkosten.</summary>
    Disability = 4,
}

public static partial class AnswerNames
{
    public static NameTable<SupportedRelationship> SupportedRelationship { get; } = new(
        (Answers.SupportedRelationship.Child, "child"),
        (Answers.SupportedRelationship.Descendant, "descendant"),
        (Answers.SupportedRelationship.Parent, "parent"),
        (Answers.SupportedRelationship.OtherRelative, "other_relative"),
        (Answers.SupportedRelationship.Partner, "partner"),
        (Answers.SupportedRelationship.Other, "other"));

    public static NameTable<Incapacity> Incapacity { get; } = new(
        (Answers.Incapacity.Minor, "minor"),
        (Answers.Incapacity.FirstEducation, "first_education"),
        (Answers.Incapacity.RetirementAge, "retirement_age"),
        (Answers.Incapacity.IllnessOrDisability, "illness_or_disability"),
        (Answers.Incapacity.Unemployed, "unemployed"),
        (Answers.Incapacity.SingleParent, "single_parent"),
        (Answers.Incapacity.AsylumSeeker, "asylum_seeker"),
        (Answers.Incapacity.None, "none"));

    public static NameTable<SocialBenefits> SocialBenefits { get; } = new(
        (Answers.SocialBenefits.None, "none"),
        (Answers.SocialBenefits.SocialAssistance, "social_assistance"),
        (Answers.SocialBenefits.SupplementaryBenefits, "supplementary_benefits"));

    /// <summary>Die einzelnen Werte der Mehrfachauswahl, ohne <see cref="CareNeeds.None"/>.</summary>
    public static NameTable<CareNeeds> CareNeeds { get; } = new(
        (Answers.CareNeeds.PermanentCare, "permanent_care"),
        (Answers.CareNeeds.NursingHome, "nursing_home"),
        (Answers.CareNeeds.Disability, "disability"));
}
