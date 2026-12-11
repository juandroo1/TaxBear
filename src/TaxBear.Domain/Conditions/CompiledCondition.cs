using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Conditions;

/// <summary>
/// Eine geprüfte Anzeigebedingung aus questions.yaml (plan.md, Abschnitt 3, «Fragen»), erstellt von
/// <see cref="ConditionCompiler"/>. Wertet dreiwertig aus: «nicht gefragt» ergibt nicht erfüllt, «weiss nicht» unklar,
/// ebenso ein Vergleich mit einem fehlenden Parameter (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
public abstract class CompiledCondition
{
    private protected CompiledCondition()
    {
    }

    /// <summary>
    /// Wertet die Bedingung für den Haushalt aus oder, bei Fragen mit <c>repeat</c>, für den Eintrag, auf den
    /// <paramref name="scope"/> zeigt, z. B. <c>child:2</c>.
    /// </summary>
    public Truth Evaluate(TaxpayerProfile profile, TaxYearParameters parameters, Scope scope)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(parameters);

        var bindings = new Bindings(profile, parameters);
        if (scope.Kind != ScopeKind.Household)
        {
            bindings.Bind(scope.Kind, AnswerModel.Entity(profile, scope)
                ?? throw new ArgumentOutOfRangeException(nameof(scope), scope, "Diesen Eintrag gibt es im Profil nicht."));
        }

        return Evaluate(bindings);
    }

    internal abstract Truth Evaluate(Bindings bindings);

    /// <summary>Die Teile, die gerade ausgewertet werden: der Haushalt und je Art der aktuelle Eintrag.</summary>
    internal sealed class Bindings(TaxpayerProfile profile, TaxYearParameters parameters)
    {
        private readonly object?[] entities = [profile, null, null, null];

        public TaxYearParameters Parameters { get; } = parameters;

        public object? Bind(ScopeKind kind, object? entity)
        {
            var previous = entities[(int)kind];
            entities[(int)kind] = entity;
            return previous;
        }

        public FieldValue Read(FieldDefinition field) =>
            field.Read(
                entities[(int)field.Owner] ?? throw new InvalidOperationException($"Für «{field.Path}» fehlt ein Bezug {ScopeKinds.Names.NameOf(field.Owner)}."),
                Parameters.TaxYear);
    }
}

internal sealed class EqualsCondition(FieldDefinition field, FieldValue expected) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var value = bindings.Read(field);
        return value.State switch
        {
            AnswerState.Answered => TruthLogic.Of(value == expected),
            AnswerState.Unknown => Truth.Unknown,
            _ => Truth.False,
        };
    }
}

internal sealed class InCondition(FieldDefinition field, IReadOnlyList<string> values) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var value = bindings.Read(field);
        return value.State switch
        {
            AnswerState.Answered when field.Kind == FieldKind.MultiChoice =>
                TruthLogic.Of(value.AsMultiChoice().Any(name => values.Contains(name, StringComparer.Ordinal))),
            AnswerState.Answered => TruthLogic.Of(values.Contains(value.AsChoice(), StringComparer.Ordinal)),
            AnswerState.Unknown => Truth.Unknown,
            _ => Truth.False,
        };
    }
}

internal sealed class ComparisonCondition(FieldDefinition field, ParameterRef parameter, bool greater) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var value = bindings.Read(field);
        if (value.State != AnswerState.Answered)
        {
            return value.State == AnswerState.Unknown ? Truth.Unknown : Truth.False;
        }

        if (bindings.Parameters.Number(parameter) is not { } limit)
        {
            return Truth.Unknown;
        }

        return TruthLogic.Of(greater ? value.AsNumber() > limit : value.AsNumber() < limit);
    }
}

internal sealed class ExistsCondition(FieldDefinition field) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var value = bindings.Read(field);
        return field.Kind == FieldKind.List
            ? TruthLogic.Of(value.AsItems().Count > 0)
            : value.State switch
            {
                AnswerState.Answered => Truth.True,
                AnswerState.Unknown => Truth.Unknown,
                _ => Truth.False,
            };
    }
}

internal sealed class AnyCondition(FieldDefinition list, CompiledCondition where) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var kind = list.ItemKind!.Value;
        var result = Truth.False;
        var previous = bindings.Bind(kind, null);
        foreach (var item in bindings.Read(list).AsItems())
        {
            bindings.Bind(kind, item);
            result = result.Or(where.Evaluate(bindings));
            if (result == Truth.True)
            {
                break;
            }
        }

        bindings.Bind(kind, previous);
        return result;
    }
}

/// <summary>Die Mindestanzahl ist 2 oder ein Parameter mit der Einheit <c>count</c>.</summary>
internal sealed class CountCondition(FieldDefinition list, CompiledCondition? where, decimal? atLeast, ParameterRef? parameter) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        if ((atLeast ?? bindings.Parameters.Number(parameter!.Value)) is not { } minimum)
        {
            return Truth.Unknown;
        }

        var kind = list.ItemKind!.Value;
        var fulfilled = 0;
        var unclear = 0;
        var previous = bindings.Bind(kind, null);
        foreach (var item in bindings.Read(list).AsItems())
        {
            bindings.Bind(kind, item);
            switch (where?.Evaluate(bindings) ?? Truth.True)
            {
                case Truth.True:
                    fulfilled++;
                    break;
                case Truth.Unknown:
                    unclear++;
                    break;
            }
        }

        bindings.Bind(kind, previous);
        return fulfilled >= minimum ? Truth.True
            : fulfilled + unclear >= minimum ? Truth.Unknown
            : Truth.False;
    }
}

internal sealed class AndCondition(IReadOnlyList<CompiledCondition> conditions) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var result = Truth.True;
        foreach (var condition in conditions)
        {
            result = result.And(condition.Evaluate(bindings));
            if (result == Truth.False)
            {
                break;
            }
        }

        return result;
    }
}

internal sealed class OrCondition(IReadOnlyList<CompiledCondition> conditions) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings)
    {
        var result = Truth.False;
        foreach (var condition in conditions)
        {
            result = result.Or(condition.Evaluate(bindings));
            if (result == Truth.True)
            {
                break;
            }
        }

        return result;
    }
}

internal sealed class NotCondition(CompiledCondition inner) : CompiledCondition
{
    internal override Truth Evaluate(Bindings bindings) => inner.Evaluate(bindings).Not();
}
