using System.Collections.Concurrent;
using System.Diagnostics;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Questionnaire;

/// <summary>
/// Spec 002, AK-4.4: Die Auswertung vor dem Ende des Fragebogens widerspricht der Auswertung mit allen Antworten nicht
/// (Plan 002, Abschnitt 8 und Entscheidungsprotokoll vom 2026-12-21). Für jedes Fallbeispiel ohne Ende und jede Stelle, an
/// der «Zur Auswertung» möglich ist, rechnet der Test die Auswertung mit den Antworten bis dorthin; offene Fragen ergänzt
/// <see cref="OpenQuestions.Fill"/>. Er vergleicht sie
/// <list type="bullet">
/// <item>mit den Antworten des Falls,</item>
/// <item>mit jeder Antwort auf die Frage des nächsten Schritts, bei der Themenwahl alle Themen «Nein» und je eines «Ja»,</item>
/// <item>mit jeder einzelnen Antwort auf jede offene Frage, die übrigen bleiben offen.</item>
/// </list>
/// Verglichen werden die Gruppe je Abzug, Steuerhoheit und Bezug, die Beträge der Zeilen unter «Wahrscheinlich möglich»
/// und «Erhältst du automatisch» und die Tipps. Beide Seiten haben dieselben Beträge: die bis zu dieser Stelle; spätere
/// bleiben leer wie offene Beträge in der frühen Auswertung (AK-4.4; Plan 002, Entscheidungsprotokoll vom 2026-12-21,
/// «Beträge im Vergleichstest»). Zahlen und Jahre nimmt der Test an typischen Stellen innerhalb ihrer Grenzen. Jede
/// Kombination von Antworten prüft er nicht; einen Widerspruch schliesst er deshalb nicht ganz aus.
/// </summary>
public sealed class EarlyEvaluationTests(ITestOutputHelper output)
{
    private const int MaxReported = 40;

    private static readonly decimal[] Numbers = [0, 1, 2, 3, 4, 5, 6, 10, 20, 30, 45, 60, 100, 150, 200, 240];

    // Abstände zum Steuerjahr: Kinder bis 26, Erwachsene, Referenzalter und Rentner; dazu Jahre danach, z. B. für das
    // Jahr, in dem eine Person das Referenzalter erreicht.
    private static readonly int[] YearOffsets = [0, -3, -6, -10, -13, -14, -15, -16, -17, -18, -19, -20, -22, -24, -25, -26, -30, -50, -63, -64, -65, -66, -70, -80, 1, 10, 25];

    public static TheoryData<int> Years => RepositoryCases.Years;

    [Theory]
    [MemberData(nameof(Years))]
    public void The_early_evaluation_does_not_contradict_the_answers_that_follow(int taxYear)
    {
        var catalog = RepositoryCases.Export(taxYear);
        var flow = QuestionFlow.Compile(catalog).Flow!;
        var parameters = TaxYearParameters.From(catalog);
        var offered = catalog.Deductions.Select(deduction => deduction.Id).ToHashSet(StringComparer.Ordinal);
        IReadOnlyList<IDeductionRule> rules = [.. RuleRegistry.All.Where(rule => offered.Contains(rule.Id))];
        var cases = RepositoryCases.Cases(taxYear).Cases;
        var failures = new ConcurrentQueue<string>();
        var counts = new Counts();

        // Je Stelle eine Aufgabe, die frühen Stellen mit den meisten offenen Fragen zuerst, damit alle Kerne bis zum Schluss
        // arbeiten; je Fallbeispiel wartete der Test auf das längste.
        var cpu = Process.GetCurrentProcess().TotalProcessorTime;
        var watch = Stopwatch.StartNew();
        var places = cases
            .Select(@case => new CaseCheck(flow, parameters, rules, @case.Name, @case.Profile, failures, counts))
            .SelectMany(check => check.Places.Select((index, order) => (Check: check, Index: index, Order: order)))
            .OrderBy(place => place.Order)
            .ToList();
        Parallel.ForEach(Partitioner.Create(places, EnumerablePartitionerOptions.NoBuffering), place => place.Check.Check(place.Index));
        watch.Stop();
        cpu = Process.GetCurrentProcess().TotalProcessorTime - cpu;

        output.WriteLine(
            $"{taxYear}: {cases.Count} Fallbeispiele, {counts.Places} Stellen, {counts.Comparisons} Vergleiche, "
            + $"{watch.Elapsed.TotalSeconds:0.0} s auf {Environment.ProcessorCount} Kernen, CPU-Zeit {cpu.TotalSeconds:0} s");
        Assert.True(places.Count == 0 || counts.Comparisons > 0, "Der Test hat nichts verglichen.");
        Assert.True(
            failures.IsEmpty,
            $"{failures.Count} Widersprüche:{Environment.NewLine}{string.Join(Environment.NewLine, failures.Take(MaxReported))}");
    }

