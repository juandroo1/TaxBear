using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Questionnaire;

/// <summary>Eine Frage für ihren Bezug, z. B. die Frage «nettolohn» für Person 1.</summary>
public readonly record struct QuestionRef(Scope Scope, string QuestionId)
{
    public static QuestionRef Of(VisibleCard card, FlowQuestion question)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(question);
        return new QuestionRef(card.Scope, question.Question.Id);
    }
}

/// <summary>
/// Der Durchgang für die Auswertung mit den offenen Fragen: Sie haben im Profil «weiss nicht», Beträge bleiben leer.
/// </summary>
/// <param name="Walk">Der Durchgang mit den ergänzten Antworten.</param>
/// <param name="Open">Die offenen Fragen, die der Durchgang zeigt; ohne Listen.</param>
public sealed record OpenWalk(QuestionWalk Walk, IReadOnlySet<QuestionRef> Open);

/// <summary>
/// Offene Fragen für die Auswertung vor dem Ende des Fragebogens (Spec 002, AK-4.4; Plan 002, Abschnitt 8 und
/// Entscheidungsprotokoll vom 2026-12-21). Offen ist eine sichtbare Frage, die der Fragebogen nicht als erledigt meldet,
/// also deren Schritt noch nicht besucht ist oder die keine gültige Antwort hat, und eine Frage, die erst die ergänzten
/// Antworten zeigen. Sie bekommt «weiss nicht», ein Betrag bleibt leer. «nicht gefragt» gälte in den Regeln als «nicht
/// erfüllt»; damit könnte die Auswertung etwas sagen, das eine spätere Antwort widerlegt.
/// </summary>
public static class OpenQuestions
{
    // Jede Runde setzt mindestens eine offene Frage, und keine fällt wieder weg: Eine Bedingung, die «weiss nicht»
    // liest, ist unklar, nie falsch, also bleibt jede Frage sichtbar. Die Grenze schützt nur vor einem Fehler darin.
    private const int MaxRounds = 1000;

    /// <summary>
    /// Ergänzt die offenen Fragen und wiederholt das, bis keine neue Frage mehr erscheint, denn eine unklare Bedingung
    /// zeigt weitere Fragen. Erledigte Fragen behalten ihre Antwort, auch eine leere Zahl («keine Angabe»). Listen, z. B.
    /// die Zahl der Kinder, bleiben, wie sie sind. Gespeichert wird nichts; die Antworten der Person ändern sich nicht.
    /// </summary>
    /// <param name="flow">Die Fragen des Steuerjahrs.</param>
    /// <param name="answers">Die Antworten der Person.</param>
    /// <param name="parameters">Die Parameter des Steuerjahrs für die Bedingungen.</param>
    /// <param name="isDone">Ist die Frage für ihren Bezug erledigt: ihr Schritt besucht und ihre Antwort gültig?</param>
    public static OpenWalk Fill(
        QuestionFlow flow,
        TaxpayerProfile answers,
        TaxYearParameters parameters,
        Func<VisibleCard, FlowQuestion, bool> isDone)
    {
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(isDone);

        var profile = answers;
        for (var round = 0; round < MaxRounds; round++)
        {
            var walk = flow.Walk(profile, parameters);
            var open = new HashSet<QuestionRef>();
            var changed = false;
            foreach (var card in walk.Cards)
            {
                foreach (var question in card.Questions)
                {
                    if (question.Target.Kind == FieldKind.List || isDone(card, question))
                    {
                        continue;
                    }

                    open.Add(QuestionRef.Of(card, question));
                    var value = question.Target.Kind == FieldKind.Amount ? FieldValue.NotAsked : FieldValue.Unknown;
                    if (ProfileEdits.Get(profile, card.Scope, question.Target, parameters.TaxYear).State != value.State)
                    {
                        profile = ProfileEdits.Set(profile, card.Scope, question.Target, value);
                        changed = true;
                    }
                }
            }

            if (!changed)
            {
                return new OpenWalk(walk, open);
            }
        }

        throw new InvalidOperationException("Die offenen Fragen kommen nicht zur Ruhe.");
    }
}
