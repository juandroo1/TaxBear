namespace TaxBear.Domain.Answers;

/// <summary>
/// Register aller Felder des Antwortmodells (plan.md, Abschnitt 3, «Antworten»). Fragen, Bedingungen und Fallbeispiele
/// greifen nur über dieses Register auf Antworten zu, ohne Reflection. Die Felder stehen je Teil in einer eigenen Datei;
/// die Liste aller Felder mit Art, Werten, Einheit und Grenzen steht in <c>tests/cases/README.md</c>. Die Beschreibungen
/// sind für die Fallbeispiele gedacht, nicht für Nutzer.
/// </summary>
public static partial class AnswerModel
{
    /// <summary>Alle Felder, je Teil in fester Reihenfolge: Haushalt, Person, Kind, unterstützte Person.</summary>
    public static IReadOnlyList<FieldDefinition> Fields { get; } =
        [.. HouseholdFields(), .. PersonFields(), .. ChildFields(), .. SupportedPersonFields()];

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
