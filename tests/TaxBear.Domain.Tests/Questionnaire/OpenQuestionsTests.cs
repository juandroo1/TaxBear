using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Questionnaire;

/// <summary>
/// Offene Fragen für die Auswertung vor dem Ende des Fragebogens (Spec 002, AK-4.4; Plan 002, Abschnitt 8 und
/// Entscheidungsprotokoll vom 2026-12-21): Jede sichtbare Frage, die nicht erledigt ist, bekommt «weiss nicht», ein Betrag
/// bleibt leer, und das wiederholt sich, bis keine neue Frage mehr erscheint. Erledigte Fragen behalten ihre Antwort.
/// </summary>
public sealed class OpenQuestionsTests
{
    private const int TaxYear = 2026;

    [Fact]
    public void Without_open_questions_every_answer_stays()
    {
        var (flow, parameters) = Flow();
        var profile = Case("referenzfall");

        var filled = OpenQuestions.Fill(flow, profile, parameters, static (_, _) => true);

        Assert.Empty(filled.Open);
        Assert.Equal(Describe(flow.Walk(profile, parameters)), Describe(filled.Walk));
    }

    /// <summary>
    /// Der Referenzfall bis zur ersten Frage nach den Karten für den Haushalt: Die Fragen bis dorthin behalten ihre
    /// Antworten, alle anderen sind offen, mit «weiss nicht» bzw. ohne Betrag, auch wenn der Fall sie schon beantwortet.
    /// </summary>
    [Fact]
    public void Open_questions_get_unknown_and_amounts_stay_empty()
    {
        var (flow, parameters) = Flow();
        var profile = Case("referenzfall");
        var done = DoneUpToFirstPersonStep(flow.Walk(profile, parameters));

        var filled = OpenQuestions.Fill(flow, profile, parameters, (card, question) => done.Contains(QuestionRef.Of(card, question)));

        Assert.NotEmpty(filled.Open);
        foreach (var card in filled.Walk.Cards)
        {
            foreach (var question in card.Questions.Where(question => question.Target.Kind != FieldKind.List))
            {
                var reference = QuestionRef.Of(card, question);
                var value = ProfileEdits.Get(filled.Walk.Profile, card.Scope, question.Target, TaxYear);
                if (done.Contains(reference))
                {
                    Assert.DoesNotContain(reference, filled.Open);
                    Assert.Equal(ProfileEdits.Get(profile, card.Scope, question.Target, TaxYear), value);
                }
                else
                {
                    Assert.Contains(reference, filled.Open);
                    Assert.Equal(question.Target.Kind == FieldKind.Amount ? FieldValue.NotAsked : FieldValue.Unknown, value);
                }
            }
        }

        Assert.True(References(filled.Walk).Except(done).ToHashSet().SetEquals(filled.Open));
    }

    /// <summary>Eine unklare Bedingung zeigt weitere Fragen; auch sie sind offen.</summary>
    [Fact]
    public void Questions_that_unknown_answers_show_are_open_too()
    {
        var (flow, parameters) = Flow();
        var walk = flow.Walk(Case("referenzfall"), parameters);
        var done = DoneUpToFirstPersonStep(walk);
        var answered = Keep(walk, done);

        var filled = OpenQuestions.Fill(flow, answered, parameters, (card, question) => done.Contains(QuestionRef.Of(card, question)));

        var shownBefore = References(flow.Walk(answered, parameters));
        var shownAfter = References(filled.Walk);
        var added = shownAfter.Except(shownBefore).ToList();
        Assert.NotEmpty(added);
        Assert.All(added, reference => Assert.Contains(reference, filled.Open));
        Assert.Superset(shownBefore.Where(reference => !done.Contains(reference)).ToHashSet(), filled.Open.ToHashSet());
    }

