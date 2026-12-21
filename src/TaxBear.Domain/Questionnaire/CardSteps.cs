using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Questionnaire;

/// <summary>
/// Ein Schritt einer Fragekarte (Spec 002, AK-4.2; Plan 002, Abschnitt 8): eine Frage der Karte oder, bei einer Themenwahl,
/// alle sichtbaren Themen in einem Schritt; dann ist <see cref="Question"/> <c>null</c>.
/// </summary>
public sealed record CardStep(VisibleCard Card, FlowQuestion? Question)
{
    /// <summary>Die Themenwahl der Karte: alle sichtbaren Themen als Kästchen in einem Schritt.</summary>
    public bool IsTopicChoice => Question is null;

    /// <summary>Die Fragen des Schritts: bei der Themenwahl die sichtbaren Themen in ihrer Reihenfolge, sonst die Frage.</summary>
    public IReadOnlyList<FlowQuestion> Questions =>
        Question is { } question ? [question] : [.. Card.Card.Topics.Select(topic => topic.Question).Where(Card.Questions.Contains)];
}

/// <summary>
/// Die Schritte der Fragekarten und die Vorgaben beim Verlassen eines Schritts (Spec 002, AK-4.2; Plan 002, Abschnitt 8).
/// </summary>
public static class CardSteps
{
    /// <summary>
    /// Die Schritte einer sichtbaren Karte in ihrer Reihenfolge. Bei einer Themenwahl zuerst die sichtbaren Themen in einem
    /// Schritt, dann die sichtbaren Folgefragen in der Reihenfolge der Themen, dann die Fragen ohne Thema; so standen die
    /// Fragen vor Spec 002 untereinander auf der Karte. Sonst ist jede sichtbare Frage ein Schritt.
    /// </summary>
    public static IReadOnlyList<CardStep> Of(VisibleCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        var topics = card.Card.Topics;
        if (topics.Count == 0)
        {
            return [.. card.Questions.Select(question => new CardStep(card, question))];
        }

        var steps = new List<CardStep>();
        if (topics.Any(topic => card.Questions.Contains(topic.Question)))
        {
            steps.Add(new CardStep(card, null));
        }

        steps.AddRange(topics
            .SelectMany(topic => topic.FollowUps)
            .Where(card.Questions.Contains)
            .Select(question => new CardStep(card, question)));
        steps.AddRange(card.Questions
            .Where(question => !topics.Any(topic => topic.Question == question || topic.FollowUps.Contains(question)))
            .Select(question => new CardStep(card, question)));
        return steps;
    }

    /// <summary>Ist die Frage ein Thema ihrer Karte, also ein Kästchen der Themenwahl?</summary>
    public static bool IsTopic(FlowCard card, FlowQuestion question)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.Topics.Any(topic => topic.Question == question);
    }

    /// <summary>
    /// Die Vorgabe beim Verlassen eines Schritts für eine Frage ohne Antwort: Ein nicht angekreuztes Thema heisst «Nein»,
    /// eine Mehrfachauswahl, die keine Antwort verlangt, ohne Kreuz «nichts davon». Sonst <c>null</c>: Die Frage hat schon
    /// eine Antwort, oder sie bleibt ohne.
    /// </summary>
    /// <param name="card">Die Karte der Frage.</param>
    /// <param name="question">Die Frage.</param>
    /// <param name="value">Die Antwort, wie die Person sie gegeben hat.</param>
    public static FieldValue? DefaultOf(FlowCard card, FlowQuestion question, FieldValue value)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(question);
        if (value.State != AnswerState.NotAsked)
        {
            return null;
        }

        return question.Target.Kind switch
        {
            FieldKind.YesNo when IsTopic(card, question) => FieldValue.YesNo(false),
            FieldKind.MultiChoice when question.Target.MinValues == 0 => FieldValue.MultiChoice([]),
            _ => null,
        };
    }
}
