using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Conditions;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Questionnaire;

/// <summary>Fehler im Ablauf des Fragebogens: JSON-Pointer in questions.yaml und Meldung.</summary>
public sealed record QuestionFlowIssue(string Pointer, string Message);

/// <summary>Der geprüfte Ablauf oder, bei Fehlern, nur die Fehler.</summary>
public sealed record QuestionFlowCompilation(QuestionFlow? Flow, IReadOnlyList<QuestionFlowIssue> Issues);

/// <summary>Eine Frage im Ablauf: ihre Stelle in questions.yaml, die Frage aus dem Katalog, ihr Zielfeld und die geprüfte Anzeigebedingung.</summary>
public sealed record FlowQuestion(int Index, CatalogQuestion Question, FieldDefinition Target, CompiledCondition? ShowIf);

/// <summary>Ein Ende des Fragebogens (AK-2.7): seine Stelle in questions.yaml, das Ende aus dem Katalog und die geprüfte Bedingung.</summary>
public sealed record FlowExit(int Index, CatalogExit Exit, CompiledCondition Condition);

/// <summary>
/// Ein Thema einer Themenwahl (Task 3.2): die Ja/Nein-Frage, die als Kästchen erscheint, und ihre Folgefragen. Sie stehen
/// direkt nach dem Thema und lesen von der Karte nur Antworten des Themas und seiner Folgefragen.
/// </summary>
public sealed record FlowTopic(FlowQuestion Question, IReadOnlyList<FlowQuestion> FollowUps);

/// <summary>
/// Eine Fragekarte im Ablauf. <see cref="Repeat"/> ist der Haushalt oder die Art der Einträge, für die die Karte je einmal
/// kommt; nach der Karte prüft der Fragebogen die <see cref="Exits"/>.
/// </summary>
public sealed record FlowCard(CatalogQuestionCard Card, ScopeKind Repeat, IReadOnlyList<FlowQuestion> Questions, IReadOnlyList<FlowExit> Exits)
{
    /// <summary>
    /// Bei einer Themenwahl (<see cref="CatalogQuestionCard.Topics"/>) die Themen in ihrer Reihenfolge, sonst leer. Fragen
    /// der Karte, die zu keinem Thema gehören, stehen nach allen Themen.
    /// </summary>
    public IReadOnlyList<FlowTopic> Topics { get; init; } = [];
}

/// <summary>Eine Karte, wie die Person sie sieht: für den Haushalt oder einen Eintrag, nur mit den sichtbaren Fragen.</summary>
public sealed record VisibleCard(FlowCard Card, Scope Scope, IReadOnlyList<FlowQuestion> Questions);

/// <summary>
/// Ein Durchgang durch den Fragebogen: die sichtbaren Karten in ihrer Reihenfolge, das Ende, falls TaxBear nicht passt, und
/// das Profil für die Regeln. Es enthält nur die Antworten auf sichtbare Fragen; alle anderen sind «nicht gefragt», auch
/// wenn die Person sie früher gegeben hat (Entscheidungsprotokoll vom 2026-12-14).
/// </summary>
public sealed record QuestionWalk(IReadOnlyList<VisibleCard> Cards, FlowExit? Exit, TaxpayerProfile Profile);

/// <summary>
/// Der Fragebogen eines Steuerjahrs (plan.md, Abschnitt 3, «Fragen»; Task 3.1). Die Karten kommen in der Reihenfolge von
/// questions.yaml, die Fragen einer Karte ebenso. Aufeinanderfolgende Karten mit demselben <c>repeat</c> bilden einen
/// Block, der je Person, Kind bzw. unterstützte Person einmal durchläuft. Eine Frage erscheint, wenn ihre Anzeigebedingung
/// nicht «nicht erfüllt» ist, also auch, wenn sie unklar ist; ein Ende nur, wenn seine Bedingung erfüllt ist. Bedingungen
/// lesen nur Felder früherer Fragen. Die Zahl der Personen fragt TaxBear nicht: Sie folgt aus dem Zivilstand
/// (Entscheidungsprotokoll vom 2026-12-14).
/// </summary>
public sealed class QuestionFlow
{
    private const string MaritalStatusPath = "household.marital_status";
    private const string PersonsPath = "household.persons";

