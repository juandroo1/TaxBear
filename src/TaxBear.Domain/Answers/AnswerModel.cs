using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

/// <summary>
/// Register aller Felder des Antwortmodells (plan.md, Abschnitt 3, «Antworten»). Fragen, Bedingungen und Fallbeispiele
/// greifen nur über dieses Register auf Antworten zu, ohne Reflection. Task 2.1 enthält das Gerüst; Task 2.1b ergänzt die
/// übrigen Felder (Entscheidungsprotokoll vom 2026-12-11). Die Beschreibungen sind für die Fallbeispiele gedacht, nicht
/// für Nutzer.
/// </summary>
public static class AnswerModel
{
    /// <summary>Alle Felder, je Teil in fester Reihenfolge: Haushalt, Person, Kind, unterstützte Person.</summary>
    public static IReadOnlyList<FieldDefinition> Fields { get; } =
    [
        new YesNoField<TaxpayerProfile>(
            ScopeKind.Household,
            "resident_in_bern",
            "Wohnsitz im Kanton Bern",
            static profile => profile.ResidentInBern,
            static (profile, value) => profile with { ResidentInBern = value }),
        new YesNoField<TaxpayerProfile>(
            ScopeKind.Household,
            "full_year_liability",
            "Während des ganzen Steuerjahrs steuerpflichtig",
            static profile => profile.FullYearLiability,
            static (profile, value) => profile with { FullYearLiability = value }),
        new YesNoField<TaxpayerProfile>(
            ScopeKind.Household,
            "withholding_tax",
            "Quellenbesteuert",
            static profile => profile.WithholdingTax,
            static (profile, value) => profile with { WithholdingTax = value }),
        new YesNoField<TaxpayerProfile>(
            ScopeKind.Household,
            "ordinary_tax_return",
            "Reicht eine ordentliche Steuererklärung ein",
            static profile => profile.OrdinaryTaxReturn,
            static (profile, value) => profile with { OrdinaryTaxReturn = value }),
        new ChoiceField<TaxpayerProfile, MaritalStatus>(
            ScopeKind.Household,
            "marital_status",
            "Zivilstand; married gilt auch für die eingetragene Partnerschaft",
            AnswerNames.MaritalStatus,
            static profile => profile.MaritalStatus,
            static (profile, value) => profile with { MaritalStatus = value }),
        new ListField<TaxpayerProfile, PersonAnswers>(
            ScopeKind.Household,
            "persons",
            "Steuerpflichtige Personen: eine, bei Ehepaaren zwei",
            ScopeKind.Person,
            minItems: 1,
            maxItems: 2,
            static profile => profile.Persons,
            static (profile, value) => profile with { Persons = value }),
        new ListField<TaxpayerProfile, ChildAnswers>(
            ScopeKind.Household,
            "children",
            "Kinder",
            ScopeKind.Child,
            minItems: 0,
            maxItems: null,
            static profile => profile.Children,
            static (profile, value) => profile with { Children = value }),
        new ListField<TaxpayerProfile, SupportedPersonAnswers>(
            ScopeKind.Household,
            "supported_persons",
            "Unterstützte Personen",
            ScopeKind.SupportedPerson,
            minItems: 0,
            maxItems: null,
            static profile => profile.SupportedPersons,
            static (profile, value) => profile with { SupportedPersons = value }),
        new MultiChoiceField<PersonAnswers, Employment>(
            ScopeKind.Person,
            "employment",
            "Erwerbssituation, mehrere Werte möglich",
            AnswerNames.Employment,
            static person => person.Employment,
            static (person, value) => person with { Employment = value }),
        new YearField<ChildAnswers>(
            ScopeKind.Child,
            "birth_year",
            "Jahrgang",
            static child => child.BirthYear,
            static (child, value) => child with { BirthYear = value }),
        new DerivedNumberField<ChildAnswers>(
            ScopeKind.Child,
            "age",
            "Alter, das das Kind im Steuerjahr erreicht: Steuerjahr minus Jahrgang",
            Unit.Years,
            ["child.birth_year"],
            static (child, taxYear) => child.AgeIn(taxYear)),
    ];

    private static readonly Dictionary<string, FieldDefinition> ByPath = Fields.ToDictionary(field => field.Path, StringComparer.Ordinal);

    /// <summary>Das Feld mit diesem Pfad, z. B. <c>child.birth_year</c>, oder <c>null</c>.</summary>
    public static FieldDefinition? Find(string path) => ByPath.GetValueOrDefault(path);

    /// <summary>Die Felder eines Teils in der Reihenfolge des Registers.</summary>
    public static IReadOnlyList<FieldDefinition> FieldsOf(ScopeKind owner) => [.. Fields.Where(field => field.Owner == owner)];

    /// <summary>Die Liste im Haushalt, die Einträge dieser Art enthält, z. B. <c>household.children</c> für Kinder.</summary>
    public static FieldDefinition? ListOf(ScopeKind itemKind) => Fields.FirstOrDefault(field => field.ItemKind == itemKind);

    /// <summary>Ein neuer Teil ohne Antworten.</summary>
    public static object Create(ScopeKind kind) => kind switch
    {
        ScopeKind.Household => new TaxpayerProfile(),
        ScopeKind.Person => new PersonAnswers(),
        ScopeKind.Child => new ChildAnswers(),
        ScopeKind.SupportedPerson => new SupportedPersonAnswers(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>Die Einträge einer Art im Haushalt, z. B. alle Kinder.</summary>
    public static IReadOnlyList<object> Items(TaxpayerProfile profile, ScopeKind kind)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return kind switch
        {
            ScopeKind.Person => profile.Persons,
            ScopeKind.Child => profile.Children,
            ScopeKind.SupportedPerson => profile.SupportedPersons,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Der Haushalt ist keine Liste."),
        };
    }

    /// <summary>Der Teil, auf den sich ein Bezug richtet, oder <c>null</c>, wenn es den Eintrag nicht gibt.</summary>
    public static object? Entity(TaxpayerProfile profile, Scope scope)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (scope.Kind == ScopeKind.Household)
        {
            return profile;
        }

        var items = Items(profile, scope.Kind);
        return scope.Number <= items.Count ? items[scope.Number - 1] : null;
    }
}
