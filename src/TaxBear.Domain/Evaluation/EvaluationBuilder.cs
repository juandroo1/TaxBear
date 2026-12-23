using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Evaluation;

/// <summary>
/// Baut die Auswertung aus den Ergebnissen der Regeln (Entscheidungsprotokoll vom 2026-12-14, Task 4.1): eine Karte je
/// Abzug in genau einer Gruppe, je Bezug die Spalten für Kanton und Bund, die offenen Punkte, die Angaben des Katalogs mit
/// eingesetzten Werten und die Quellen. Rein funktional, damit Client und Tests dasselbe Ergebnis bekommen.
/// </summary>
public static class EvaluationBuilder
{
    private static readonly ResultGroup[] CardGroups = [ResultGroup.Likely, ResultGroup.NeedsCheck, ResultGroup.Automatic];
    private static readonly HashSet<QuestionRef> NoOpenQuestions = [];

    /// <summary>Rechnet alle Regeln mit dem Profil des Durchgangs und baut daraus die Auswertung.</summary>
    /// <param name="language">Wählt den Text in der Sprache der Anzeige; ohne Angabe Deutsch.</param>
    /// <param name="open">
    /// Die offenen Fragen, die der Durchgang mit «weiss nicht» ergänzt hat (<see cref="OpenQuestions.Fill"/>); ohne Angabe
    /// keine.
    /// </param>
    public static TaxEvaluation Build(
        TaxYearCatalog catalog,
        TaxYearParameters parameters,
        QuestionWalk walk,
        IEnumerable<IDeductionRule> rules,
        Func<CatalogText, string>? language = null,
        IReadOnlySet<QuestionRef>? open = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(walk);
        ArgumentNullException.ThrowIfNull(rules);
        return Build(catalog, parameters, walk, [.. rules.Select(rule => rule.Evaluate(walk.Profile, parameters))], language, open);
    }