    private QuestionFlow(IReadOnlyList<FlowCard> cards)
    {
        Cards = cards;
    }

    /// <summary>Die Karten in der Reihenfolge von questions.yaml.</summary>
    public IReadOnlyList<FlowCard> Cards { get; }

    /// <summary>Alle Fragen in der Reihenfolge des Ablaufs.</summary>
    public IEnumerable<FlowQuestion> Questions => Cards.SelectMany(card => card.Questions);

    /// <summary>Alle Enden in der Reihenfolge des Ablaufs.</summary>
    public IEnumerable<FlowExit> Exits => Cards.SelectMany(card => card.Exits);

    /// <summary>Eine Person, bei Ehepaaren zwei, auch mit je eigenem Haushalt (Entscheidungsprotokoll vom 2026-12-14).</summary>
    public static int PersonCount(TaxpayerProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return profile.MaritalStatus == Answer.Of(MaritalStatus.Married) ? 2 : 1;
    }

    /// <summary>Prüft Karten, Fragen und Enden des Katalogs; die Einheiten der Parameter kommen aus dem Katalog.</summary>
    public static QuestionFlowCompilation Compile(TaxYearCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        return Compile(catalog.Cards, catalog.Questions, catalog.Exits, UnitOf);

        Unit? UnitOf(ParameterRef reference) =>
            catalog.Parameters.TryGetValue(reference.Jurisdiction.Value, out var list)
                && list.FirstOrDefault(parameter => parameter.Key == reference.Key) is { } parameter
                && Units.Names.TryParse(parameter.Unit, out var unit)
                ? unit
                : null;
    }

    /// <summary>
    /// Prüft Karten, Fragen und Enden: Karten und Zielfelder gibt es, Typ und <c>repeat</c> passen zum Feld, alle Fragen
    /// einer Karte haben dasselbe <c>repeat</c>, jede Karte hat Fragen, Bedingungen lassen sich auswerten und lesen nur
    /// Felder früherer Fragen, und Enden folgen auf eine Karte zum Haushalt.
    /// </summary>
    /// <param name="unitOf">Einheit eines Parameters, <c>null</c>, wenn er fehlt; ohne Funktion entfällt die Prüfung der Einheiten.</param>
    public static QuestionFlowCompilation Compile(
        IReadOnlyList<CatalogQuestionCard> cards,
        IReadOnlyList<CatalogQuestion> questions,
        IReadOnlyList<CatalogExit> exits,
        Func<ParameterRef, Unit?>? unitOf = null)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(exits);

