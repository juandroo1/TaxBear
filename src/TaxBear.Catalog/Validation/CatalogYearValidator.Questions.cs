using System.Text.Json;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Validation;

/// <summary>
/// Fragen <c>questions.yaml</c>: Eindeutigkeit, Karten, Optionen, Parameterreferenzen und Zyklen. Ob Zielfelder und
/// Felder in Bedingungen im Antwortmodell existieren und jede Regel ihre Fragen bekommt, prüft der Katalog ab Task 2.1
/// bzw. 3.1 (plan.md, Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
internal sealed partial class CatalogYearValidator
{
    private static readonly string[] ChoiceTypes = ["choice", "multi_choice"];
    private static readonly string[] NumericTypes = ["number", "amount", "year"];

    private void CheckQuestions()
    {
        if (questions?.Document is not { } document)
        {
            return;
        }

        var cards = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < document.Cards.Count; index++)
        {
            if (!cards.Add(document.Cards[index].Id))
            {
                Report(questions, $"/cards/{index}/id", $"Die ID «{document.Cards[index].Id}» kommt mehrfach vor.");
            }
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < document.Questions.Count; index++)
        {
            var question = document.Questions[index];
            var pointer = $"/questions/{index}";

            if (!ids.Add(question.Id))
            {
                Report(questions, $"{pointer}/id", $"Die ID «{question.Id}» kommt mehrfach vor.");
            }

            if (!cards.Contains(question.Card))
            {
                Report(questions, $"{pointer}/card", $"Die Fragekarte «{question.Card}» gibt es nicht.");
            }

            CheckOptions(pointer, question);
            CheckInput(pointer, question);
            if (question.ShowIf is { } condition)
            {
                CheckCondition($"{pointer}/show_if", condition);
            }
        }