    /// <summary>Baut die Auswertung aus fertigen Ergebnissen der Regeln, z. B. im Test.</summary>
    /// <param name="open">Die offenen Fragen wie bei der anderen Überladung.</param>
    public static TaxEvaluation Build(
        TaxYearCatalog catalog,
        TaxYearParameters parameters,
        QuestionWalk walk,
        IReadOnlyList<RuleEvaluation> evaluations,
        Func<CatalogText, string>? language = null,
        IReadOnlySet<QuestionRef>? open = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(walk);
        ArgumentNullException.ThrowIfNull(evaluations);

        var byRule = evaluations.GroupBy(evaluation => evaluation.RuleId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var cards = new List<DeductionCard>();
        var tips = new List<TipCard>();
        foreach (var deduction in catalog.Deductions)
        {
            if (!byRule.TryGetValue(deduction.Id, out var evaluation))
            {
                continue;
            }

            var builder = new CardBuilder(catalog, parameters, walk, deduction, language ?? (text => text.De), open ?? NoOpenQuestions);
            if (builder.Card(evaluation.Lines) is { } card)
            {
                cards.Add(card);
            }

            if (builder.Tips(evaluation.Tips) is { } tipCard)
            {
                tips.Add(tipCard);
            }
        }

        var groups = CardGroups
            .Select(group => new CardGroup(group, [.. cards.Where(card => card.Group == group)]))
            .Where(group => group.Cards.Count > 0)
            .ToList();
        return new TaxEvaluation(catalog.TaxYear, groups, tips, open is { Count: > 0 });
    }

    /// <summary>
    /// Gruppe einer Karte: mit einer Zeile «Bitte prüfen» diese, sonst mit einer Zeile «wahrscheinlich möglich» diese,
    /// sonst «Erhältst du automatisch»; ohne solche Zeilen keine Karte.
    /// </summary>
    public static ResultGroup? GroupOf(IEnumerable<ResultLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var statuses = lines.Select(line => line.Status).ToHashSet();
        return statuses.Contains(Applicability.NeedsCheck) ? ResultGroup.NeedsCheck
            : statuses.Contains(Applicability.Likely) ? ResultGroup.Likely
            : statuses.Contains(Applicability.Automatic) ? ResultGroup.Automatic
            : null;
    }

    private sealed class CardBuilder(
        TaxYearCatalog catalog,
        TaxYearParameters parameters,
        QuestionWalk walk,
        CatalogDeduction deduction,
        Func<CatalogText, string> language,
        IReadOnlySet<QuestionRef> open)
    {
        private readonly List<(string Source, string Locator)> references = [];
        private readonly IReadOnlyList<string> offered = [.. deduction.Jurisdictions.Keys];
        private readonly List<JurisdictionId> order = [.. parameters.Jurisdictions];

        public DeductionCard? Card(IReadOnlyList<ResultLine> lines)
        {
            // «Gibt es nicht» zeigt die Karte im Kopf als «Nur Kanton» bzw. «Nur Bund», nicht als Spalte.
            var shown = lines.Where(line => line.Status != Applicability.NotOffered).ToList();
            if (GroupOf(shown) is not { } group)
            {
                return null;
            }

            foreach (var (_, part) in deduction.Jurisdictions)
            {
                Track(part.Sources);
            }

            // Ein Bezug, bei dem nichts in Frage kommt, fehlt auf der Karte, wie ein Abzug ohne solche Zeilen in der Auswertung.
            var showsDifference = deduction.DifferenceReasons.Count > 0;
            var displayed = shown
                .GroupBy(line => line.Scope)
                .Where(scope => scope.Any(line => line.Status != Applicability.NotApplicable))
                .OrderBy(scope => scope.Key.Kind)
                .ThenBy(scope => scope.Key.Number)
                .ToList();
            var scopes = displayed.Select(scope => Block(scope.Key, [.. scope], showsDifference)).ToList();
            foreach (var line in displayed.SelectMany(scope => scope))
            {
                TrackParameters(line.UsedParameters);
            }

            var title = Resolve(deduction.Title);
            var summary = Resolve(deduction.Summary);
            var location = Location();
            var taxme = Taxme();
            if (deduction.AssessmentItem is { } item)
            {
                references.Add((item.Source, item.Locator));
            }

            var conditions = Statements(deduction.Conditions, offered);
            var documents = Statements(deduction.Documents, offered);
            var items = ShowsItems(shown) ? Items() : [];
            return new DeductionCard(
                deduction,
                group,
                showsDifference,
                offered.Count == 1 && catalog.Jurisdictions.Count > 1 ? new JurisdictionId(offered[0]) : null,
                title,
                summary,
                scopes,
                conditions,
                documents,
                location,
                taxme,
                deduction.AssessmentItem,
                items,
                Sources());
        }

        /// <summary>
        /// Die Tipps des Abzugs mit den Quellen ihrer Texte und der Parameter darin (Entscheidungsprotokoll vom 2026-12-14,
        /// Task 4.1b); nach <see cref="Card"/>, deren Quellen dann feststehen.
        /// </summary>
        public TipCard? Tips(IReadOnlyList<Tip> tips)
        {
            references.Clear();
            var views = new List<TipView>();
            foreach (var tip in tips.OrderBy(tip => tip.Scope.Kind).ThenBy(tip => tip.Scope.Number))
            {
                if (deduction.Tips?.GetValueOrDefault(tip.Message.Key) is { } entry)
                {
                    Track(entry.Sources);
                    views.Add(new TipView(tip.Scope, Resolve(entry.Text)));
                }
            }

            return views.Count == 0 ? null : new TipCard(deduction, Resolve(deduction.Title), views, Sources());
        }

        private ScopeBlock Block(Scope scope, List<ResultLine> lines, bool showsDifference)
        {
            lines = [.. lines.OrderBy(line => line.TaxKind).ThenBy(line => JurisdictionIndex(line.Jurisdiction))];
            var rows = lines
                .GroupBy(line => line.TaxKind)
                .Select(row => Row(row.Key, [.. row], showsDifference))
                .ToList();
            return new ScopeBlock(scope, rows, Messages(lines), OpenAnswers(lines)) { Pending = Pending(lines) };
        }

        // Kanton und Bund zusammen: die Beträge einmal, die fehlenden Antworten beider. Eine Frage, die der Fragebogen nicht
        // zeigt, zählt nicht.
        private PendingView? Pending(List<ResultLine> lines)
        {
            var pending = lines.Where(line => line.Pending is not null).ToList();
            if (pending.Count == 0)
            {
                return null;
            }

            return new PendingView(
                pending[0].Pending!.Amounts,
                [.. pending.SelectMany(line => line.Pending!.Missing).Distinct().Select(View).Where(view => view.Question is not null)]);
        }

        private TaxKindRow Row(TaxKind taxKind, List<ResultLine> lines, bool showsDifference)
        {
            // Eine gemeinsame Spalte nur ohne Vermerk «Kanton und Bund unterschiedlich» (AK-3.3) und bei gleichem Inhalt.
            if (!showsDifference && lines.Count > 1 && lines.Skip(1).All(line => SameContent(lines[0], line)))
            {
                return new TaxKindRow(taxKind, [Cell([.. lines.Select(line => line.Jurisdiction)], lines[0])]);
            }

            return new TaxKindRow(taxKind, [.. lines.Select(line => Cell([line.Jurisdiction], line))]);
        }

        private ResultCell Cell(IReadOnlyList<JurisdictionId> jurisdictions, ResultLine line)
        {
            ResolvedText? calculation = null;
            if (line.Calculation is { } way && deduction.Calculations?.TryGetValue(way.TextKey, out var text) == true)
            {
                calculation = Resolve(text, way.Values);
            }

            return new ResultCell(jurisdictions, line.Status, line.Limit, line.Deductible, calculation);
        }

        private static bool SameContent(ResultLine first, ResultLine second) =>
            first.Status == second.Status
            && first.Limit == second.Limit
            && first.Deductible == second.Deductible
            && SameCalculation(first.Calculation, second.Calculation)
            && first.OpenQuestions.SequenceEqual(second.OpenQuestions)
            && first.OpenAnswers.SequenceEqual(second.OpenAnswers)
            && first.Notes.SequenceEqual(second.Notes);

        private static bool SameCalculation(Calculation? first, Calculation? second) =>
            first is null || second is null
                ? first is null && second is null
                : first.TextKey == second.TextKey && first.Values.SequenceEqual(second.Values);

        // Texte für «Bitte prüfen» und Erklärungen je einmal; mit Steuerhoheiten, wenn sie nicht alle Spalten des Bezugs betreffen.
        private List<MessageView> Messages(List<ResultLine> lines)
        {
            var all = lines.Select(line => line.Jurisdiction).Distinct().ToList();
            var named = new List<(string Key, List<JurisdictionId> Jurisdictions)>();
            foreach (var line in lines)
            {
                foreach (var message in line.OpenQuestions.Concat(line.Notes))
                {
                    var index = named.FindIndex(entry => entry.Key == message.Key);
                    if (index < 0)
                    {
                        named.Add((message.Key, [line.Jurisdiction]));
                    }
                    else if (!named[index].Jurisdictions.Contains(line.Jurisdiction))
                    {
                        named[index].Jurisdictions.Add(line.Jurisdiction);
                    }
                }
            }

            return
            [
                .. named
                    .Where(entry => deduction.Messages?.ContainsKey(entry.Key) == true)
                    .Select(entry => new MessageView(
                        entry.Key,
                        entry.Jurisdictions.Count == all.Count ? [] : [.. entry.Jurisdictions.OrderBy(JurisdictionIndex)],
                        Resolve(deduction.Messages![entry.Key]))),
            ];
        }

        private List<OpenAnswerView> OpenAnswers(List<ResultLine> lines) =>
            [.. lines.SelectMany(line => line.OpenAnswers).Distinct().Select(View)];

        // Die Karte mit der Frage zum Feld; bei einem berechneten Feld die Frage zu seiner ersten Quelle, z. B. zum Jahrgang.
        // Ist die Frage offen, heisst es «Noch nicht beantwortet» statt «weiss nicht» (Plan 002, Abschnitt 8).
        private OpenAnswerView View(OpenAnswer answer)
        {
            IReadOnlyList<string> fields = AnswerModel.Find(answer.Field) is { IsDerived: true } derived
                ? [answer.Field, .. derived.DependsOn]
                : [answer.Field];
            foreach (var field in fields)
            {
                foreach (var card in walk.Cards.Where(card => card.Scope == answer.Scope))
                {
                    if (card.Questions.FirstOrDefault(question => question.Target.Path == field) is { } question)
                    {
                        return new OpenAnswerView(answer, card, question, open.Contains(QuestionRef.Of(card, question)));
                    }
                }
            }

            return new OpenAnswerView(answer, null, null);
        }

        // Haben alle betroffenen Bezüge einen Text aus `messages` (Personengesellschaft, Land- und Forstwirtschaft), zeigt
        // die Checkliste nur die Texte (Entscheidungsprotokoll vom 2026-12-13 und 2026-12-14, Task 4.1).
        private static bool ShowsItems(List<ResultLine> lines) =>
            lines
                .Where(line => line.Status is Applicability.Likely or Applicability.NeedsCheck or Applicability.Automatic)
                .GroupBy(line => line.Scope)
                .Any(scope => scope.All(line => line.OpenQuestions.Count == 0));

        private List<ChecklistItemView> Items() =>
        [
            .. (deduction.Items ?? []).Select(item =>
            {
                Track(item.Sources);
                var applicable = item.Jurisdictions ?? offered;
                var (note, jurisdictions) = Note(item.Comparison, item.Jurisdictions, offered);
                return new ChecklistItemView(
                    item.Id,
                    Resolve(item.Title),
                    Resolve(item.Text),
                    note,
                    jurisdictions,
                    Statements(item.Details, applicable),
                    Statements(item.Documents, applicable));
            }),
        ];

        private LocationView? Location()
        {
            if (deduction.Location is not { } location)
            {
                return null;
            }

            references.Add((location.Source, location.Locator));
            return new LocationView(
                location.Section is { } section ? Resolve(section) : null,
                location.FormField is { } field ? Resolve(field) : null,
                location.GuideYear,
                location.GuideYear < catalog.TaxYear);
        }

        private TaxmeView? Taxme()
        {
            if (deduction.Taxme is not { } taxme)
            {
                return null;
            }

            references.Add((taxme.Source, taxme.Locator));
            return new TaxmeView(
                Resolve(taxme.Path),
                taxme.Detail is { } detail ? Resolve(detail) : null,
                taxme.TaxmeYear,
                taxme.TaxmeYear < catalog.TaxYear);
        }

        /// <summary>
        /// Angaben mit ihren Vermerken (Entscheidungsprotokoll vom 2026-12-11, Task 1.8c, und vom 2026-12-14, Task 4.1).
        /// Gleichwertige Angaben, die gleich lauten, erscheinen einmal.
        /// </summary>
        private List<StatementView> Statements(IReadOnlyList<CatalogStatement>? statements, IReadOnlyList<string> applicable)
        {
            var views = new List<StatementView>();
            if (statements is null)
            {
                return views;
            }

            var texts = statements.Select(statement => Resolve(statement.Text)).ToList();
            var merged = new HashSet<int>();
            for (var index = 0; index < statements.Count; index++)
            {
                var statement = statements[index];
                Track(statement.Sources);
                if (merged.Contains(index))
                {
                    continue;
                }

                if (statement.Comparison == "equivalent" && statement.Jurisdictions is { } own)
                {
                    var union = own.ToList();
                    for (var other = index + 1; other < statements.Count; other++)
                    {
                        var candidate = statements[other];
                        if (candidate.Comparison == "equivalent"
                            && candidate.Jurisdictions is { } theirs
                            && !theirs.Intersect(union, StringComparer.Ordinal).Any()
                            && texts[other].Equals(texts[index]))
                        {
                            union.AddRange(theirs);
                            merged.Add(other);
                        }
                    }

                    var covers = applicable.All(jurisdiction => union.Contains(jurisdiction, StringComparer.Ordinal));
                    views.Add(new StatementView(
                        texts[index],
                        covers ? StatementNote.None : StatementNote.Jurisdiction,
                        covers ? [] : Ids(union)));
                    continue;
                }

                var (note, jurisdictions) = Note(statement.Comparison, statement.Jurisdictions, applicable);
                views.Add(new StatementView(texts[index], note, jurisdictions));
            }

            return views;
        }

        private (StatementNote Note, IReadOnlyList<JurisdictionId> Jurisdictions) Note(
            string? comparison, IReadOnlyList<string>? jurisdictions, IReadOnlyList<string> applicable)
        {
            if (jurisdictions is null || applicable.All(jurisdiction => jurisdictions.Contains(jurisdiction, StringComparer.Ordinal)))
            {
                return (StatementNote.None, []);
            }

            return (comparison switch
            {
                "one_sided" => StatementNote.OneSided,
                "equivalent" => StatementNote.Jurisdiction,
                _ => StatementNote.Only,
            }, Ids(jurisdictions));
        }

        private List<JurisdictionId> Ids(IEnumerable<string> jurisdictions) =>
            [.. jurisdictions.Select(name => new JurisdictionId(name)).OrderBy(JurisdictionIndex)];

        private int JurisdictionIndex(JurisdictionId jurisdiction)
        {
            var index = order.IndexOf(jurisdiction);
            return index < 0 ? int.MaxValue : index;
        }

        private ResolvedText Resolve(CatalogText text, IReadOnlyList<CalculationValue>? values = null)
        {
            var value = language(text);
            TrackParameters(TextTemplate.Parameters(value));
            return TextTemplate.Resolve(value, parameters, values);
        }

        private void Track(IEnumerable<CatalogSourceReference> sources)
        {
            foreach (var source in sources)
            {
                references.Add((source.Source, source.Locator));
            }
        }

        private void TrackParameters(IEnumerable<ParameterRef> used)
        {
            foreach (var reference in used)
            {
                if (catalog.Parameters.TryGetValue(reference.Jurisdiction.Value, out var list)
                    && list.FirstOrDefault(parameter => parameter.Key == reference.Key) is { } parameter)
                {
                    references.Add((parameter.Source, parameter.Locator));
                }
            }
        }

        // Jede Quelle einmal, in der Reihenfolge des Registers; die Fundstellen in der Reihenfolge der Karte.
        private List<SourceView> Sources() =>
        [
            .. catalog.Sources
                .Select(source => new SourceView(
                    source,
                    [.. references.Where(reference => reference.Source == source.Id).Select(reference => reference.Locator).Distinct(StringComparer.Ordinal)]))
                .Where(view => view.Locators.Count > 0),
        ];
    }
}
