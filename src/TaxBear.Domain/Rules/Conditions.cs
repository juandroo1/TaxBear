using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Antworten als Bedingungen, in dreiwertiger Logik (Entscheidungsprotokoll vom 2026-12-11): «nicht gefragt» ergibt «nicht
/// erfüllt», «weiss nicht» ergibt «unklar» (<c>null</c>).
/// </summary>
internal static class Conditions
{
    /// <summary>Ja oder «weiss nicht»: Die Antwort schliesst den üblichen Fall nicht aus.</summary>
    public static bool YesOrUnknown(Answer<bool> answer) => answer.IsUnknown || answer.ValueOrNull == true;

    /// <summary>Ja oder nein; «nicht gefragt» ist nein, «weiss nicht» unklar.</summary>
    public static bool? Holds(Answer<bool> answer) => answer.State switch
    {
        AnswerState.Answered => answer.Value,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <summary>Nennt die Erwerbssituation einen der Werte <paramref name="any"/>? «nicht gefragt» ist nein, «weiss nicht» unklar.</summary>
    public static bool? Includes(Answer<Employment> employment, Employment any) => employment.State switch
    {
        AnswerState.Answered => (employment.Value & any) != 0,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <summary>Hat die Antwort den Wert <paramref name="value"/>? «nicht gefragt» ist nein, «weiss nicht» unklar.</summary>
    public static bool? Is<T>(Answer<T> answer, T value)
        where T : struct, Enum => answer.State switch
        {
            AnswerState.Answered => EqualityComparer<T>.Default.Equals(answer.Value, value),
            AnswerState.Unknown => null,
            _ => false,
        };

    /// <summary>
    /// Erreicht die Zahl die Schwelle, ist sie also mindestens so gross? «nicht gefragt» ist nein, «weiss nicht» unklar; eine
    /// Schwelle ohne Wert gilt als nicht erreicht, wie ein Mindestalter ohne Wert.
    /// </summary>
    public static bool? AtLeast(Answer<decimal> answer, decimal? threshold) => threshold is not { } limit ? false : answer.State switch
    {
        AnswerState.Answered => answer.Value >= limit,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <inheritdoc cref="AtLeast(Answer{decimal}, decimal?)"/>
    public static bool? AtLeast(Answer<int> answer, decimal? threshold) => threshold is not { } limit ? false : answer.State switch
    {
        AnswerState.Answered => answer.Value >= limit,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <summary>
    /// Bleibt die Zahl unter der Schwelle oder erreicht sie genau? «nicht gefragt» ist nein, «weiss nicht» unklar; eine
    /// Schwelle ohne Wert gilt als nicht erreicht.
    /// </summary>
    public static bool? AtMost(Answer<decimal> answer, decimal? threshold) => threshold is not { } limit ? false : answer.State switch
    {
        AnswerState.Answered => answer.Value <= limit,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <summary>
    /// Ist die Zahl grösser als die Schwelle? «nicht gefragt» ist nein, «weiss nicht» unklar; eine Schwelle ohne Wert gilt
    /// als nicht überschritten.
    /// </summary>
    public static bool? MoreThan(Answer<int> answer, decimal? threshold) => threshold is not { } limit ? false : answer.State switch
    {
        AnswerState.Answered => answer.Value > limit,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <summary>
    /// Bleibt die Zahl unter der Schwelle, ohne sie zu erreichen? «nicht gefragt» ist nein, «weiss nicht» unklar; eine
    /// Schwelle ohne Wert gilt als nicht unterschritten.
    /// </summary>
    public static bool? LessThan(Answer<decimal> answer, decimal? threshold) => threshold is not { } limit ? false : answer.State switch
    {
        AnswerState.Answered => answer.Value < limit,
        AnswerState.Unknown => null,
        _ => false,
    };

    /// <summary>Oder: erfüllt, wenn eine Seite erfüllt ist; nicht erfüllt, wenn beide nicht erfüllt sind; sonst unklar.</summary>
    public static bool? Or(bool? left, bool? right) => left == true || right == true ? true : left == false && right == false ? false : null;

    /// <summary>Und: nicht erfüllt, wenn eine Seite nicht erfüllt ist; erfüllt, wenn beide erfüllt sind; sonst unklar.</summary>
    public static bool? And(bool? left, bool? right) => left == false || right == false ? false : left == true && right == true ? true : null;

    /// <summary>
    /// Mitarbeit im Beruf, Geschäft oder Betrieb des Ehegatten: Ohne Lohn mit Abrechnung bei den Sozialversicherungen zeigt
    /// die Zeile «Bitte prüfen» mit dem Text <paramref name="message"/> des Abzugs, weil TaxBear nicht weiss, ob die
    /// Erwerbstätigkeit diese Mitarbeit meint oder eine andere. «weiss nicht» bleibt als offene Antwort.
    /// </summary>
    public static LineDraft SpouseBusiness(PersonContext context, LineDraft draft, string message)
    {
        var person = context.Person;
        if (person.SpouseBusiness.IsUnknown)
        {
            return draft.Open("person.spouse_business", context.Scope);
        }

        if (person.SpouseBusiness.ValueOrNull != true)
        {
            return draft;
        }

        return person.SpouseBusinessWage switch
        {
            { IsUnknown: true } => draft.Open("person.spouse_business_wage", context.Scope),
            var wage when wage.ValueOrNull == true => draft,
            _ => draft.Check(message),
        };
    }
}
