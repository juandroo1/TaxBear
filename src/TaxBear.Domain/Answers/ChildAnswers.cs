namespace TaxBear.Domain.Answers;

/// <summary>
/// Antworten zu einem Kind: eigene Kinder, Stief- und Pflegekinder, auch volljährige (Entscheidungsprotokoll vom
/// 2026-12-12). Kindesverhältnis, der andere Elternteil, elterliche Sorge, Wohnort, Unterhalt, Ausbildung, Einkommen und
/// Vermögen, Drittbetreuung, Gesundheit (<see cref="Health"/>).
/// </summary>
public sealed record ChildAnswers
{
    public Answer<int> BirthYear { get; init; }

    public Answer<int> BirthMonth { get; init; }

    public Answer<ChildRelationship> Relationship { get; init; }

    public Answer<OtherParent> OtherParent { get; init; }

    public Answer<Custody> Custody { get; init; }

    public Answer<LivesWith> LivesWith { get; init; }

    public Answer<Maintenance> Maintenance { get; init; }

    public Answer<decimal> MaintenanceAmount { get; init; }

    public Answer<bool> KesbApproved { get; init; }

    public Answer<bool> HigherNetIncome { get; init; }

    public Answer<bool> HigherContributions { get; init; }

    public Answer<Education> Education { get; init; }

    public Answer<bool> FirstEducation { get; init; }

    public Answer<bool> EducationCosts { get; init; }

    public Answer<decimal> EducationCostsAmount { get; init; }

    public Answer<decimal> Income { get; init; }

    public Answer<decimal> Wealth { get; init; }

    public Answer<bool> Childcare { get; init; }

    public Answer<decimal> ChildcareAmount { get; init; }

    public Answer<bool> HolidayCare { get; init; }

    public Answer<decimal> HolidayCareAmount { get; init; }

    public Answer<int> HolidayCareWeeks { get; init; }

    public Answer<int> HolidayCareDays { get; init; }

    /// <summary>Gesundheit; die Felder teilen sich Person und Kind (<c>person.diet</c>, <c>child.diet</c> usw.).</summary>
    public HealthAnswers Health { get; init; } = new();

    /// <summary>
    /// <c>child.age</c>: Alter, das das Kind im Steuerjahr erreicht, also Steuerjahr minus Jahrgang. Liegt eine Altersgrenze
    /// im Steuerjahr, nutzen die Regeln zusätzlich den Geburtsmonat (Entscheidungsprotokoll vom 2026-12-11).
    /// </summary>
    public Answer<int> AgeIn(int taxYear) => DerivedAnswers.YearsSince(BirthYear, taxYear);
}

/// <summary>Kindesverhältnis aus Sicht der steuerpflichtigen Person bzw. des Ehepaars.</summary>
public enum ChildRelationship
{
    /// <summary>Eigenes Kind, auch adoptiert; bei Ehepaaren gemeinsames Kind.</summary>
    Own,

    /// <summary>Kind nur eines der Ehegatten.</summary>
    Stepchild,

    /// <summary>Pflegekind.</summary>
    Foster,
}

/// <summary>Der andere Elternteil des Kindes.</summary>
public enum OtherParent
{
    /// <summary>Der Ehegatte: gemeinsames Kind der gemeinsam veranlagten Ehegatten.</summary>
    Spouse,

    /// <summary>Die Partnerin oder der Partner im gleichen Haushalt: gemeinsames Kind im Konkubinat.</summary>
    Partner,

    /// <summary>Lebt in einem anderen Haushalt.</summary>
    SeparateHousehold,

    /// <summary>Es gibt keinen anderen Elternteil, z. B. weil er verstorben ist.</summary>
    None,
}

/// <summary>Elterliche Sorge.</summary>
public enum Custody
{
    Joint,

    /// <summary>Allein bei mir bzw. uns.</summary>
    Mine,

    /// <summary>Allein beim anderen Elternteil.</summary>
    OtherParent,
}

/// <summary>Wo das Kind am Ende des Steuerjahrs lebt bzw. gemeldet ist.</summary>
public enum LivesWith
{
    /// <summary>Bei mir bzw. uns.</summary>
    Me,
    OtherParent,

    /// <summary>Abwechselnd bei beiden Elternteilen.</summary>
    Alternating,

    /// <summary>Anderswo, z. B. in einer eigenen Wohnung.</summary>
    Elsewhere,
}

/// <summary>Unterhaltsbeiträge für das Kind (Kinderalimente) und ihre Richtung.</summary>
public enum Maintenance
{
    /// <summary>Ich bzw. wir bezahlen sie.</summary>
    ByMe,

    /// <summary>Ich bzw. wir erhalten sie.</summary>
    ToMe,
    None,
}

/// <summary>Ausbildung des Kindes im Steuerjahr.</summary>
public enum Education
{
    None,
    Kindergarten,
    PrimarySchool,

    /// <summary>Oberstufe der Volksschule.</summary>
    LowerSecondarySchool,

    /// <summary>Berufliche Grundbildung, z. B. Berufslehre.</summary>
    Vocational,

    /// <summary>Mittelschule: Gymnasium oder Fachmittelschule.</summary>
    MiddleSchool,

    /// <summary>Hochschule: Universität oder Fachhochschule.</summary>
    University,

    /// <summary>Höhere Berufsbildung.</summary>
    HigherVocational,
}

public static partial class AnswerNames
{
    public static NameTable<ChildRelationship> ChildRelationship { get; } = new(
        (Answers.ChildRelationship.Own, "own"),
        (Answers.ChildRelationship.Stepchild, "stepchild"),
        (Answers.ChildRelationship.Foster, "foster"));

    public static NameTable<OtherParent> OtherParent { get; } = new(
        (Answers.OtherParent.Spouse, "spouse"),
        (Answers.OtherParent.Partner, "partner"),
        (Answers.OtherParent.SeparateHousehold, "separate_household"),
        (Answers.OtherParent.None, "none"));

    public static NameTable<Custody> Custody { get; } = new(
        (Answers.Custody.Joint, "joint"),
        (Answers.Custody.Mine, "mine"),
        (Answers.Custody.OtherParent, "other_parent"));

    public static NameTable<LivesWith> LivesWith { get; } = new(
        (Answers.LivesWith.Me, "me"),
        (Answers.LivesWith.OtherParent, "other_parent"),
        (Answers.LivesWith.Alternating, "alternating"),
        (Answers.LivesWith.Elsewhere, "elsewhere"));

    public static NameTable<Maintenance> Maintenance { get; } = new(
        (Answers.Maintenance.ByMe, "by_me"),
        (Answers.Maintenance.ToMe, "to_me"),
        (Answers.Maintenance.None, "none"));

    public static NameTable<Education> Education { get; } = new(
        (Answers.Education.None, "none"),
        (Answers.Education.Kindergarten, "kindergarten"),
        (Answers.Education.PrimarySchool, "primary_school"),
        (Answers.Education.LowerSecondarySchool, "lower_secondary_school"),
        (Answers.Education.Vocational, "vocational"),
        (Answers.Education.MiddleSchool, "middle_school"),
        (Answers.Education.University, "university"),
        (Answers.Education.HigherVocational, "higher_vocational"));
}
