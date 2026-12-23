using System.Text.Json;

using TaxBear.Catalog.Model;
using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Conditions;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;

namespace TaxBear.Catalog.Validation;

/// <summary>
/// Fragen <c>questions.yaml</c>: Eindeutigkeit, Karten, Optionen, Zielfelder im Antwortmodell, Anzeigebedingungen,
/// Parameterreferenzen, Zyklen und die Enden des Fragebogens. Sind die Fragen sonst fehlerfrei, prüft der Katalog den
/// Ablauf, wie ihn der Fragebogen nutzt, und ob jede Regel ihre Fragen bekommt (Task 3.1; Entscheidungsprotokoll vom
/// 2026-12-14).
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

        var before = issues.Issues.Count;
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
            CheckTarget(pointer, question);
            if (question.ShowIf is { } condition)
            {
                CheckCondition($"{pointer}/show_if", condition);
                CompileCondition($"{pointer}/show_if", question, condition);
            }
        }

        CheckCycles(document.Questions);
        CheckExits(document.Exits ?? [], cards);

        if (issues.Issues.Count == before)
        {
            CheckFlow(document);
        }
    }

    /// <summary>
    /// Enden des Fragebogens (AK-2.7): eindeutige ID, vorhandene Karte, eine Bedingung zum Haushalt wie bei den Fragen und
    /// eine Quelle aus dem Register, auf deren offizielle Information der Hinweis verlinkt.
    /// </summary>
    private void CheckExits(IReadOnlyList<ExitEntry> exits, HashSet<string> cards)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < exits.Count; index++)
        {
            var exit = exits[index];
            var pointer = $"/exits/{index}";
            if (!ids.Add(exit.Id))
            {
                Report(questions!, $"{pointer}/id", $"Die ID «{exit.Id}» kommt mehrfach vor.");
            }

            if (!cards.Contains(exit.Card))
            {
                Report(questions!, $"{pointer}/card", $"Die Fragekarte «{exit.Card}» gibt es nicht.");
            }

            CheckCondition($"{pointer}/condition", exit.Condition);
            foreach (var issue in ConditionCompiler.Compile(CatalogExport.ShowIf(exit.Condition), ScopeKind.Household, UnitOf).Issues)
            {
                Report(questions!, $"{pointer}/condition{issue.Pointer}", issue.Message);
            }

            ResolveSource(questions!, $"{pointer}/source/source", exit.Source.Source, [.. Jurisdictions?.Keys ?? []]);
        }
    }

    /// <summary>
    /// Ablauf und Abdeckung, so wie der Fragebogen sie nutzt (<see cref="QuestionFlow"/>): je Karte dasselbe
    /// <c>repeat</c>, Bedingungen nur auf Felder früherer Fragen, Enden nach Karten zum Haushalt; jedes Eingabefeld der
    /// Regeln mit einem Abzug in deductions.yaml setzt eine Frage, und jede Frage dient einer Regel, einer Bedingung oder
    /// einem Ende.
    /// </summary>
    private void CheckFlow(QuestionsDocument document)
    {
        var compilation = QuestionFlow.Compile(
            [.. document.Cards.Select(CatalogExport.Card)],
            [.. document.Questions.Select(CatalogExport.Question)],
            [.. (document.Exits ?? []).Select(CatalogExport.Exit)],
            UnitOf);
        foreach (var issue in compilation.Issues)
        {
            Report(questions!, issue.Pointer, issue.Message);
        }

        if (compilation.Flow is not { } flow || deductions?.Document is not { } offered)
        {
            // Ohne gültige Abzüge ist unklar, welche Regeln gelten; deren Fehler sind schon gemeldet.
            return;
        }

        var parameters = offered.Deductions
            .GroupBy(deduction => deduction.Id, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyCollection<ParameterRef>)[.. group.SelectMany(deduction => deduction.Jurisdictions)
                    .SelectMany(pair => (pair.Value.Parameters ?? []).Select(key => new ParameterRef(new JurisdictionId(pair.Key), key)))],
                StringComparer.Ordinal);
        foreach (var issue in flow.CheckCoverage(rules
            .Where(rule => parameters.ContainsKey(rule.Id))
            .Select(rule => (rule.Id, rule.InputFieldsIn(parameters[rule.Id])))))
        {
            Report(questions!, issue.Pointer, issue.Message);
        }
    }

    /// <summary>
    /// Das Zielfeld gibt es im Antwortmodell, es wird nicht berechnet, und Typ, <c>repeat</c>, Antwortmöglichkeiten und
    /// «Weiss nicht» passen dazu (Entscheidungsprotokoll vom 2026-12-11).
    /// </summary>
    private void CheckTarget(string pointer, QuestionEntry question)
    {
        if (AnswerModel.Find(question.Target) is not { } field)
        {
            Report(questions!, $"{pointer}/target", $"Das Zielfeld «{question.Target}» gibt es im Antwortmodell nicht.");
            return;
        }

        if (field.IsDerived)
        {
            Report(questions!, $"{pointer}/target", $"Das Feld «{field.Path}» wird aus {string.Join(", ", field.DependsOn)} berechnet; eine Frage kann es nicht setzen.");
            return;
        }

        var kind = FieldKinds.Names.NameOf(field.Kind);
        if (question.Type != kind)
        {
            Report(questions!, $"{pointer}/type", $"Das Zielfeld «{field.Path}» ist {kind}; die Frage hat den Typ {question.Type}.");
        }
        else if (field.IsNumeric && question.Input is { } input)
        {
            CheckInputLimits(pointer, field, input);
        }

        var owner = ScopeKinds.Names.NameOf(field.Owner);
        if (field.Owner == ScopeKind.Household && question.Repeat is not null)
        {
            Report(questions!, $"{pointer}/repeat", $"Das Zielfeld «{field.Path}» gehört zum Haushalt; die Frage hat kein repeat.");
        }
        else if (field.Owner != ScopeKind.Household && question.Repeat != owner)
        {
            Report(
                questions!,
                question.Repeat is null ? pointer : $"{pointer}/repeat",
                $"Das Zielfeld «{field.Path}» gehört zu {owner}; die Frage braucht repeat: {owner}.");
        }

        if (field.Kind is FieldKind.Choice or FieldKind.MultiChoice)
        {
            for (var index = 0; index < (question.Options?.Count ?? 0); index++)
            {
                var value = question.Options![index].Value;
                if (!field.Values.Contains(value, StringComparer.Ordinal))
                {
                    Report(
                        questions!,
                        $"{pointer}/options/{index}/value",
                        $"Den Wert «{value}» gibt es bei «{field.Path}» nicht. Erlaubt: {string.Join(", ", field.Values)}.");
                }
            }
        }

        if (field.Kind == FieldKind.List && question.AllowUnknown == true)
        {
            Report(questions!, $"{pointer}/allow_unknown", "Bei einer Liste gibt es kein «Weiss nicht»; ohne Einträge ist sie leer.");
        }
    }

    /// <summary>
    /// Die Grenzen der Eingabe liegen in den Grenzen des Zielfelds: Eine Frage darf sie enger fassen, aber keinen Wert
    /// zulassen, den das Antwortmodell ablehnt (Entscheidungsprotokoll vom 2026-12-12).
    /// </summary>
    private void CheckInputLimits(string pointer, FieldDefinition field, InputBounds input)
    {
        foreach (var (name, bound) in new[] { ("min", input.Min), ("max", input.Max) })
        {
            if (bound is { } value && !field.Limits.Contains(value))
            {
                Report(
                    questions!,
                    $"{pointer}/input/{name}",
                    $"Die Grenze {name}: {NumberLimits.Format(value)} passt nicht zum Zielfeld «{field.Path}»; es erwartet {field.Limits.Describe(field.Kind)}.");
            }
        }
    }

    /// <summary>
    /// Felder, Operatoren, Werte und Einheiten der Anzeigebedingung, so wie der Fragebogen sie auswertet
    /// (<see cref="ConditionCompiler"/>). Den Zusammenhang gibt <c>repeat</c> der Frage vor.
    /// </summary>
    private void CompileCondition(string pointer, QuestionEntry question, Condition condition)
    {
        var repeat = question.Repeat is { } name && ScopeKinds.Names.TryParse(name, out var kind) ? kind : ScopeKind.Household;
        var compilation = ConditionCompiler.Compile(CatalogExport.ShowIf(condition), repeat, UnitOf);
        foreach (var issue in compilation.Issues)
        {
            Report(questions!, pointer + issue.Pointer, issue.Message);
        }
    }

    /// <summary>Einheit eines Parameters desselben Steuerjahrs; <c>null</c>, wenn es ihn nicht gibt (das meldet <see cref="CheckParameterReference"/>).</summary>
    private Unit? UnitOf(ParameterRef reference) =>
        parameters.TryGetValue(reference.Jurisdiction.Value, out var file)
            && file.Document?.Parameters.FirstOrDefault(parameter => parameter.Key == reference.Key) is { } parameter
            && Units.Names.TryParse(parameter.Unit, out var unit)
            ? unit
            : null;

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

    /// <summary>Alle Felder und Listen, die eine Bedingung liest; bei berechneten Feldern auch die Felder, aus denen sie entstehen.</summary>
    private static IEnumerable<string> Fields(Condition condition) => (condition switch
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
    }).SelectMany(WithSources);

    private static IEnumerable<string> WithSources(string field) =>
        AnswerModel.Find(field) is { IsDerived: true } derived ? [field, .. derived.DependsOn.SelectMany(WithSources)] : [field];
}
