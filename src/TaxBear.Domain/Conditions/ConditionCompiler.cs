using System.Text.Json;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Conditions;

/// <summary>Fehler in einer Bedingung: JSON-Pointer innerhalb der Bedingung, mit den Namen aus questions.yaml, und Meldung.</summary>
public sealed record ConditionIssue(string Pointer, string Message);

/// <summary>Die geprüfte Bedingung oder, bei Fehlern, nur die Fehler.</summary>
public sealed record ConditionCompilation(CompiledCondition? Condition, IReadOnlyList<ConditionIssue> Issues);

/// <summary>
/// Prüft eine Anzeigebedingung gegen das Register <see cref="AnswerModel"/> und baut daraus eine auswertbare Bedingung.
/// Geprüft wird: Felder gibt es im Antwortmodell und im Zusammenhang der Frage (Felder einer Person, eines Kindes oder
/// einer unterstützten Person nur bei <c>repeat</c> oder in <c>any</c> bzw. <c>count</c> über die passende Liste);
/// Operator und Werte passen zum Feld; Zahlenvergleiche nur mit einem Parameter gleicher Einheit und die Mindestanzahl bei
/// <c>count</c> nur mit einem Parameter der Einheit <c>count</c> (Entscheidungsprotokoll vom 2026-12-11). Ob es einen
/// Parameter gibt, prüft <c>catalog validate</c>; fehlt er zur Laufzeit, ist der Vergleich unklar.
/// </summary>
public static class ConditionCompiler
{
    /// <param name="condition">Die Bedingung aus dem Katalog.</param>
    /// <param name="repeat">Bei Fragen mit <c>repeat</c> die Art des Eintrags, sonst der Haushalt.</param>
    /// <param name="unitOf">Einheit eines Parameters, <c>null</c>, wenn er fehlt; ohne Funktion entfällt die Prüfung der Einheiten.</param>
    public static ConditionCompilation Compile(
        CatalogCondition condition,
        ScopeKind repeat = ScopeKind.Household,
        Func<ParameterRef, Unit?>? unitOf = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var compiler = new Compiler(unitOf);
        var compiled = compiler.Compile(condition, string.Empty, Bit(ScopeKind.Household) | Bit(repeat));
        return compiler.Issues.Count == 0 && compiled is not null
            ? new ConditionCompilation(compiled, [])
            : new ConditionCompilation(null, compiler.Issues);
    }

    private static int Bit(ScopeKind kind) => 1 << (int)kind;

    private sealed class Compiler(Func<ParameterRef, Unit?>? unitOf)
    {
        public List<ConditionIssue> Issues { get; } = [];

        public CompiledCondition? Compile(CatalogCondition condition, string pointer, int context)
        {
            var operators = new object?[]
            {
                condition.EqualsTo, condition.In, condition.GreaterThan, condition.LessThan, condition.Exists,
                condition.Any, condition.Count, condition.And, condition.Or, condition.Not,
            };
            if (operators.Count(item => item is not null) != 1)
            {
                Report(pointer, "Eine Bedingung braucht genau einen Operator.");
                return null;
            }

            return condition switch
            {
                { EqualsTo: { } equals } => CompileEquals(equals, $"{pointer}/equals", context),
                { In: { } values } => CompileIn(values, $"{pointer}/in", context),
                { GreaterThan: { } comparison } => CompileComparison(comparison, $"{pointer}/greater_than", context, greater: true),
                { LessThan: { } comparison } => CompileComparison(comparison, $"{pointer}/less_than", context, greater: false),
                { Exists: { } exists } => Field(exists.Field, $"{pointer}/exists/field", context) is { } field ? new ExistsCondition(field) : null,
                { Any: { } any } => CompileAny(any, $"{pointer}/any", context),
                { Count: { } count } => CompileCount(count, $"{pointer}/count", context),
                { And: { } all } => CompileAll(all, $"{pointer}/and", context) is { } list ? new AndCondition(list) : null,
                { Or: { } any } => CompileAll(any, $"{pointer}/or", context) is { } list ? new OrCondition(list) : null,
                _ => Compile(condition.Not!, $"{pointer}/not", context) is { } inner ? new NotCondition(inner) : null,
            };
        }

        private EqualsCondition? CompileEquals(CatalogFieldValueCondition equals, string pointer, int context)
        {
            if (Field(equals.Field, $"{pointer}/field", context) is not { } field)
            {
                return null;
            }

            var value = equals.Value;
            switch (field.Kind)
            {
                case FieldKind.YesNo when value.ValueKind is JsonValueKind.True or JsonValueKind.False:
                    return new EqualsCondition(field, FieldValue.YesNo(value.GetBoolean()));
                case FieldKind.YesNo:
                    Report($"{pointer}/value", $"«{field.Path}» ist ja oder nein; erwartet true oder false.");
                    return null;
                case FieldKind.Choice when value.ValueKind == JsonValueKind.String && field.Values.Contains(value.GetString()!, StringComparer.Ordinal):
                    return new EqualsCondition(field, FieldValue.Choice(value.GetString()!));
                case FieldKind.Choice:
                    Report($"{pointer}/value", UnknownValue(field, value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText()));
                    return null;
                default:
                    Report($"{pointer}/field", $"equals gibt es nur bei Feldern vom Typ yes_no und choice; «{field.Path}» ist {KindName(field)}.");
                    return null;
            }
        }