    /// <summary>
    /// Eine Zahl, die in einem erledigten Schritt leer blieb, bleibt «keine Angabe»; offen bekommt sie «weiss nicht»
    /// (Plan 002, Entscheidungsprotokoll vom 2026-12-21).
    /// </summary>
    [Fact]
    public void An_empty_number_of_a_done_question_stays_empty()
    {
        var (flow, parameters) = Flow();
        var profile = Case("referenzfall");
        var walk = flow.Walk(profile, parameters);
        var (card, question) = walk.Cards
            .SelectMany(card => card.Questions.Select(question => (card, question)))
            .First(pair => pair.question.Target.Kind == FieldKind.Number
                && ProfileEdits.Get(profile, pair.card.Scope, pair.question.Target, TaxYear).State == AnswerState.NotAsked);
        var reference = QuestionRef.Of(card, question);

        var kept = OpenQuestions.Fill(flow, profile, parameters, static (_, _) => true);
        var opened = OpenQuestions.Fill(flow, profile, parameters, (other, asked) => QuestionRef.Of(other, asked) != reference);

        Assert.Equal(FieldValue.NotAsked, ProfileEdits.Get(kept.Walk.Profile, card.Scope, question.Target, TaxYear));
        Assert.Equal(FieldValue.Unknown, ProfileEdits.Get(opened.Walk.Profile, card.Scope, question.Target, TaxYear));
        Assert.Contains(reference, opened.Open);
    }

    /// <summary>Listen, z. B. die Zahl der Kinder, sind nie offen und behalten ihre Einträge.</summary>
    [Fact]
    public void Lists_are_never_open()
    {
        var (flow, parameters) = Flow();
        var profile = Case("alleinerziehend-zwei-kinder");

        var filled = OpenQuestions.Fill(flow, profile, parameters, static (_, _) => false);

        Assert.Equal(profile.Children.Count, filled.Walk.Profile.Children.Count);
        var lists = filled.Walk.Cards
            .SelectMany(card => card.Questions.Where(question => question.Target.Kind == FieldKind.List).Select(question => QuestionRef.Of(card, question)))
            .ToList();
        Assert.NotEmpty(lists);
        Assert.All(lists, reference => Assert.DoesNotContain(reference, filled.Open));
    }

    /// <summary>Gespeichert wird nichts: Die Antworten der Person bleiben, wie sie sind.</summary>
    [Fact]
    public void The_answers_of_the_person_stay()
    {
        var (flow, parameters) = Flow();
        var profile = Case("referenzfall");
        var before = Describe(flow.Walk(profile, parameters));

        OpenQuestions.Fill(flow, profile, parameters, static (_, _) => false);

        Assert.Equal(before, Describe(flow.Walk(profile, parameters)));
    }

    /// <summary>Die erledigten Fragen: alle Schritte bis zur ersten Frage nach den Karten für den Haushalt.</summary>
    private static HashSet<QuestionRef> DoneUpToFirstPersonStep(QuestionWalk walk)
    {
        var steps = walk.Cards.SelectMany(CardSteps.Of).ToList();
        var first = steps.FindIndex(step => step.Card.Scope.Kind != ScopeKind.Household);
        Assert.True(first > 0, "Der Fall braucht Karten für den Haushalt und danach eine für eine Person.");
        return [.. steps.Take(first + 1).SelectMany(step => step.Questions.Select(question => QuestionRef.Of(step.Card, question)))];
    }

    /// <summary>Das Profil mit nur den Antworten auf erledigte Fragen; Listen behalten ihre Einträge.</summary>
    private static TaxpayerProfile Keep(QuestionWalk walk, HashSet<QuestionRef> done)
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

    private static List<QuestionRef> References(QuestionWalk walk) =>
        [.. walk.Cards.SelectMany(card => card.Questions.Where(question => question.Target.Kind != FieldKind.List).Select(question => QuestionRef.Of(card, question)))];

    private static List<string> Describe(QuestionWalk walk) =>
        [.. walk.Cards.SelectMany(card => card.Questions.Select(question =>
            $"{card.Card.Card.Id}@{card.Scope}#{question.Question.Id}={ProfileEdits.Get(walk.Profile, card.Scope, question.Target, TaxYear)}"))];

    private static TaxpayerProfile Case(string name) => RepositoryCases.Cases(TaxYear).Cases.Single(candidate => candidate.Name == name).Profile;

    private static (QuestionFlow Flow, TaxYearParameters Parameters) Flow()
    {
        var catalog = RepositoryCases.Export(TaxYear);
        return (QuestionFlow.Compile(catalog).Flow!, TaxYearParameters.From(catalog));
    }
}
