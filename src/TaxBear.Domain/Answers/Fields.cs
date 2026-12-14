using System.Runtime.CompilerServices;

using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

// Felder je Art. Gelesen und geschrieben wird über Funktionen, die das Register angibt, ohne Reflection.

internal static class AnswerValues
{
    public static FieldValue From<T>(Answer<T> answer, Func<T, FieldValue> convert)
        where T : struct => answer.State switch
        {
            AnswerState.Answered => convert(answer.Value),
            AnswerState.Unknown => FieldValue.Unknown,
            _ => FieldValue.NotAsked,
        };

    public static Answer<T> To<T>(FieldValue value, Func<FieldValue, T> convert)
        where T : struct => value.State switch
        {
            AnswerState.Answered => Answer.Of(convert(value)),
            AnswerState.Unknown => Answer<T>.Unknown,
            _ => Answer<T>.NotAsked,
        };
}

internal sealed class YesNoField<TEntity>(
    ScopeKind owner,
    string name,
    string description,
    Func<TEntity, Answer<bool>> get,
    Func<TEntity, Answer<bool>, TEntity> set)
    : FieldDefinition(owner, name, FieldKind.YesNo, description)
    where TEntity : class
{
    public override FieldValue Read(object entity, int taxYear) => AnswerValues.From(get((TEntity)entity), FieldValue.YesNo);

    public override object Write(object entity, FieldValue value) =>
        set((TEntity)entity, AnswerValues.To(value, static field => field.AsYesNo()));
}

internal sealed class ChoiceField<TEntity, TValue>(
    ScopeKind owner,
    string name,
    string description,
    NameTable<TValue> names,
    Func<TEntity, Answer<TValue>> get,
    Func<TEntity, Answer<TValue>, TEntity> set)
    : FieldDefinition(owner, name, FieldKind.Choice, description)
    where TEntity : class
    where TValue : struct
{
    public override IReadOnlyList<string> Values => names.Names;

    public override FieldValue Read(object entity, int taxYear) =>
        AnswerValues.From(get((TEntity)entity), value => FieldValue.Choice(names.NameOf(value)));

    public override object Write(object entity, FieldValue value) =>
        set((TEntity)entity, AnswerValues.To(value, field => names.Parse(field.AsChoice())));
}

/// <summary>
/// Mehrfachauswahl als Flags-Enum mit <see cref="int"/> als Basistyp; die Namen gelten für die einzelnen Flags. Eine
/// Antwort hat mindestens <see cref="MinValues"/> Werte.
/// </summary>
internal sealed class MultiChoiceField<TEntity, TFlags>
    : FieldDefinition
    where TEntity : class
    where TFlags : struct, Enum
{
    private readonly NameTable<TFlags> names;
    private readonly int minValues;
    private readonly Func<TEntity, Answer<TFlags>> get;
    private readonly Func<TEntity, Answer<TFlags>, TEntity> set;

    public MultiChoiceField(
        ScopeKind owner,
        string name,
        string description,
        NameTable<TFlags> names,
        int minValues,
        Func<TEntity, Answer<TFlags>> get,
        Func<TEntity, Answer<TFlags>, TEntity> set)
        : base(owner, name, FieldKind.MultiChoice, description)
    {
        if (Unsafe.SizeOf<TFlags>() != sizeof(int))
        {
            throw new ArgumentException($"{typeof(TFlags).Name} braucht int als Basistyp.", nameof(names));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(minValues);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minValues, names.Names.Count);
        this.names = names;
        this.minValues = minValues;
        this.get = get;
        this.set = set;
    }

    public override IReadOnlyList<string> Values => names.Names;

    public override int MinValues => minValues;

    public override FieldValue Read(object entity, int taxYear) =>
        AnswerValues.From(get((TEntity)entity), flags =>
        {
            var bits = Unsafe.BitCast<TFlags, int>(flags);
            return FieldValue.MultiChoice([.. names.Values.Where(flag => (bits & Unsafe.BitCast<TFlags, int>(flag)) != 0).Select(names.NameOf)]);
        });

    public override object Write(object entity, FieldValue value) =>
        set((TEntity)entity, AnswerValues.To(value, field =>
        {
            var selected = field.AsMultiChoice();
            if (selected.Count < minValues)
            {
                throw new ArgumentException($"{Path} braucht mindestens {minValues} Wert.", nameof(value));
            }

            return Unsafe.BitCast<int, TFlags>(selected.Aggregate(0, (bits, name) => bits | Unsafe.BitCast<TFlags, int>(names.Parse(name))));
        }));
}