        CheckCycles(document.Questions);
    }

    private void CheckOptions(string pointer, QuestionEntry question)
    {
        var isChoice = ChoiceTypes.Contains(question.Type, StringComparer.Ordinal);
        if (isChoice && question.Options is null)
        {
            Report(questions!, pointer, $"Eine Frage vom Typ {question.Type} braucht Antwortmöglichkeiten (options).");
        }
        else if (!isChoice && question.Options is not null)
        {
            Report(questions!, $"{pointer}/options", "Antwortmöglichkeiten (options) gibt es nur bei choice und multi_choice.");
        }

        var values = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < (question.Options?.Count ?? 0); index++)
        {
            if (!values.Add(question.Options![index].Value))
            {
                Report(questions!, $"{pointer}/options/{index}/value", $"Der Wert «{question.Options[index].Value}» kommt mehrfach vor.");
            }
        }
    }

    private void CheckInput(string pointer, QuestionEntry question)
    {
        if (question.Input is not { } input)
        {
            return;
        }

        if (!NumericTypes.Contains(question.Type, StringComparer.Ordinal))
        {
            Report(questions!, $"{pointer}/input", "Grenzen für Eingaben (input) gibt es nur bei number, amount und year.");
        }
        else if (input is { Min: { } min, Max: { } max } && min > max)
        {
            Report(questions!, $"{pointer}/input", "Das Minimum ist grösser als das Maximum.");
        }
    }

    private void CheckCondition(string pointer, Condition condition)
    {
        switch (condition)
        {
            case { GreaterThan: { } comparison }:
                CheckParameterReference($"{pointer}/greater_than/param", comparison.Param);
                break;
            case { LessThan: { } comparison }:
                CheckParameterReference($"{pointer}/less_than/param", comparison.Param);
                break;
            case { Any: { } any }:
                CheckCondition($"{pointer}/any/where", any.Where);
                break;
            case { Count: { } count }:
                if (count.AtLeast.ValueKind == JsonValueKind.String)
                {
                    CheckParameterReference($"{pointer}/count/at_least", count.AtLeast.GetString()!);
                }

                if (count.Where is { } where)
                {
                    CheckCondition($"{pointer}/count/where", where);
                }

                break;
            case { And: { } all }:
                for (var index = 0; index < all.Count; index++)
                {
                    CheckCondition($"{pointer}/and/{index}", all[index]);
                }

                break;
            case { Or: { } any }:
                for (var index = 0; index < any.Count; index++)
                {
                    CheckCondition($"{pointer}/or/{index}", any[index]);
                }

                break;
            case { Not: { } inner }:
                CheckCondition($"{pointer}/not", inner);
                break;
        }
    }

    /// <summary>Referenz <c>steuerhoheit:schlüssel</c> auf einen Parameter desselben Steuerjahrs.</summary>
    private void CheckParameterReference(string pointer, string reference)
    {
        var separator = reference.IndexOf(':', StringComparison.Ordinal);
        var jurisdiction = reference[..separator];
        var key = reference[(separator + 1)..];

        if (Jurisdictions is { } known && !known.ContainsKey(jurisdiction))
        {
            Report(questions!, pointer, $"Die Steuerhoheit «{jurisdiction}» fehlt in {CatalogValidator.CatalogFile}.");
        }
        else if (parameters.TryGetValue(jurisdiction, out var file)
            && file.Document is { } document
            && !document.Parameters.Any(parameter => parameter.Key == key))
        {
            Report(questions!, pointer, $"Den Parameter «{key}» gibt es in {CatalogValidator.ParametersFile(jurisdiction)} nicht.");
        }
    }

    /// <summary>Eine Frage hängt von den Fragen ab, deren Zielfeld ihre Anzeigebedingung liest. Diese Abhängigkeit darf keinen Zyklus bilden.</summary>
    private void CheckCycles(IReadOnlyList<QuestionEntry> list)
    {
        var byTarget = list
            .Select((question, index) => (question.Target, index))
            .ToLookup(pair => pair.Target, pair => pair.index, StringComparer.Ordinal);
        var dependencies = list
            .Select(question => question.ShowIf is { } condition
                ? Fields(condition).SelectMany(field => byTarget[field]).Distinct().Order().ToArray()
                : [])
            .ToArray();

        var state = new int[list.Count]; // 0 offen, 1 in Arbeit, 2 fertig
        var path = new List<int>();
        var reported = new HashSet<string>(StringComparer.Ordinal);
        for (var start = 0; start < list.Count; start++)
        {
            Visit(start);
        }

        void Visit(int node)
        {
            if (state[node] == 2)
            {
                return;
            }

            if (state[node] == 1)
            {
                var cycle = path.Skip(path.IndexOf(node)).ToList();
                var first = cycle.Min();
                if (reported.Add(string.Join(",", cycle.Order())))
                {
                    var rotated = cycle.Skip(cycle.IndexOf(first)).Concat(cycle.Take(cycle.IndexOf(first))).Append(first);
                    Report(
                        questions!,
                        $"/questions/{first}/show_if",
                        $"Die Anzeigebedingungen bilden einen Zyklus: {string.Join(" → ", rotated.Select(index => list[index].Id))}.");
                }

                return;
            }

            state[node] = 1;
            path.Add(node);
            foreach (var next in dependencies[node])
            {
                Visit(next);
            }

            path.RemoveAt(path.Count - 1);
            state[node] = 2;
        }
    }

    /// <summary>Alle Felder und Listen, die eine Bedingung liest.</summary>
    private static IEnumerable<string> Fields(Condition condition) => condition switch
    {
        { EqualsTo: { } equals } => [equals.Field],
        { In: { } values } => [values.Field],
        { GreaterThan: { } comparison } => [comparison.Field],
        { LessThan: { } comparison } => [comparison.Field],
        { Exists: { } exists } => [exists.Field],
        { Any: { } any } => [any.List, .. Fields(any.Where)],
        { Count: { } count } => [count.List, .. count.Where is { } where ? Fields(where) : []],
        { And: { } all } => all.SelectMany(Fields),
        { Or: { } any } => any.SelectMany(Fields),
        { Not: { } inner } => Fields(inner),
        _ => [],
    };
}
