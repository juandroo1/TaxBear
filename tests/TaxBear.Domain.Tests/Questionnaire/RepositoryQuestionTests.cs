using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Questionnaire;

/// <summary>
/// Der Fragebogen im Repository an den Fallbeispielen (Task 3.1): Die Fälle kommen durch den Fragebogen, ohne dass sich
/// ihre Auswertung ändert, und der Referenzfall und die Personas brauchen wenige Karten (AK-2.4). So prüfen die bestätigten
/// Fälle die Anzeigebedingungen. Ein Steuerjahr ohne Fallbeispiele prüfen die Tests nicht.
/// </summary>
public sealed class RepositoryQuestionTests
{
    /// <summary>Die Karte zum Steuerjahr zeigt der Client vor der ersten Karte des Katalogs (Task 3.2); sie zählt mit.</summary>
    private const int YearCard = 1;

    private const int ReferenceCaseLimit = 12;
    private const int PersonaLimit = 25;

    public static TheoryData<int> Years => RepositoryCases.Years;

    /// <summary>
    /// Kein Fall endet vorzeitig, der Fragebogen kennt alle Personen, Kinder und unterstützten Personen des Falls, und jede
    /// Antwort, die er übernimmt, bietet eine sichtbare Frage an: «Weiss nicht» nur mit <c>allow_unknown</c>, eine Auswahl
    /// nur aus ihren Optionen, eine Zahl nur in ihren Grenzen.
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Answers_of_every_case_are_offered_by_visible_questions(int taxYear)
    {
        var (flow, parameters) = Flow(taxYear);
        var failures = new List<string>();
        foreach (var @case in RepositoryCases.Cases(taxYear).Cases)
        {
            var walk = flow.Walk(@case.Profile, parameters);
            failures.AddRange(Reachability(@case.Profile, walk, taxYear).Select(failure => $"{@case.Name}: {failure}"));
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// Die Antworten auf ausgeblendete Fragen ändern an den Fällen nichts: Mit dem Profil, das der Fragebogen aus einem
    /// Fall übernimmt, ergeben alle Regeln dieselbe Auswertung wie mit dem ganzen Fall. Wie bei der Prüfung der
    /// Eingabefelder ist der Test so gut wie die Fallbeispiele.
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Hidden_answers_do_not_change_the_results(int taxYear)
    {
        var (flow, parameters) = Flow(taxYear);
        var failures = new List<string>();
        foreach (var @case in RepositoryCases.Cases(taxYear).Cases)
        {
            var walked = flow.Walk(@case.Profile, parameters).Profile;
            foreach (var rule in RuleRegistry.All)
            {
                var full = LineText.Describe(rule.Evaluate(@case.Profile, parameters));
                var asked = LineText.Describe(rule.Evaluate(walked, parameters));
                if (full != asked)
                {
                    failures.Add($"{@case.Name}, {rule.Id}:{Environment.NewLine}  ganzer Fall: {full}{Environment.NewLine}  Fragebogen:  {asked}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// AK-2.4: Ohne Beträge kommt der Referenzfall mit höchstens 12 Karten durch, jede Persona mit höchstens 25. Jede
    /// sichtbare Karte zählt, auch eine mit lauter Beträgen, dazu die Karte zum Steuerjahr.
    /// </summary>
    [Theory]
    [InlineData("referenzfall", ReferenceCaseLimit)]
    [InlineData("persona-1-nina", PersonaLimit)]
    [InlineData("persona-2-marco-lea", PersonaLimit)]
    [InlineData("persona-3-sara", PersonaLimit)]
    [InlineData("persona-4-luca", PersonaLimit)]
    public void Reference_case_and_personas_need_few_cards(string name, int limit)
    {
        const int taxYear = 2026;
        var (flow, parameters) = Flow(taxYear);
        var @case = RepositoryCases.Cases(taxYear).Cases.Single(candidate => candidate.Name == name);

        var walk = flow.Walk(WithoutAmounts(@case.Profile, taxYear), parameters);
        var cards = walk.Cards.Count + YearCard;

        Assert.Null(walk.Exit);
        Assert.True(cards <= limit, $"{name}: {cards} Karten, erlaubt sind {limit}: {string.Join(", ", walk.Cards.Select(card => $"{card.Card.Card.Id} ({card.Scope})"))}.");
    }

    /// <summary>Die Fragen im Repository passen zu den Regeln; die Prüfung selbst steht in catalog validate.</summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Questions_compile_without_issues(int taxYear)
    {
        var compilation = QuestionFlow.Compile(RepositoryCases.Export(taxYear));

        Assert.True(compilation.Issues.Count == 0, string.Join(Environment.NewLine, compilation.Issues.Select(issue => $"{issue.Pointer}: {issue.Message}")));
    }

    private static (QuestionFlow Flow, TaxYearParameters Parameters) Flow(int taxYear)
    {
        Assert.True(RepositoryCases.Validation.IsValid, "Der Katalog im Repository hat Fehler; siehe catalog validate.");
        var catalog = RepositoryCases.Export(taxYear);
        var compilation = QuestionFlow.Compile(catalog);
        Assert.NotNull(compilation.Flow);
        return (compilation.Flow, TaxYearParameters.From(catalog));
    }

    /// <summary>Vergleicht den Fall mit dem Profil des Durchgangs: Ende, Einträge und die Werte, die die Fragen anbieten.</summary>
    private static IEnumerable<string> Reachability(TaxpayerProfile profile, QuestionWalk walk, int taxYear)
    {
        if (walk.Exit is { } exit)
        {
            yield return $"Der Fragebogen endet mit «{exit.Exit.Id}».";
            yield break;
        }

        foreach (var kind in new[] { ScopeKind.Person, ScopeKind.Child, ScopeKind.SupportedPerson })
        {
            var expected = AnswerModel.Items(profile, kind).Count;
            var reached = AnswerModel.Items(walk.Profile, kind).Count;
            if (reached != expected)
            {
                yield return $"{ScopeKinds.Names.NameOf(kind)}: {expected} im Fall, {reached} im Fragebogen.";
            }
        }

        var visible = walk.Cards
            .SelectMany(card => card.Questions.Select(question => (card.Scope, question)))
            .ToLookup(entry => (entry.Scope, entry.question.Target.Path), entry => entry.question);

        foreach (var scope in Scopes(walk.Profile))
        {
            var entity = AnswerModel.Entity(walk.Profile, scope)!;
            foreach (var field in AnswerModel.FieldsOf(scope.Kind).Where(field => !field.IsDerived && field.Kind != FieldKind.List))
            {
                var value = field.Read(entity, taxYear);
                var questions = visible[(scope, field.Path)].ToList();
                if (value.State != AnswerState.NotAsked && !questions.Any(question => Offers(question.Question, field, value)))
                {
                    yield return $"{scope} {field.Path} = {value}: Die Frage {string.Join(" bzw. ", questions.Select(question => $"«{question.Question.Id}»"))} bietet diesen Wert nicht an.";
                }
            }
        }
    }

    /// <summary>Haushalt, Personen, Kinder und unterstützte Personen des Falls.</summary>
    private static IEnumerable<Scope> Scopes(TaxpayerProfile profile) =>
        [
            Scope.Household,
            .. new[] { ScopeKind.Person, ScopeKind.Child, ScopeKind.SupportedPerson }
                .SelectMany(kind => Enumerable.Range(1, AnswerModel.Items(profile, kind).Count).Select(number => Scope.Of(kind, number))),
        ];

    private static bool Offers(CatalogQuestion question, FieldDefinition field, FieldValue value)
    {
        if (value.State == AnswerState.Unknown)
        {
            return question.AllowUnknown == true;
        }

        return field.Kind switch
        {
            FieldKind.Choice => question.Options!.Any(option => option.Value == value.AsChoice()),
            FieldKind.MultiChoice => value.AsMultiChoice().All(name => question.Options!.Any(option => option.Value == name)),
            FieldKind.Number or FieldKind.Amount or FieldKind.Year =>
                (question.Input?.Min is not { } min || value.AsNumber() >= min) && (question.Input?.Max is not { } max || value.AsNumber() <= max),
            _ => true,
        };
    }

    /// <summary>Der Fall ohne Beträge (AK-2.4): Alle Felder vom Typ amount sind «nicht gefragt».</summary>
    private static TaxpayerProfile WithoutAmounts(TaxpayerProfile profile, int taxYear)
    {
        var result = profile;
        foreach (var scope in Scopes(profile))
        {
            var entity = AnswerModel.Entity(result, scope)!;
            foreach (var field in AnswerModel.FieldsOf(scope.Kind).Where(field => field.Kind == FieldKind.Amount))
            {
                if (field.Read(entity, taxYear).State != AnswerState.NotAsked)
                {
                    entity = field.Write(entity, FieldValue.NotAsked);
                }
            }

            result = Replace(result, scope, entity);
        }

        return result;
    }

    private static TaxpayerProfile Replace(TaxpayerProfile profile, Scope scope, object entity)
    {
        if (scope.Kind == ScopeKind.Household)
        {
            return (TaxpayerProfile)entity;
        }

        var items = AnswerModel.Items(profile, scope.Kind).ToArray();
        items[scope.Number - 1] = entity;
        return (TaxpayerProfile)AnswerModel.ListOf(scope.Kind)!.Write(profile, FieldValue.Items(items));
    }
}