    private sealed class Counts
    {
        private int places;
        private int comparisons;

        public int Places => places;

        public int Comparisons => comparisons;

        public void Place() => Interlocked.Increment(ref places);

        public void Comparison() => Interlocked.Increment(ref comparisons);
    }

    /// <summary>Gruppen, Zeilen und Tipps einer Auswertung.</summary>
    private sealed record Result(
        Dictionary<(string Rule, JurisdictionId Jurisdiction, Scope Scope), ResultGroup> Groups,
        Dictionary<(string Rule, JurisdictionId Jurisdiction, TaxKind TaxKind, Scope Scope), ResultLine> Lines,
        HashSet<(string Rule, string Tip, Scope Scope)> Tips);

    /// <summary>Die Prüfung eines Fallbeispiels; ihre Stellen laufen unabhängig voneinander.</summary>
    private sealed class CaseCheck
    {
        private readonly QuestionFlow flow;
        private readonly TaxYearParameters parameters;
        private readonly IReadOnlyList<IDeductionRule> rules;
        private readonly string name;
        private readonly ConcurrentQueue<string> failures;
        private readonly Counts counts;
        private readonly TaxpayerProfile all = new();
        private readonly QuestionWalk? walk;
        private readonly List<CardStep> steps = [];

        public CaseCheck(
            QuestionFlow flow,
            TaxYearParameters parameters,
            IReadOnlyList<IDeductionRule> rules,
            string name,
            TaxpayerProfile profile,
            ConcurrentQueue<string> failures,
            Counts counts)
        {
            this.flow = flow;
            this.parameters = parameters;
            this.rules = rules;
            this.name = name;
            this.failures = failures;
            this.counts = counts;
            if (flow.Walk(profile, parameters).Exit is not null)
            {
                return;
            }

            // Alle Antworten, wie sie am Ende des Fragebogens im Speicher stehen: mit den Vorgaben beim Verlassen der Schritte.
            all = WithDefaults(profile);
            walk = flow.Walk(all, parameters);
            steps = [.. walk.Cards.SelectMany(CardSteps.Of)];
            var first = steps.FindIndex(step => step.Card.Scope.Kind != ScopeKind.Household);
            Places = first < 0 ? [] : [.. Enumerable.Range(first, steps.Count - first)];
        }

        /// <summary>Die Schritte, nach denen «Zur Auswertung» möglich ist: ab dem ersten Schritt ausserhalb des Haushalts.</summary>
        public IReadOnlyList<int> Places { get; } = [];

        private int TaxYear => parameters.TaxYear;

        /// <summary>Prüft die Auswertung nach dem Schritt mit der Nummer <paramref name="index"/>.</summary>
        public void Check(int index)
        {
            counts.Place();
            var place = $"{name}, nach dem Schritt {Key(steps[index])}";
            var done = Done(steps, index);
            var early = OpenQuestions.Fill(flow, Without(walk!, done), parameters, (card, question) => done.Contains(QuestionRef.Of(card, question)));
            var result = Evaluate(early.Walk.Profile);

            if (Full(all, done) is { } answers)
            {
                Compare(place, "Antworten des Falls", result, answers);
            }

            if (index + 1 < steps.Count)
            {
                foreach (var (label, branch) in Branches(all, steps[index + 1]))
                {
                    if (Full(branch, done) is { } other)
                    {
                        Compare(place, $"nächster Schritt {label}", result, other);
                    }
                }
            }

            foreach (var open in early.Open)
            {
                var (card, question) = Find(early.Walk, open);
                foreach (var value in Values(question, withUnknown: false))
                {
                    var answered = ProfileEdits.Set(early.Walk.Profile, card.Scope, question.Target, value);
                    var single = OpenQuestions.Fill(
                        flow,
                        answered,
                        parameters,
                        (other, asked) => done.Contains(QuestionRef.Of(other, asked)) || QuestionRef.Of(other, asked) == open);
                    if (single.Walk.Exit is null)
                    {
                        Compare(place, $"{open.QuestionId}@{open.Scope} = {value}", result, Evaluate(single.Walk.Profile));
                    }
                }
            }
        }

