using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

/// <summary>Baut die Felder eines Teils des Antwortmodells; der Teil steht so im Register nur einmal.</summary>
internal sealed class FieldFactory<TEntity>(ScopeKind owner)
    where TEntity : class
{
    /// <summary>Jahre ab 1900; ein Maximum braucht es nicht.</summary>
    private static readonly NumberLimits YearLimits = new(Minimum: 1900, Integer: true);

    public ScopeKind Owner => owner;

    public FieldDefinition YesNo(
        string name,
        string description,
        Func<TEntity, Answer<bool>> get,
        Func<TEntity, Answer<bool>, TEntity> set) =>
        new YesNoField<TEntity>(owner, name, description, get, set);

    public FieldDefinition Choice<TValue>(
        string name,
        string description,
        NameTable<TValue> names,
        Func<TEntity, Answer<TValue>> get,
        Func<TEntity, Answer<TValue>, TEntity> set)
        where TValue : struct =>
        new ChoiceField<TEntity, TValue>(owner, name, description, names, get, set);

    /// <summary>Mehrfachauswahl; eine Antwort hat mindestens <paramref name="minValues"/> Werte.</summary>
    public FieldDefinition MultiChoice<TFlags>(
        string name,
        string description,
        NameTable<TFlags> names,
        Func<TEntity, Answer<TFlags>> get,
        Func<TEntity, Answer<TFlags>, TEntity> set,
        int minValues = 0)
        where TFlags : struct, Enum =>
        new MultiChoiceField<TEntity, TFlags>(owner, name, description, names, minValues, get, set);

    /// <summary>Betrag in CHF, nie negativ.</summary>
    public FieldDefinition Amount(
        string name,
        string description,
        Func<TEntity, Answer<decimal>> get,
        Func<TEntity, Answer<decimal>, TEntity> set) =>
        new NumberField<TEntity>(owner, name, description, FieldKind.Amount, Unit.Chf, NumberLimits.NonNegative, get, set);

    /// <summary>Betrag in CHF, der auch negativ sein kann, z. B. bei einem Verlust.</summary>
    public FieldDefinition SignedAmount(
        string name,
        string description,
        Func<TEntity, Answer<decimal>> get,
        Func<TEntity, Answer<decimal>, TEntity> set) =>
        new NumberField<TEntity>(owner, name, description, FieldKind.Amount, Unit.Chf, default, get, set);

    /// <summary>Zahl mit Nachkommastellen; die Einheit nur, wenn sich das Feld mit Parametern vergleichen lässt.</summary>
    public FieldDefinition Number(
        string name,
        string description,
        Unit? unit,
        NumberLimits limits,
        Func<TEntity, Answer<decimal>> get,
        Func<TEntity, Answer<decimal>, TEntity> set) =>
        new NumberField<TEntity>(owner, name, description, FieldKind.Number, unit, limits, get, set);

    /// <summary>Ganze Zahl; die Einheit nur, wenn sich das Feld mit Parametern vergleichen lässt.</summary>
    public FieldDefinition Integer(
        string name,
        string description,
        Unit? unit,
        NumberLimits limits,
        Func<TEntity, Answer<int>> get,
        Func<TEntity, Answer<int>, TEntity> set) =>
        new IntegerField<TEntity>(owner, name, description, FieldKind.Number, unit, limits, get, set);

    public FieldDefinition Year(
        string name,
        string description,
        Func<TEntity, Answer<int>> get,
        Func<TEntity, Answer<int>, TEntity> set) =>
        new IntegerField<TEntity>(owner, name, description, FieldKind.Year, Unit.CalendarYear, YearLimits, get, set);

    public FieldDefinition List<TItem>(
        string name,
        string description,
        ScopeKind itemKind,
        int minItems,
        int? maxItems,
        Func<TEntity, IReadOnlyList<TItem>> get,
        Func<TEntity, IReadOnlyList<TItem>, TEntity> set)
        where TItem : class =>
        new ListField<TEntity, TItem>(owner, name, description, itemKind, minItems, maxItems, get, set);

    /// <summary>Berechnete ganze Zahl aus anderen Feldern desselben Teils, z. B. ein Alter.</summary>
    public FieldDefinition Derived(
        string name,
        string description,
        Unit unit,
        IReadOnlyList<string> dependsOn,
        Func<TEntity, int, Answer<int>> compute) =>
        new DerivedNumberField<TEntity>(owner, name, description, unit, dependsOn, compute);
}
