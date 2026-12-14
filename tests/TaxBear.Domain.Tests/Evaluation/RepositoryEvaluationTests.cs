using System.Globalization;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Evaluation;

/// <summary>
/// Die Auswertung an den Fallbeispielen im Repository (Task 4.1): Jeder Abzug mit erwarteten Zeilen hat eine Karte in der
/// Gruppe, die seine Zeilen ergeben, und die Karte zeigt genau diese Zeilen; ein Abzug ohne erwartete Zeilen hat keine.
/// Gerechnet wird wie im Client mit dem Profil, das der Fragebogen aus dem Fall übernimmt.
/// </summary>
public sealed class RepositoryEvaluationTests
{
    public static TheoryData<int> Years => RepositoryCases.Years;

    [Theory]
    [MemberData(nameof(Years))]
    public void Every_case_shows_its_expected_lines_in_the_right_group(int taxYear)
    {
        var failures = new List<string>();
        foreach (var @case in RepositoryCases.Cases(taxYear).Cases)
        {
            var evaluation = Evaluate(@case, taxYear);
            var cards = evaluation.Groups.SelectMany(group => group.Cards).ToDictionary(card => card.Id, StringComparer.Ordinal);
            foreach (var (id, expected) in @case.Expected)
            {
                var name = $"{@case.Name}, {id}";
                if (expected.Lines.Count == 0)
                {
                    if (cards.ContainsKey(id))
                    {
                        failures.Add($"{name}: Karte, obwohl keine Zeile in Frage kommt");
                    }

                    continue;
                }

                if (!cards.TryGetValue(id, out var card))
                {
                    failures.Add($"{name}: keine Karte");
                    continue;
                }

                var group = Group(expected.Lines);
                if (card.Group != group)
                {
                    failures.Add($"{name}: Gruppe {card.Group} statt {group}");
                }

                var shown = Shown(card).Order(StringComparer.Ordinal).ToList();
                var wanted = expected.Lines.Select(line => Describe(line.Jurisdiction, line.TaxKind, line.Scope, line.Status, line.Limit, line.Deductible))
                    .Order(StringComparer.Ordinal)
                    .ToList();
                if (!shown.SequenceEqual(wanted))
                {
                    failures.Add($"{name}:{Environment.NewLine}  Karte:    {string.Join("; ", shown)}{Environment.NewLine}  erwartet: {string.Join("; ", wanted)}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// Jede Antwort «weiss nicht», die eine Karte nennt, steht auf einer sichtbaren Fragekarte, damit «Ändern» dorthin führt.
    /// Die Fallbeispiele haben kaum solche Antworten; deshalb prüft der Test jeden Fall auch mit «weiss nicht» auf je einer
    /// sichtbaren Frage, die es anbietet, und auf allen solchen Fragen zugleich.
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Every_open_answer_leads_to_a_visible_question(int taxYear)
    {
        var (catalog, flow, parameters) = Load(taxYear);
        var failures = new List<string>();
        var open = 0;
        foreach (var @case in RepositoryCases.Cases(taxYear).Cases)
        {
            open += CheckOpenAnswers($"{@case.Name}", @case.Profile, failures);
            foreach (var card in flow.Walk(@case.Profile, parameters).Cards)
            {
                foreach (var question in card.Questions.Where(question => question.Question.AllowUnknown == true))
                {
                    var profile = ProfileEdits.Set(@case.Profile, card.Scope, question.Target, FieldValue.Unknown);
                    open += CheckOpenAnswers($"{@case.Name} mit «weiss nicht» auf {question.Question.Id} ({card.Scope})", profile, failures);
                }
            }

            open += CheckOpenAnswers($"{@case.Name} mit «weiss nicht» überall", AllUnknown(@case.Profile), failures);
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures.Distinct()));
        if (RepositoryCases.Cases(taxYear).Cases.Count > 0)
        {
            Assert.True(open > 0, "Keine offene Antwort; der Test prüft so nichts.");
        }

        int CheckOpenAnswers(string name, TaxpayerProfile profile, List<string> found)
        {
            var count = 0;
            var evaluation = EvaluationBuilder.Build(catalog, parameters, flow.Walk(profile, parameters), RuleRegistry.All);
            foreach (var card in evaluation.Groups.SelectMany(group => group.Cards))
            {
                foreach (var answer in card.Scopes.SelectMany(scope => scope.OpenAnswers))
                {
                    count++;
                    if (answer.Card is null || answer.Question is null)
                    {
                        found.Add($"{name}, {card.Id}: {answer.Answer.Field} ({answer.Answer.Scope}) ohne sichtbare Frage");
                    }
                }
            }

            return count;
        }

        // «Weiss nicht» auf jeder sichtbaren Frage, die es anbietet, auch auf denen, die erst dadurch erscheinen
        TaxpayerProfile AllUnknown(TaxpayerProfile profile)
        {
            for (var round = 0; round < 10; round++)
            {
                var changed = false;
                foreach (var card in flow.Walk(profile, parameters).Cards)
                {
                    foreach (var question in card.Questions.Where(question => question.Question.AllowUnknown == true))
                    {
                        if (AnswerModel.Entity(profile, card.Scope) is { } entity && question.Target.Read(entity, taxYear).State != AnswerState.Unknown)
                        {
                            profile = ProfileEdits.Set(profile, card.Scope, question.Target, FieldValue.Unknown);
                            changed = true;
                        }
                    }
                }

                if (!changed)
                {
                    return profile;
                }
            }

            throw new InvalidOperationException("«Weiss nicht» auf allen Fragen kommt nicht zur Ruhe.");
        }
    }

    /// <summary>Jede Karte nennt Quellen, und jede Quelle hat mindestens eine Fundstelle.</summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Every_card_names_its_sources(int taxYear)
    {
        foreach (var @case in RepositoryCases.Cases(taxYear).Cases)
        {
            foreach (var card in Evaluate(@case, taxYear).Groups.SelectMany(group => group.Cards))
            {
                Assert.NotEmpty(card.Sources);
                Assert.All(card.Sources, source => Assert.NotEmpty(source.Locators));
            }
        }
    }

    private static TaxEvaluation Evaluate(CaseFile @case, int taxYear)
    {
        var (catalog, flow, parameters) = Load(taxYear);
        return EvaluationBuilder.Build(catalog, parameters, flow.Walk(@case.Profile, parameters), RuleRegistry.All);
    }

    private static (TaxYearCatalog Catalog, QuestionFlow Flow, TaxYearParameters Parameters) Load(int taxYear)
    {
        Assert.True(RepositoryCases.Validation.IsValid, "Der Katalog im Repository hat Fehler; siehe catalog validate.");
        var catalog = RepositoryCases.Export(taxYear);
        var compilation = QuestionFlow.Compile(catalog);
        Assert.NotNull(compilation.Flow);
        return (catalog, compilation.Flow, TaxYearParameters.From(catalog));
    }

    private static ResultGroup Group(IReadOnlyList<ExpectedLine> lines) =>
        lines.Any(line => line.Status == Applicability.NeedsCheck) ? ResultGroup.NeedsCheck
        : lines.Any(line => line.Status == Applicability.Likely) ? ResultGroup.Likely
        : ResultGroup.Automatic;

    // Spalten mit Status, die die Fallbeispiele aufführen; eine gemeinsame Spalte zählt für jede ihrer Steuerhoheiten.
    private static IEnumerable<string> Shown(DeductionCard card) =>
        from scope in card.Scopes
        from row in scope.Rows
        from cell in row.Cells
        where LineText.Applies(cell.Status)
        from jurisdiction in cell.Jurisdictions
        select Describe(jurisdiction, row.TaxKind, scope.Scope, cell.Status, cell.Limit, cell.Deductible);

    // Beträge ohne Nachkommastellen, die nur aus der Rechnung stammen (2800.0 wie 2800)
    private static string Describe(JurisdictionId jurisdiction, TaxKind taxKind, Scope scope, Applicability status, decimal? limit, decimal? deductible) =>
        $"{new LineKey(jurisdiction, taxKind, scope)}: {Applicabilities.Names.NameOf(status)}, Höchstbetrag {Amount(limit)}, abziehbar {Amount(deductible)}";

    private static string Amount(decimal? value) => value?.ToString("0.############", CultureInfo.InvariantCulture) ?? "-";
}