        /// <summary>
        /// Die Auswertung mit allen Antworten, aber ohne die Beträge nach dieser Stelle; <c>null</c>, wenn der Fragebogen
        /// damit endet.
        /// </summary>
        private Result? Full(TaxpayerProfile answers, HashSet<QuestionRef> done)
        {
            var walk = flow.Walk(WithDefaults(answers), parameters);
            if (walk.Exit is not null)
            {
                return null;
            }

            var profile = walk.Profile;
            foreach (var card in walk.Cards)
            {
                foreach (var question in card.Questions.Where(question => question.Target.Kind == FieldKind.Amount))
                {
                    if (!done.Contains(QuestionRef.Of(card, question)))
                    {
                        profile = ProfileEdits.Set(profile, card.Scope, question.Target, FieldValue.NotAsked);
                    }
                }
            }

            var cleared = flow.Walk(profile, parameters);
            return cleared.Exit is null ? Evaluate(cleared.Profile) : null;
        }

        /// <summary>Die Antworten auf den nächsten Schritt: bei der Themenwahl alle Themen «Nein» und je eines «Ja».</summary>
        private IEnumerable<(string Label, TaxpayerProfile Profile)> Branches(TaxpayerProfile answers, CardStep step)
        {
            var scope = step.Card.Scope;
            if (step.IsTopicChoice)
            {
                var none = answers;
                foreach (var topic in step.Questions)
                {
                    none = ProfileEdits.Set(none, scope, topic.Target, FieldValue.YesNo(false));
                }

                yield return ($"{Key(step)}: kein Thema", none);
                foreach (var topic in step.Questions)
                {
                    yield return ($"{Key(step)}: {topic.Question.Id}", ProfileEdits.Set(none, scope, topic.Target, FieldValue.YesNo(true)));
                }

                yield break;
            }

            var question = step.Question!;
            foreach (var value in Values(question, withUnknown: question.Question.AllowUnknown == true))
            {
                yield return ($"{Key(step)} = {value}", ProfileEdits.Set(answers, scope, question.Target, value));
            }

            if (question.Target.Kind == FieldKind.Number)
            {
                yield return ($"{Key(step)} ohne Angabe", ProfileEdits.Set(answers, scope, question.Target, FieldValue.NotAsked));
            }
        }

        /// <summary>Die Antworten, die der Test für eine Frage ausprobiert; Beträge und Listen nicht.</summary>
        private IEnumerable<FieldValue> Values(FlowQuestion question, bool withUnknown)
        {
            var target = question.Target;
            IEnumerable<FieldValue> values = target.Kind switch
            {
                FieldKind.YesNo => [FieldValue.YesNo(true), FieldValue.YesNo(false)],
                FieldKind.Choice => Options(question).Select(FieldValue.Choice),
                FieldKind.MultiChoice => Options(question)
                    .Select(option => FieldValue.MultiChoice([option]))
                    .Concat(target.MinValues == 0 ? [FieldValue.MultiChoice([])] : Array.Empty<FieldValue>()),
                FieldKind.Number => Numbers.Where(number => Fits(question, number)).Select(FieldValue.Number),
                FieldKind.Year => YearOffsets.Select(offset => (decimal)(TaxYear + offset)).Where(year => Fits(question, year)).Select(FieldValue.Number),
                _ => [],
            };
            return withUnknown && target.Kind is not (FieldKind.Amount or FieldKind.List) ? values.Append(FieldValue.Unknown) : values;
        }

        private static IEnumerable<string> Options(FlowQuestion question) =>
            question.Question.Options?.Select(option => option.Value) ?? question.Target.Values;

        private static bool Fits(FlowQuestion question, decimal value) =>
            question.Target.Limits.Contains(value)
            && (question.Question.Input?.Min is not { } min || value >= min)
            && (question.Question.Input?.Max is not { } max || value <= max);