/// <summary>Zahl mit Nachkommastellen oder Betrag in CHF, innerhalb der Grenzen des Feldes.</summary>
internal sealed class NumberField<TEntity>(
    ScopeKind owner,
    string name,
    string description,
    FieldKind kind,
    Unit? unit,
    NumberLimits limits,
    Func<TEntity, Answer<decimal>> get,
    Func<TEntity, Answer<decimal>, TEntity> set)
    : FieldDefinition(owner, name, kind, description)
    where TEntity : class
{
    public override Unit? Unit => unit;

    public override NumberLimits Limits => limits;

    public override FieldValue Read(object entity, int taxYear) => AnswerValues.From(get((TEntity)entity), FieldValue.Number);

    public override object Write(object entity, FieldValue value) =>
        set((TEntity)entity, AnswerValues.To(value, field => NumberFields.Checked(this, field.AsNumber())));
}

/// <summary>Ganze Zahl oder Jahr, innerhalb der Grenzen des Feldes.</summary>
internal sealed class IntegerField<TEntity>(
    ScopeKind owner,
    string name,
    string description,
    FieldKind kind,
    Unit? unit,
    NumberLimits limits,
    Func<TEntity, Answer<int>> get,
    Func<TEntity, Answer<int>, TEntity> set)
    : FieldDefinition(owner, name, kind, description)
    where TEntity : class
{
    public override Unit? Unit => unit;

    public override NumberLimits Limits => limits with { Integer = true };

    public override FieldValue Read(object entity, int taxYear) => AnswerValues.From(get((TEntity)entity), static number => FieldValue.Number(number));

    public override object Write(object entity, FieldValue value) =>
        set((TEntity)entity, AnswerValues.To(value, field => (int)NumberFields.Checked(this, field.AsNumber())));
}

internal static class NumberFields
{
    /// <summary>Der Wert, wenn er in den Grenzen des Feldes liegt; sonst ein Fehler.</summary>
    public static decimal Checked(FieldDefinition field, decimal value) => field.Limits.Contains(value)
        ? value
        : throw new ArgumentException($"{field.Path} erwartet {field.Limits.Describe(field.Kind)}, nicht {NumberLimits.Format(value)}.", nameof(value));
}

internal sealed class ListField<TEntity, TItem>(
    ScopeKind owner,
    string name,
    string description,
    ScopeKind itemKind,
    int minItems,
    int? maxItems,
    Func<TEntity, IReadOnlyList<TItem>> get,
    Func<TEntity, IReadOnlyList<TItem>, TEntity> set)
    : FieldDefinition(owner, name, FieldKind.List, description)
    where TEntity : class
    where TItem : class
{
    public override ScopeKind? ItemKind => itemKind;

    public override int MinItems => minItems;

    public override int? MaxItems => maxItems;

    public override FieldValue Read(object entity, int taxYear) => FieldValue.Items(get((TEntity)entity));

    public override object Write(object entity, FieldValue value) =>
        set((TEntity)entity, value.State == AnswerState.Answered ? [.. value.AsItems().Cast<TItem>()] : []);
}

/// <summary>Berechnete ganze Zahl, z. B. das Alter im Steuerjahr.</summary>
internal sealed class DerivedNumberField<TEntity>(
    ScopeKind owner,
    string name,
    string description,
    Unit unit,
    IReadOnlyList<string> dependsOn,
    Func<TEntity, int, Answer<int>> compute)
    : FieldDefinition(owner, name, FieldKind.Number, description)
    where TEntity : class
{
    public override Unit? Unit => unit;

    public override bool IsDerived => true;

    public override IReadOnlyList<string> DependsOn => dependsOn;

    public override FieldValue Read(object entity, int taxYear) =>
        AnswerValues.From(compute((TEntity)entity, taxYear), static value => FieldValue.Number(value));

    public override object Write(object entity, FieldValue value) =>
        throw new InvalidOperationException($"Das Feld {Path} wird berechnet und lässt sich nicht setzen.");
}