        var issues = new List<QuestionFlowIssue>();
        var cardIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < cards.Count; index++)
        {
            if (!cardIndex.TryAdd(cards[index].Id, index))
            {
                issues.Add(new($"/cards/{index}/id", $"Die ID «{cards[index].Id}» kommt mehrfach vor."));
            }
        }

        var members = cards.Select(_ => new List<FlowQuestion>()).ToArray();
        for (var index = 0; index < questions.Count; index++)
        {
            if (CompileQuestion(index, questions[index], cardIndex, unitOf, issues) is { } question)
            {
                members[cardIndex[question.Question.Card]].Add(question);
            }
        }

        var repeats = new ScopeKind[cards.Count];
        for (var index = 0; index < cards.Count; index++)
        {
            var owners = members[index].Select(question => question.Target.Owner).Distinct().ToList();
            if (questions.All(question => question.Card != cards[index].Id))
            {
                issues.Add(new($"/cards/{index}", $"Auf der Karte «{cards[index].Id}» steht keine Frage."));
            }
            else if (owners.Count > 1)
            {
                issues.Add(new(
                    $"/cards/{index}",
                    $"Auf der Karte «{cards[index].Id}» stehen Fragen {string.Join(" und ", owners.Select(Describe))}; alle Fragen einer Karte gelten für den Haushalt oder für dieselbe Art von Eintrag (repeat)."));
            }

            repeats[index] = owners.Count == 1 ? owners[0] : ScopeKind.Household;
        }

        var exitsByCard = cards.Select(_ => new List<FlowExit>()).ToArray();
        var exitIds = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < exits.Count; index++)
        {
            if (CompileExit(index, exits[index], cardIndex, repeats, exitIds, unitOf, issues) is { } exit)
            {
                exitsByCard[cardIndex[exit.Exit.Card]].Add(exit);
            }
        }

        CheckOrder(cards, members, exitsByCard, issues);
        var topics = cards.Select((card, index) => CompileTopics(index, card, members[index], issues)).ToArray();

        if (issues.Count > 0)
        {
            return new QuestionFlowCompilation(null, issues);
        }

        return new QuestionFlowCompilation(
            new QuestionFlow([.. cards.Select((card, index) => new FlowCard(card, repeats[index], members[index], exitsByCard[index]) { Topics = topics[index] })]),
            []);
    }

    /// <summary>
    /// Ein Durchgang mit den Antworten der Person: Er beginnt mit einer Person und übernimmt nur die Antworten auf
    /// sichtbare Fragen in das Profil für die Regeln. Die Bedingungen sehen nur dieses Profil.
    /// </summary>
    public QuestionWalk Walk(TaxpayerProfile answers, TaxYearParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(parameters);

        var walker = new Walker(answers, parameters);
        var start = 0;
        while (start < Cards.Count)
        {
            var repeat = Cards[start].Repeat;
            var end = start + 1;
            while (end < Cards.Count && Cards[end].Repeat == repeat)
            {
                end++;
            }

            if (repeat == ScopeKind.Household)
            {
                for (var card = start; card < end; card++)
                {
                    if (walker.Show(Cards[card], Scope.Household) is { } exit)
                    {
                        return walker.Result(exit);
                    }
                }
            }
            else
            {
                var count = AnswerModel.Items(walker.Profile, repeat).Count;
                for (var number = 1; number <= count; number++)
                {
                    for (var card = start; card < end; card++)
                    {
                        walker.Show(Cards[card], Scope.Of(repeat, number));
                    }
                }
            }

            start = end;
        }

        return walker.Result(null);
    }

    /// <summary>
    /// Passen die Fragen zu den Regeln (Task 3.1)? Jedes Eingabefeld jeder Regel setzt eine Frage, bei berechneten Feldern
    /// die Felder, aus denen sie entstehen, bei <c>household.persons</c> die Frage nach dem Zivilstand. Und jede Frage
    /// setzt ein Feld, das eine Regel, eine Anzeigebedingung oder ein Ende liest.
    /// </summary>
    /// <param name="rules">Die Regeln der Abzüge im Katalog des Steuerjahrs mit den Feldern, die sie in diesem Jahr lesen.</param>
    public IReadOnlyList<QuestionFlowIssue> CheckCoverage(IEnumerable<(string Id, IReadOnlyCollection<string> InputFields)> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var issues = new List<QuestionFlowIssue>();
        var targets = Questions.Select(question => question.Target.Path).ToHashSet(StringComparer.Ordinal);
        var read = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            foreach (var field in rule.InputFields.Order(StringComparer.Ordinal))
            {
                AddRead(field);
                if (!IsSet(field, targets))
                {
                    issues.Add(new("/questions", $"Die Regel «{rule.Id}» liest «{field}»; dieses Feld setzt keine Frage."));
                }
            }
        }

        foreach (var condition in Questions.Select(question => question.Question.ShowIf).OfType<CatalogCondition>().Concat(Exits.Select(exit => exit.Exit.Condition)))
        {
            foreach (var field in ConditionFields.Of(condition))
            {
                AddRead(field);
            }
        }

        issues.AddRange(Questions
            .Where(question => !read.Contains(question.Target.Path))
            .OrderBy(question => question.Index)
            .Select(question => new QuestionFlowIssue(
                $"/questions/{question.Index}/target",
                $"Die Frage «{question.Question.Id}» setzt «{question.Target.Path}», doch keine Regel, keine Anzeigebedingung und kein Ende liest dieses Feld.")));
        return issues;

        void AddRead(string field)
        {
            if (!read.Add(field))
            {
                return;
            }

            foreach (var source in Sources(field))
            {
                AddRead(source);
            }
        }
    }

    private static FlowQuestion? CompileQuestion(
        int index,
        CatalogQuestion question,
        Dictionary<string, int> cards,
        Func<ParameterRef, Unit?>? unitOf,
        List<QuestionFlowIssue> issues)
    {
        var pointer = $"/questions/{index}";
        var valid = true;
        if (!cards.ContainsKey(question.Card))
        {
            issues.Add(new($"{pointer}/card", $"Die Fragekarte «{question.Card}» gibt es nicht."));
            valid = false;
        }

        if (AnswerModel.Find(question.Target) is not { } target)
        {
            issues.Add(new($"{pointer}/target", $"Das Zielfeld «{question.Target}» gibt es im Antwortmodell nicht."));
            return null;
        }

        if (target.IsDerived || target.Path == PersonsPath)
        {
            var reason = target.IsDerived ? $"wird aus {string.Join(", ", target.DependsOn)} berechnet" : $"folgt aus {MaritalStatusPath}";
            issues.Add(new($"{pointer}/target", $"Das Feld «{target.Path}» {reason}; eine Frage kann es nicht setzen."));
            return null;
        }

        if (question.Type != FieldKinds.Names.NameOf(target.Kind))
        {
            issues.Add(new($"{pointer}/type", $"Das Zielfeld «{target.Path}» ist {FieldKinds.Names.NameOf(target.Kind)}; die Frage hat den Typ {question.Type}."));
            valid = false;
        }

        var repeat = target.Owner == ScopeKind.Household ? null : ScopeKinds.Names.NameOf(target.Owner);
        if (question.Repeat != repeat)
        {
            issues.Add(new(
                $"{pointer}/repeat",
                $"Das Zielfeld «{target.Path}» gehört {Describe(target.Owner)}; die Frage braucht {(repeat is null ? "kein repeat" : $"repeat: {repeat}")}."));
            valid = false;
        }

        CompiledCondition? showIf = null;
        if (question.ShowIf is { } condition)
        {
            var compilation = ConditionCompiler.Compile(condition, target.Owner, unitOf);
            issues.AddRange(compilation.Issues.Select(issue => new QuestionFlowIssue($"{pointer}/show_if{issue.Pointer}", issue.Message)));
            showIf = compilation.Condition;
            valid &= showIf is not null;
        }

        return valid ? new FlowQuestion(index, question, target, showIf) : null;
    }

    private static FlowExit? CompileExit(
        int index,
        CatalogExit exit,
        Dictionary<string, int> cards,
        ScopeKind[] repeats,
        HashSet<string> ids,
        Func<ParameterRef, Unit?>? unitOf,
        List<QuestionFlowIssue> issues)
    {
        var pointer = $"/exits/{index}";
        var valid = true;
        if (!ids.Add(exit.Id))
        {
            issues.Add(new($"{pointer}/id", $"Die ID «{exit.Id}» kommt mehrfach vor."));
            valid = false;
        }

        if (!cards.TryGetValue(exit.Card, out var card))
        {
            issues.Add(new($"{pointer}/card", $"Die Fragekarte «{exit.Card}» gibt es nicht."));
            valid = false;
        }
        else if (repeats[card] != ScopeKind.Household)
        {
            issues.Add(new(
                $"{pointer}/card",
                $"Ein Ende folgt auf eine Karte zum Haushalt; die Karte «{exit.Card}» kommt je {ScopeKinds.Names.NameOf(repeats[card])}."));
            valid = false;
        }

        var compilation = ConditionCompiler.Compile(exit.Condition, ScopeKind.Household, unitOf);
        issues.AddRange(compilation.Issues.Select(issue => new QuestionFlowIssue($"{pointer}/condition{issue.Pointer}", issue.Message)));
        return valid && compilation.Condition is { } condition ? new FlowExit(index, exit, condition) : null;
    }

    /// <summary>
    /// Bedingungen lesen nur Felder, die frühere Fragen setzen: Fragen auf früheren Karten oder weiter oben auf derselben
    /// Karte. Ein Ende liest auch die Felder der Fragen auf seiner Karte. So kennt der Fragebogen jede Antwort, die eine
    /// Bedingung braucht, bevor er sie auswertet.
    /// </summary>
    private static void CheckOrder(
        IReadOnlyList<CatalogQuestionCard> cards,
        List<FlowQuestion>[] members,
        List<FlowExit>[] exits,
        List<QuestionFlowIssue> issues)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (var card = 0; card < cards.Count; card++)
        {
            foreach (var question in members[card])
            {
                if (question.Question.ShowIf is { } condition)
                {
                    issues.AddRange(ConditionFields.Of(condition)
                        .Where(field => !IsSet(field, set))
                        .Select(field => new QuestionFlowIssue(
                            $"/questions/{question.Index}/show_if",
                            $"Die Anzeigebedingung liest «{field}»; dieses Feld setzt keine frühere Frage.")));
                }

                set.Add(question.Target.Path);
            }

            foreach (var exit in exits[card])
            {
                issues.AddRange(ConditionFields.Of(exit.Exit.Condition)
                    .Where(field => !IsSet(field, set))
                    .Select(field => new QuestionFlowIssue(
                        $"/exits/{exit.Index}/condition",
                        $"Die Bedingung liest «{field}»; dieses Feld setzt keine Frage bis zur Karte «{exit.Exit.Card}».")));
            }
        }
    }

    /// <summary>
    /// Themen einer Themenwahl (Entscheidungsprotokoll vom 2026-12-14, Task 3.2). Ein Thema ist eine Ja/Nein-Frage, deren
    /// Anzeige keine Antwort derselben Karte liest. Folgefragen lesen Antworten der Karte; sie stehen direkt nach ihrem
    /// Thema und lesen nur Antworten des Themas und seiner früheren Folgefragen. Fragen ohne Thema lesen keine Antwort der
    /// Karte und stehen nach allen Themen, so wie sie der Fragebogen zeigt.
    /// </summary>
    private static IReadOnlyList<FlowTopic> CompileTopics(int cardIndex, CatalogQuestionCard card, List<FlowQuestion> questions, List<QuestionFlowIssue> issues)
    {
        if (card.Topics is null)
        {
            return [];
        }

        var onCard = questions.Select(question => question.Target.Path).ToHashSet(StringComparer.Ordinal);
        var topics = new List<TopicBuilder>();
        TopicBuilder? current = null;
        FlowQuestion? withoutTopic = null;
        foreach (var question in questions)
        {
            var reads = question.Question.ShowIf is { } condition
                ? ConditionFields.Of(condition).SelectMany(WithSources).Where(onCard.Contains).Distinct(StringComparer.Ordinal).ToList()
                : [];
            if (reads.Count == 0 && question.Target.Kind == FieldKind.YesNo)
            {
                if (withoutTopic is not null)
                {
                    issues.Add(new(
                        $"/questions/{question.Index}",
                        $"Das Thema «{question.Question.Id}» steht nach der Frage ohne Thema «{withoutTopic.Question.Id}»; auf einer Themenwahl stehen die Fragen ohne Thema nach allen Themen."));
                }

                current = new TopicBuilder(question);
                topics.Add(current);
            }
            else if (reads.Count == 0)
            {
                withoutTopic ??= question;
                current = null;
            }
            else if (current is not null && reads.All(current.Targets.Contains))
            {
                current.Add(question);
            }
            else
            {
                var field = reads.First(read => current is null || !current.Targets.Contains(read));
                issues.Add(new(
                    $"/questions/{question.Index}/show_if",
                    $"Die Frage «{question.Question.Id}» liest «{field}»; auf einer Themenwahl steht eine Folgefrage direkt nach ihrem Thema und liest von der Karte nur Antworten dieses Themas."));
            }
        }

        if (topics.Count == 0)
        {
            issues.Add(new(
                $"/cards/{cardIndex}/topics",
                $"Die Karte «{card.Id}» ist eine Themenwahl, hat aber kein Thema: eine Ja/Nein-Frage, deren Anzeige keine Antwort derselben Karte liest."));
        }

        return [.. topics.Select(topic => topic.Build())];
    }

    /// <summary>Das Feld und, bei berechneten Feldern und den Personen, die Felder, aus denen es entsteht.</summary>
    private static IEnumerable<string> WithSources(string field) => [field, .. Sources(field).SelectMany(WithSources)];

    /// <summary>Setzt eine der Fragen das Feld, bei berechneten Feldern alle Felder, aus denen es entsteht?</summary>
    private static bool IsSet(string field, HashSet<string> targets)
    {
        var sources = Sources(field);
        return sources.Count > 0 ? sources.All(source => IsSet(source, targets)) : targets.Contains(field);
    }

    /// <summary>Felder, aus denen ein Feld entsteht: bei berechneten Feldern ihre Quellen, bei den Personen der Zivilstand.</summary>
    private static IReadOnlyList<string> Sources(string field) =>
        field == PersonsPath ? [MaritalStatusPath]
        : AnswerModel.Find(field) is { IsDerived: true } derived ? derived.DependsOn
        : [];

    /// <summary>Wem ein Feld gehört, mit Präposition: «zum Haushalt» oder z. B. «zu person».</summary>
    private static string Describe(ScopeKind kind) => kind == ScopeKind.Household ? "zum Haushalt" : $"zu {ScopeKinds.Names.NameOf(kind)}";

    private sealed class TopicBuilder(FlowQuestion question)
    {
        private readonly List<FlowQuestion> followUps = [];

        public HashSet<string> Targets { get; } = new(StringComparer.Ordinal) { question.Target.Path };

        public void Add(FlowQuestion followUp)
        {
            followUps.Add(followUp);
            Targets.Add(followUp.Target.Path);
        }

        public FlowTopic Build() => new(question, [.. followUps]);
    }

    /// <summary>Baut das Profil für die Regeln aus den Antworten auf sichtbare Fragen.</summary>
    private sealed class Walker(TaxpayerProfile answers, TaxYearParameters parameters)
    {
        private readonly List<VisibleCard> cards = [];

        public TaxpayerProfile Profile { get; private set; } = new() { Persons = [new PersonAnswers()] };

        /// <summary>Zeigt die Karte für den Bezug, falls eine ihrer Fragen sichtbar ist, und gibt ein ausgelöstes Ende zurück.</summary>
        public FlowExit? Show(FlowCard card, Scope scope)
        {
            var visible = new List<FlowQuestion>();
            foreach (var question in card.Questions)
            {
                if (question.ShowIf is null || question.ShowIf.Evaluate(Profile, parameters, scope) != Truth.False)
                {
                    visible.Add(question);
                    Copy(question.Target, scope);
                }
            }

            if (visible.Count > 0)
            {
                cards.Add(new VisibleCard(card, scope, visible));
            }

            return card.Exits.FirstOrDefault(exit => exit.Condition.Evaluate(Profile, parameters, Scope.Household) == Truth.True);
        }

        public QuestionWalk Result(FlowExit? exit) => new([.. cards], exit, Profile);

        /// <summary>Übernimmt die Antwort; bei einer Liste die Zahl der Einträge, deren Antworten die Fragen je Eintrag übernehmen.</summary>
        private void Copy(FieldDefinition field, Scope scope)
        {
            if (field.Kind == FieldKind.List)
            {
                var kind = field.ItemKind!.Value;
                Profile = ProfileEdits.Resize(Profile, kind, AnswerModel.Items(answers, kind).Count);
                return;
            }

            Profile = ProfileEdits.Set(Profile, scope, field, ProfileEdits.Get(answers, scope, field, parameters.TaxYear));
            if (field.Path == MaritalStatusPath)
            {
                Profile = ProfileEdits.Resize(Profile, ScopeKind.Person, PersonCount(Profile));
            }
        }
    }
}