        /// <summary>
        /// Widerspricht die frühe Auswertung der späteren? «Wahrscheinlich möglich» und «Erhältst du automatisch» bleiben,
        /// was später erscheint, steht früh mindestens unter «Bitte prüfen», und die Tipps bleiben. Nennt eine Zeile früh
        /// einen Betrag, ist er später gleich; einen Betrag, den sie früh noch nicht nennt, darf sie später nennen.
        /// </summary>
        private void Compare(string place, string variant, Result early, Result later)
        {
            counts.Comparison();
            foreach (var key in early.Groups.Keys.Union(later.Groups.Keys))
            {
                ResultGroup? before = early.Groups.TryGetValue(key, out var group) ? group : null;
                ResultGroup? after = later.Groups.TryGetValue(key, out var laterGroup) ? laterGroup : null;
                var contradicts = before switch
                {
                    ResultGroup.Likely or ResultGroup.Automatic => after != before,
                    null => after is not null,
                    _ => false,
                };
                if (contradicts)
                {
                    failures.Enqueue($"{place}, {variant}: {key.Rule} {key.Jurisdiction} {key.Scope}: früh {Name(before)}, später {Name(after)}");
                }
            }

            foreach (var (key, line) in early.Lines.Where(entry => entry.Value.Status is Applicability.Likely or Applicability.Automatic))
            {
                if (!later.Lines.TryGetValue(key, out var other)
                    || (line.Limit is not null && other.Limit != line.Limit)
                    || (line.Deductible is not null && other.Deductible != line.Deductible))
                {
                    failures.Enqueue(
                        $"{place}, {variant}: {key.Rule} {key.Jurisdiction} {key.TaxKind} {key.Scope}: früh {line.Limit}/{line.Deductible}, "
                        + $"später {other?.Limit}/{other?.Deductible}");
                }
            }

            foreach (var tip in early.Tips.Where(tip => !later.Tips.Contains(tip)))
            {
                failures.Enqueue($"{place}, {variant}: Tipp {tip.Rule} {tip.Tip} {tip.Scope} fehlt später");
            }
        }

        private Result Evaluate(TaxpayerProfile answers)
        {
            var groups = new Dictionary<(string, JurisdictionId, Scope), ResultGroup>();
            var lines = new Dictionary<(string, JurisdictionId, TaxKind, Scope), ResultLine>();
            var tips = new HashSet<(string, string, Scope)>();
            foreach (var rule in rules)
            {
                var evaluation = rule.Evaluate(answers, parameters);
                foreach (var part in evaluation.Lines.GroupBy(line => (line.Jurisdiction, line.Scope)))
                {
                    if (EvaluationBuilder.GroupOf(part) is { } group)
                    {
                        groups[(rule.Id, part.Key.Jurisdiction, part.Key.Scope)] = group;
                    }
                }

                foreach (var line in evaluation.Lines)
                {
                    lines[(rule.Id, line.Jurisdiction, line.TaxKind, line.Scope)] = line;
                }

                foreach (var tip in evaluation.Tips)
                {
                    tips.Add((rule.Id, tip.Message.Key, tip.Scope));
                }
            }

            return new Result(groups, lines, tips);
        }

        /// <summary>Wie der Client beim Verlassen jedes Schritts: nicht angekreuzte Themen «Nein», eine Mehrfachauswahl «nichts davon».</summary>
        private TaxpayerProfile WithDefaults(TaxpayerProfile answers)
        {
            var walk = flow.Walk(answers, parameters);
            var result = answers;
            foreach (var card in walk.Cards)
            {
                foreach (var question in card.Questions)
                {
                    if (CardSteps.DefaultOf(card.Card, question, ProfileEdits.Get(result, card.Scope, question.Target, TaxYear)) is { } value)
                    {
                        result = ProfileEdits.Set(result, card.Scope, question.Target, value);
                    }
                }
            }

            return result;
        }

        /// <summary>Die Antworten ohne die auf Fragen nach dieser Stelle; Listen bleiben.</summary>
        private static TaxpayerProfile Without(QuestionWalk walk, HashSet<QuestionRef> done)
        {
            var profile = walk.Profile;
            foreach (var card in walk.Cards)
            {
                foreach (var question in card.Questions.Where(question => question.Target.Kind != FieldKind.List))
                {
                    if (!done.Contains(QuestionRef.Of(card, question)))
                    {
                        profile = ProfileEdits.Set(profile, card.Scope, question.Target, FieldValue.NotAsked);
                    }
                }
            }

            return profile;
        }

        /// <summary>Die Fragen der Schritte bis und mit dieser Stelle: «Zur Auswertung» prüft den Schritt wie «Weiter».</summary>
        private static HashSet<QuestionRef> Done(List<CardStep> steps, int index) =>
            [.. steps.Take(index + 1).SelectMany(step => step.Questions.Select(question => QuestionRef.Of(step.Card, question)))];

        private static (VisibleCard Card, FlowQuestion Question) Find(QuestionWalk walk, QuestionRef reference) =>
            walk.Cards
                .Where(card => card.Scope == reference.Scope)
                .SelectMany(card => card.Questions.Select(question => (card, question)))
                .First(pair => pair.question.Question.Id == reference.QuestionId);

        private static string Key(CardStep step) =>
            $"{step.Card.Card.Card.Id}@{step.Card.Scope}#{step.Question?.Question.Id ?? "themenwahl"}";

        private static string Name(ResultGroup? group) => group?.ToString() ?? "keine Karte";
    }
}
