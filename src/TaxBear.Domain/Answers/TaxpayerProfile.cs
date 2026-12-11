namespace TaxBear.Domain.Answers;

// Das Antwortmodell (plan.md, Abschnitt 3, «Antworten»). Task 2.1 baut das Gerüst; die übrigen Felder folgen in Task 2.1b
// (Entscheidungsprotokoll vom 2026-12-11). Jedes Feld steht auch im Register AnswerModel, mit seinem Pfad im Katalog.

/// <summary>Antworten eines Haushalts: Steuerpflicht, Zivilstand, eine oder zwei steuerpflichtige Personen, Kinder und unterstützte Personen.</summary>
public sealed record TaxpayerProfile
{
    /// <summary><c>household.resident_in_bern</c>: Wohnsitz im Kanton Bern.</summary>
    public Answer<bool> ResidentInBern { get; init; }

    /// <summary><c>household.full_year_liability</c>: während des ganzen Steuerjahrs steuerpflichtig.</summary>
    public Answer<bool> FullYearLiability { get; init; }

    /// <summary><c>household.withholding_tax</c>: quellenbesteuert.</summary>
    public Answer<bool> WithholdingTax { get; init; }

    /// <summary><c>household.ordinary_tax_return</c>: reicht eine ordentliche Steuererklärung ein.</summary>
    public Answer<bool> OrdinaryTaxReturn { get; init; }

    /// <summary><c>household.marital_status</c>.</summary>
    public Answer<MaritalStatus> MaritalStatus { get; init; }

    /// <summary><c>household.persons</c>: eine steuerpflichtige Person, bei Ehepaaren zwei.</summary>
    public IReadOnlyList<PersonAnswers> Persons { get; init; } = [];

    /// <summary><c>household.children</c>.</summary>
    public IReadOnlyList<ChildAnswers> Children { get; init; } = [];

    /// <summary><c>household.supported_persons</c>.</summary>
    public IReadOnlyList<SupportedPersonAnswers> SupportedPersons { get; init; } = [];
}

/// <summary>Antworten zu einer steuerpflichtigen Person.</summary>
public sealed record PersonAnswers
{
    /// <summary><c>person.employment</c>: Erwerbssituation als Mehrfachauswahl.</summary>
    public Answer<Employment> Employment { get; init; }
}

/// <summary>Antworten zu einem Kind.</summary>
public sealed record ChildAnswers
{
    /// <summary><c>child.birth_year</c>: Jahrgang.</summary>
    public Answer<int> BirthYear { get; init; }

    /// <summary>
    /// <c>child.age</c>: Alter, das das Kind im Steuerjahr erreicht, also Steuerjahr minus Jahrgang. Liegt eine Altersgrenze
    /// im Steuerjahr, nutzen die Regeln zusätzlich den Geburtsmonat (Entscheidungsprotokoll vom 2026-12-11).
    /// </summary>
    public Answer<int> AgeIn(int taxYear) => BirthYear.State switch
    {
        AnswerState.Answered => Answer.Of(taxYear - BirthYear.Value),
        AnswerState.Unknown => Answer<int>.Unknown,
        _ => Answer<int>.NotAsked,
    };
}

/// <summary>Antworten zu einer unterstützten Person; die Felder folgen in Task 2.1b.</summary>
public sealed record SupportedPersonAnswers;

/// <summary>Zivilstand. <see cref="Married"/> gilt auch für die eingetragene Partnerschaft (plan.md, Abschnitt 3).</summary>
public enum MaritalStatus
{
    Single,
    Married,
    Separated,
    Divorced,
    Widowed,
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

/// <summary>Namen der Werte im Katalog und in den Fallbeispielen.</summary>
public static class AnswerNames
{
    public static NameTable<MaritalStatus> MaritalStatus { get; } = new(
        (Answers.MaritalStatus.Single, "single"),
        (Answers.MaritalStatus.Married, "married"),
        (Answers.MaritalStatus.Separated, "separated"),
        (Answers.MaritalStatus.Divorced, "divorced"),
        (Answers.MaritalStatus.Widowed, "widowed"));

    /// <summary>Die einzelnen Werte der Mehrfachauswahl, ohne <see cref="Employment.None"/>.</summary>
    public static NameTable<Employment> Employment { get; } = new(
        (Answers.Employment.EmployedMain, "employed_main"),
        (Answers.Employment.EmployedSide, "employed_side"),
        (Answers.Employment.SelfEmployedMain, "self_employed_main"),
        (Answers.Employment.SelfEmployedSide, "self_employed_side"),
        (Answers.Employment.NotEmployed, "not_employed"),
        (Answers.Employment.Retired, "retired"));
}