        private InCondition? CompileIn(CatalogFieldValuesCondition condition, string pointer, int context)
        {
            if (Field(condition.Field, $"{pointer}/field", context) is not { } field)
            {
                return null;
            }

            if (field.Kind is not (FieldKind.Choice or FieldKind.MultiChoice))
            {
                Report($"{pointer}/field", $"in gibt es nur bei Feldern vom Typ choice und multi_choice; «{field.Path}» ist {KindName(field)}.");
                return null;
            }

            var valid = true;
            for (var index = 0; index < condition.Values.Count; index++)
            {
                if (!field.Values.Contains(condition.Values[index], StringComparer.Ordinal))
                {
                    Report($"{pointer}/values/{index}", UnknownValue(field, condition.Values[index]));
                    valid = false;
                }
            }

            return valid ? new InCondition(field, condition.Values) : null;
        }

        private ComparisonCondition? CompileComparison(CatalogComparisonCondition comparison, string pointer, int context, bool greater)
        {
            var field = Field(comparison.Field, $"{pointer}/field", context);
            var reference = Parameter(comparison.Param, $"{pointer}/param");
            if (field is null || reference is null)
            {
                return null;
            }

            var name = greater ? "greater_than" : "less_than";
            if (!field.IsNumeric)
            {
                Report($"{pointer}/field", $"{name} gibt es nur bei Zahlen, Beträgen und Jahren (number, amount, year); «{field.Path}» ist {KindName(field)}.");
                return null;
            }

            if (field.Unit is not { } unit)
            {
                Report($"{pointer}/field", $"«{field.Path}» hat keine Einheit und lässt sich mit keinem Parameter vergleichen.");
                return null;
            }

            if (unitOf?.Invoke(reference.Value) is { } parameterUnit && parameterUnit != unit)
            {
                Report(
                    $"{pointer}/param",
                    $"Der Parameter {reference} hat die Einheit {Units.Names.NameOf(parameterUnit)}, das Feld «{field.Path}» die Einheit {Units.Names.NameOf(unit)}; verglichen wird nur bei gleicher Einheit.");
                return null;
            }

            return new ComparisonCondition(field, reference.Value, greater);
        }

        private AnyCondition? CompileAny(CatalogListCondition any, string pointer, int context)
        {
            if (List(any.List, $"{pointer}/list", context) is not { } list)
            {
                return null;
            }

            return Compile(any.Where, $"{pointer}/where", context | Bit(list.ItemKind!.Value)) is { } where ? new AnyCondition(list, where) : null;
        }

        private CountCondition? CompileCount(CatalogCountCondition count, string pointer, int context)
        {
            var list = List(count.List, $"{pointer}/list", context);
            decimal? atLeast = null;
            ParameterRef? parameter = null;
            switch (count.AtLeast.ValueKind)
            {
                case JsonValueKind.Number when count.AtLeast.TryGetInt32(out var number) && number >= 0:
                    atLeast = number;
                    break;
                case JsonValueKind.String:
                    parameter = Parameter(count.AtLeast.GetString()!, $"{pointer}/at_least");
                    if (parameter is { } reference && unitOf?.Invoke(reference) is { } unit && unit != Unit.Count)
                    {
                        Report(
                            $"{pointer}/at_least",
                            $"Die Mindestanzahl braucht einen Parameter mit der Einheit count; {reference} hat die Einheit {Units.Names.NameOf(unit)}.");
                        parameter = null;
                    }

                    break;
                default:
                    Report($"{pointer}/at_least", "Die Mindestanzahl ist eine ganze Zahl oder ein Verweis auf einen Parameter wie be:schluessel.");
                    break;
            }

            if (list is null)
            {
                return null;
            }

            CompiledCondition? where = null;
            if (count.Where is { } condition && (where = Compile(condition, $"{pointer}/where", context | Bit(list.ItemKind!.Value))) is null)
            {
                return null;
            }

            return atLeast is not null || parameter is not null ? new CountCondition(list, where, atLeast, parameter) : null;
        }

        private List<CompiledCondition>? CompileAll(IReadOnlyList<CatalogCondition> conditions, string pointer, int context)
        {
            var compiled = new List<CompiledCondition>();
            var valid = true;
            for (var index = 0; index < conditions.Count; index++)
            {
                if (Compile(conditions[index], $"{pointer}/{index}", context) is { } condition)
                {
                    compiled.Add(condition);
                }
                else
                {
                    valid = false;
                }
            }

            return valid ? compiled : null;
        }

        private FieldDefinition? Field(string path, string pointer, int context)
        {
            var field = AnswerModel.Find(path);
            if (field is null)
            {
                Report(pointer, $"Das Feld «{path}» gibt es im Antwortmodell nicht.");
                return null;
            }

            if ((context & Bit(field.Owner)) == 0)
            {
                var owner = ScopeKinds.Names.NameOf(field.Owner);
                Report(
                    pointer,
                    $"Das Feld «{path}» gibt es hier nicht: Felder von {owner} nur bei Fragen mit repeat: {owner} oder in any bzw. count über {AnswerModel.ListOf(field.Owner)!.Path}.");
                return null;
            }

            return field;
        }

        private FieldDefinition? List(string path, string pointer, int context)
        {
            var field = Field(path, pointer, context);
            if (field is { Kind: not FieldKind.List })
            {
                Report(pointer, $"«{path}» ist keine Liste; any und count gibt es nur bei Listen.");
                return null;
            }

            return field;
        }

        private ParameterRef? Parameter(string text, string pointer)
        {
            if (ParameterRef.TryParse(text, out var reference))
            {
                return reference;
            }

            Report(pointer, $"«{text}» ist kein Verweis auf einen Parameter wie be:schluessel.");
            return null;
        }

        private void Report(string pointer, string message) => Issues.Add(new ConditionIssue(pointer, message));

        private static string UnknownValue(FieldDefinition field, string value) =>
            $"Den Wert «{value}» gibt es bei «{field.Path}» nicht. Erlaubt: {string.Join(", ", field.Values)}.";

        private static string KindName(FieldDefinition field) => FieldKinds.Names.NameOf(field.Kind);
    }
}
